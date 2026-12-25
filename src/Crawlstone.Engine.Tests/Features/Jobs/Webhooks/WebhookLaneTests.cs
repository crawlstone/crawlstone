using Crawlstone.Engine.Features.Jobs;
using Crawlstone.Engine.Features.Jobs.Running;
using Crawlstone.Engine.Features.Jobs.Webhooks;
using Crawlstone.Engine.Features.Settings;
using Crawlstone.Engine.Tests.Features.Jobs.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Marten.Patching;

namespace Crawlstone.Engine.Tests.Features.Jobs.Webhooks;

// What one job's receiver does to its other events, to other jobs and after a restart
public sealed class WebhookLaneTests(JobsFixture fixture) : JobsTestBase(fixture), IAsyncDisposable
{
    // For the other tests at this host, also after a failure; it does nothing while there is a secret
    public async ValueTask DisposeAsync() => await Service<WebhookSecret>().StartAsync(CancellationToken.None);

    [Fact]
    public async Task Given_A_Silent_Receiver_One_Try_Speaks_For_All_Events_Until_It_Is_Back()
    {
        // Arrange
        var receiver = NewReceiver();
        receiver.Answer = SiteAnswers.Reset();
        var id = await StartAsync(OneByOne(receiver.Webhook, NewSite().Urls(20)));
        await WaitForEndAsync(id);
        await WaitForDeliveriesAsync(id, all => all.Sum(delivery => delivery.Tries) == 1);

        // Act
        Fixture.Clock.Advance(TimeSpan.FromMinutes(1) + WebhookSender.Interval);
        await WaitForDeliveriesAsync(id, all => all.Sum(delivery => delivery.Tries) == 2);
        var whileSilent = receiver.Received.Count;
        receiver.Answer = SiteAnswers.Status(200);
        Fixture.Clock.Advance(TimeSpan.FromMinutes(5) + WebhookSender.Interval);
        var deliveries = await WaitForDeliveriesAsync(id, AreDelivered);

        // Assert
        whileSilent.Should().Be(2);
        deliveries.Should().HaveCount(22);
        receiver.Received.Should().HaveCount(24);
    }

    [Fact]
    public async Task Given_A_Receiver_That_Stays_Silent_All_That_Waited_Is_Given_Up()
    {
        // Arrange
        int[] minutes = [1, 5, 15];
        var receiver = NewReceiver();
        receiver.Answer = SiteAnswers.Reset();
        var held = new HeldPages(1);
        var site = NewSite();
        site.Answer = held.AnswerAsync;
        var id = await StartAsync(OneByOne(receiver.Webhook, site.Urls(5)));
        await WaitForDeliveriesAsync(id, all => all[0].Tries == 1);
        held.Open();
        await WaitForEndAsync(id);
        using var givenUp = new WebhookCounts("givenup");

        // Act
        foreach (var (index, minute) in minutes.Index())
        {
            await WaitForDeliveriesAsync(id, all => all.Sum(delivery => delivery.Tries) == index + 1);
            Fixture.Clock.Advance(TimeSpan.FromMinutes(minute) + WebhookSender.Interval);
        }

        var deliveries = await WaitForDeliveriesAsync(
            id, all => all.All(delivery => delivery.State is WebhookDeliveryState.GivenUp));

        // Assert
        deliveries.Should().HaveCount(7);
        receiver.Received.Should().HaveCount(4);
        givenUp.Count.Should().BeGreaterThanOrEqualTo(7);
        Fixture.Logs.Lines.Should().ContainSingle(line => line.Contains($"Gave up 6 waiting events of job {id}"));
    }

    [Fact]
    public async Task Given_An_Event_The_Receiver_Never_Answers_The_Others_Arrive_All_The_Same()
    {
        // Arrange
        var receiver = NewReceiver();
        receiver.Answer = context => receiver.Received[^1].Type == "job.started"
            ? SiteAnswers.Reset()(context)
            : SiteAnswers.Status(200)(context);
        var id = await StartAsync(OneByOne(receiver.Webhook, NewSite().Urls(3)));
        await WaitForEndAsync(id);
        await WaitForDeliveriesAsync(id, all => all[0].Tries == 1);

        // Act
        Fixture.Clock.Advance(TimeSpan.FromMinutes(1) + WebhookSender.Interval);
        var deliveries = await WaitForDeliveriesAsync(id, all => AreDelivered([.. all.Skip(1)]));

        // Assert
        deliveries.Should().HaveCount(5);
        deliveries[0].State.Should().Be(WebhookDeliveryState.Pending);
    }

    [Fact]
    public async Task Given_A_Receiver_That_Does_Not_Come_To_An_End_Other_Jobs_And_Their_Events_Go_On()
    {
        // Arrange
        var gate = new TaskCompletionSource();
        var slow = NewReceiver();
        var quick = NewReceiver();
        slow.Answer = SiteAnswers.Held(gate.Task, SiteAnswers.Status(200));
        var waiting = await StartAsync(OneByOne(slow.Webhook, NewSite().Urls(3)));
        await slow.WaitForAsync(1, Ct);

        // Act
        await StartAsync(OneByOne(quick.Webhook, NewSite().Urls(3)));
        await quick.WaitForAsync(5, Ct);
        var arrived = slow.Received.Count;
        gate.SetResult();
        var deliveries = await WaitForDeliveriesAsync(waiting, all => all.Count == 5 && AreDelivered(all));

        // Assert
        arrived.Should().Be(1);
        deliveries.Should().HaveCount(5);
    }

    [Fact]
    public async Task Given_An_Instance_That_Died_With_A_Delivery_Another_One_Sends_It_Again()
    {
        // Arrange
        var id = await GivenAFailedStartAsync();
        var hold = Guid.CreateVersion7(Fixture.Clock.GetUtcNow());
        await GivenHeldLaneAsync(id, hold, TimeSpan.FromMinutes(3));

        // Act
        Fixture.Clock.Advance(TimeSpan.FromMinutes(1) + WebhookSender.Interval);
        var free = await Service<WebhookLanes>().TakeAsync(id, Ct);
        Fixture.Clock.Advance(TimeSpan.FromMinutes(2));
        var deliveries = await WaitForDeliveriesAsync(id, AreDelivered);

        // Assert
        free.Should().BeNull();
        deliveries[0].Tries.Should().Be(2);
    }

    [Fact]
    public async Task Given_An_Instance_That_Lost_Its_Hold_What_It_Reports_Late_Does_Not_Count()
    {
        // Arrange
        var id = await GivenAFailedStartAsync();
        var hold = Guid.CreateVersion7(Fixture.Clock.GetUtcNow());
        await GivenHeldLaneAsync(id, hold, TimeSpan.FromHours(1));
        var job = await LoadAsync<Crawlstone.Engine.Features.Jobs.Job>(id);
        var before = await DeliveriesOfAsync(id);
        var late = new WebhookBatch(Guid.Empty, job!, before);

        // Act
        await Service<WebhookLanes>().SettleAsync(late, [WebhookResult.Answered(200, TimeSpan.Zero)], Ct);
        var after = await DeliveriesOfAsync(id);
        var lane = await LoadAsync<WebhookLane>(id);

        // Assert
        lane!.Hold.Should().Be(hold);
        after[0].State.Should().Be(WebhookDeliveryState.Pending);
    }

    [Fact]
    public async Task Given_An_Answer_That_Can_Not_Be_Saved_At_First_The_Event_Is_Not_Sent_Again()
    {
        // Arrange
        var answer = new TaskCompletionSource();
        var receiver = NewReceiver();
        receiver.Answer = SiteAnswers.Held(answer.Task, SiteAnswers.Status(200));
        var id = await StartAsync(OneByOne(StartOnly(receiver), NewSite().Url("/a")));
        await receiver.WaitForAsync(1, Ct);
        Fixture.Settles.Fail(id, times: 2);

        // Act
        answer.SetResult();
        var deliveries = await WaitForDeliveriesAsync(id, AreDelivered);
        Fixture.Clock.Advance(WebhookLanes.LongestHold + WebhookSender.Interval);
        var left = await Service<WebhookLanes>().TakeAsync(id, Ct);

        // Assert
        left.Should().BeNull();
        deliveries[0].Tries.Should().Be(1);
        receiver.Received.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_An_Event_Crawlstone_Fails_On_It_Is_Due_Again_And_The_Others_Do_Not_Wait()
    {
        // Arrange
        var id = await GivenAFailedStartAsync();
        var hold = Guid.CreateVersion7(Fixture.Clock.GetUtcNow());
        await GivenHeldLaneAsync(id, hold, TimeSpan.FromHours(1));
        var job = await LoadAsync<Crawlstone.Engine.Features.Jobs.Job>(id);
        var batch = new WebhookBatch(hold, job!, await DeliveriesOfAsync(id));

        // Act
        await Service<WebhookLanes>().SettleAsync(batch, [WebhookResult.Unsent("Broken.")], Ct);
        var after = await DeliveriesOfAsync(id);
        var lane = await LoadAsync<WebhookLane>(id);

        // Assert
        after[0].Tries.Should().Be(2);
        after[0].DueAt.Should().Be(Fixture.Clock.GetUtcNow() + TimeSpan.FromMinutes(5));
        lane!.RestsUntil.Should().BeNull();
    }

    [Fact]
    public async Task Given_A_Job_Whose_Events_Are_All_Delivered_Nobody_Looks_For_More()
    {
        // Arrange
        var receiver = NewReceiver();

        // Act
        var id = await StartAsync(OneByOne(receiver.Webhook, NewSite().Url("/a")));
        await WaitForDeliveriesAsync(id, all => all.Count == 3 && AreDelivered(all));
        await Service<WebhookLanes>().TakeAsync(id, Ct);
        var lane = await LoadAsync<WebhookLane>(id);

        // Assert
        lane.Should().BeNull();
    }

    [Fact]
    public async Task Given_A_Job_That_Expired_What_Waits_For_Its_Receiver_Goes_With_It()
    {
        // Arrange
        var id = await GivenAFailedStartAsync();
        await WaitForEndAsync(id);
        await GivenHeldLaneAsync(id, Guid.Empty, TimeSpan.FromDays(3));
        Fixture.Clock.Advance(TimeSpan.FromDays(2));

        // Act
        await Sweep.SweepAsync(Ct);
        var lane = await LoadAsync<WebhookLane>(id);
        var deliveries = await DeliveriesOfAsync(id);

        // Assert
        lane.Should().BeNull();
        deliveries.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Delivery_Recorded_While_Its_Job_Expires_Nothing_Of_It_Comes_Back()
    {
        // Arrange
        var id = await GivenAFailedStartAsync();
        await WaitForEndAsync(id);
        await GivenHeldLaneAsync(id, Guid.Empty, TimeSpan.FromDays(3));
        await using var recording = NewSession();
        await Service<JobChanges>().LockAsync(recording, WebhookLane.LockOf(id), Ct);
        recording.Store((await recording.LoadAsync<WebhookLane>(id, Ct))!);
        recording.Store((await DeliveriesOfAsync(id)).ToArray());
        Fixture.Clock.Advance(TimeSpan.FromDays(2));

        // Act
        var sweep = Sweep.SweepAsync(Ct);
        await Task.WhenAny(sweep, WaitForWaiterAsync(WebhookLane.LockOf(id)));
        await recording.SaveChangesAsync(Ct);
        await sweep;
        var lane = await LoadAsync<WebhookLane>(id);
        var deliveries = await DeliveriesOfAsync(id);

        // Assert
        lane.Should().BeNull();
        deliveries.Should().BeEmpty();
    }

    // Only once the job has ended: its end writes the job anew, and with it the request the test took away
    [Fact]
    public async Task Given_A_Job_Whose_Request_Can_Not_Be_Read_Its_Events_Are_Given_Up()
    {
        // Arrange
        var id = await GivenAFailedStartAsync();
        await WaitForEndAsync(id);
        await using var session = NewSession();
        session.Patch<Crawlstone.Engine.Features.Jobs.Job>(id).Set(job => job.ProtectedRequest, "lost");
        await session.SaveChangesAsync(Ct);

        // Act
        Fixture.Clock.Advance(TimeSpan.FromMinutes(1) + WebhookSender.Interval);
        var deliveries = await WaitForDeliveriesAsync(id, all => all[0].State is not WebhookDeliveryState.Pending);

        // Assert
        deliveries[0].State.Should().Be(WebhookDeliveryState.GivenUp);
        deliveries[0].Error.Should().Be("The request of this job can't be read anymore.");
    }

    [Fact]
    public async Task Given_No_Secret_To_Sign_With_The_Events_Wait_Untried_And_Say_So()
    {
        // Arrange
        var receiver = NewReceiver();
        await GivenNoSecretAsync();

        // Act
        var id = await StartAsync(OneByOne(receiver.Webhook, NewSite().Urls(6)));
        await WaitForEndAsync(id);
        await WaitForDeliveriesAsync(id, all => all.Any(delivery => delivery.Error == WebhookClient.NoSecret));
        Fixture.Clock.Advance(WebhookLane.UnsignedRest + WebhookSender.Interval);
        var waiting = await WaitForDeliveriesAsync(id, all => all.All(delivery => delivery.Error is not null));
        await Service<WebhookSecret>().StartAsync(Ct);
        Fixture.Clock.Advance(WebhookLane.UnsignedRest + WebhookSender.Interval);
        var arrived = await WaitForDeliveriesAsync(id, AreDelivered);

        // Assert
        waiting.Should().OnlyContain(delivery =>
            delivery.State == WebhookDeliveryState.Pending
            && delivery.Tries == 0
            && delivery.Error == WebhookClient.NoSecret);
        arrived.Should().HaveCount(8);
        arrived.Should().OnlyContain(delivery => delivery.Error == null && delivery.Tries == 1);
        Fixture.Logs.Lines.Should().ContainSingle(line => line.Contains($"The events of job {id} wait"));
    }

    [Fact]
    public async Task Given_No_Secret_For_Half_A_Day_The_Events_Are_Given_Up()
    {
        // Arrange
        await GivenNoSecretAsync();
        var id = await StartAsync(OneByOne(StartOnly(NewReceiver()), NewSite().Url("/a")));
        await WaitForDeliveriesAsync(id, all => all[0].Error is not null);

        // Act
        Fixture.Clock.Advance(WebhookLane.LongestUnsigned + WebhookSender.Interval);
        var deliveries = await WaitForDeliveriesAsync(id, all => all[0].State is not WebhookDeliveryState.Pending);

        // Assert
        deliveries[0].State.Should().Be(WebhookDeliveryState.GivenUp);
        deliveries[0].Error.Should().Be(WebhookClient.NoSecret);
    }

    [Fact]
    public async Task Given_A_Cancel_While_The_Events_Are_Found_Unsigned_The_Lane_Does_Not_Rest()
    {
        // Arrange
        var id = await GivenAFailedStartAsync();
        var hold = Guid.CreateVersion7(Fixture.Clock.GetUtcNow());
        await GivenHeldLaneAsync(id, hold, TimeSpan.FromHours(1), isCancelled: true);
        var job = await LoadAsync<Crawlstone.Engine.Features.Jobs.Job>(id);
        var batch = new WebhookBatch(hold, job!, await DeliveriesOfAsync(id));

        // Act
        await Service<WebhookLanes>().SettleAsync(batch, [WebhookResult.Unsigned(WebhookClient.NoSecret)], Ct);
        var lane = await LoadAsync<WebhookLane>(id);

        // Assert
        (lane?.RestsUntil).Should().BeNull();
    }

    // As an instance has it whose stored secret lost its key
    private async Task GivenNoSecretAsync()
    {
        var editor = Service<ISettingsEditor>();
        var section = editor.Sections.Single(section => section.Key == WebhooksOptions.Section);
        var state = await editor.ReadAsync(section, Ct);
        var values = new Dictionary<string, string?>
        {
            [nameof(WebhooksOptions.SigningSecret)] = null
        };

        await editor.SaveAsync(section, values, state.Revision, Member, Ct);
    }

    // The receiver takes the second try
    private async Task<Guid> GivenAFailedStartAsync()
    {
        var receiver = NewReceiver();
        receiver.Answer = SiteAnswers.InTurn(SiteAnswers.Status(500), SiteAnswers.Status(200));
        var id = await StartAsync(OneByOne(StartOnly(receiver), NewSite().Url("/a")));
        await WaitForDeliveriesAsync(id, all => all[0].Tries == 1);

        return id;
    }

    private async Task GivenHeldLaneAsync(Guid id, Guid hold, TimeSpan time, bool isCancelled = false)
    {
        var lane = new WebhookLane
        {
            Id = id,
            IsCancelled = isCancelled
        };

        await using var session = NewSession();
        session.Store(lane.Taken(hold, Fixture.Clock.GetUtcNow() + time));
        await session.SaveChangesAsync(Ct);
    }

    private static bool AreDelivered(IReadOnlyList<WebhookDelivery> deliveries) =>
        deliveries.All(delivery => delivery.State is WebhookDeliveryState.Delivered);
}
