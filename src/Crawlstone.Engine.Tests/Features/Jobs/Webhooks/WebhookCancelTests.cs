using Crawlstone.Engine.Features.Jobs;
using Crawlstone.Engine.Features.Jobs.Webhooks;
using Crawlstone.Engine.Tests.Features.Jobs.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.AspNetCore.Http;

namespace Crawlstone.Engine.Tests.Features.Jobs.Webhooks;

// Who cancels a job may do it to stop calls to a wrong receiver
public class WebhookCancelTests(JobsFixture fixture) : JobsTestBase(fixture)
{
    private const string Reason = "The job was cancelled.";

    // A receiver that is silent has all of them wait after one try
    [Theory]
    [InlineData(500, 3)]
    [InlineData(0, 1)]
    public async Task Given_Events_That_Wait_For_Their_Next_Try_None_Is_Sent_Anymore(int status, int tries)
    {
        // Arrange
        var receiver = NewReceiver();
        receiver.Answer = AnswerOf(status);
        var id = await GivenJobAtItsLastPageAsync(receiver);
        await WaitForDeliveriesAsync(id, all => all.Count == 3 && all.Sum(delivery => delivery.Tries) == tries);

        // Act
        await Canceller.CancelAsync(id, Member, Ct);
        var deliveries = await WaitForDeliveriesAsync(id, AreDone);
        Fixture.Clock.Advance(TimeSpan.FromMinutes(21) + WebhookSender.Interval);
        var lane = await LoadAsync<WebhookLane>(id);

        // Assert
        lane.Should().BeNull();
        deliveries.Should().HaveCount(3);
        deliveries.Should().OnlyContain(delivery => delivery.Error == Reason);
        deliveries.Should().OnlyContain(delivery => delivery.State == WebhookDeliveryState.GivenUp);
        receiver.Received.Should().HaveCount(tries);
        Fixture.Logs.Lines.Should().ContainSingle(line => line.Contains($"Gave up 3 waiting events of job {id}"));
    }

    [Theory]
    [InlineData(200, WebhookDeliveryState.Delivered)]
    [InlineData(500, WebhookDeliveryState.GivenUp)]
    [InlineData(0, WebhookDeliveryState.GivenUp)]
    public async Task Given_An_Event_On_Its_Way_Its_Answer_Counts_And_The_Others_Are_Given_Up(
        int status, WebhookDeliveryState state)
    {
        // Arrange
        var answer = new TaskCompletionSource();
        var receiver = NewReceiver();
        receiver.Answer = SiteAnswers.Held(answer.Task, AnswerOf(status));
        var id = await GivenJobAtItsLastPageAsync(receiver);
        await receiver.WaitForAsync(1, Ct);

        // Act
        await Canceller.CancelAsync(id, Member, Ct);
        answer.SetResult();
        var deliveries = await WaitForDeliveriesAsync(id, AreDone);

        // Assert
        deliveries.Should().HaveCount(3);
        deliveries[0].Tries.Should().Be(1);
        deliveries[0].State.Should().Be(state);
        receiver.Received.Should().ContainSingle();
        deliveries.Skip(1).Should().OnlyContain(delivery => delivery.Error == Reason);
    }

    [Fact]
    public async Task Given_An_Instance_That_Died_With_The_Lane_The_Next_One_Sends_Nothing()
    {
        // Arrange
        var receiver = NewReceiver();
        receiver.Answer = SiteAnswers.Status(500);
        var id = await GivenJobAtItsLastPageAsync(receiver);
        await WaitForDeliveriesAsync(id, all => all.Count == 3 && all.All(delivery => delivery.Tries == 1));
        await GivenHeldLaneAsync(id, TimeSpan.FromMinutes(2));

        // Act
        await Canceller.CancelAsync(id, Member, Ct);
        Fixture.Clock.Advance(TimeSpan.FromMinutes(2) + WebhookSender.Interval);
        await WaitForDeliveriesAsync(id, AreDone);

        // Assert
        receiver.Received.Should().HaveCount(3);
    }

    // Two pages are done, the third one doesn't answer
    private async Task<Guid> GivenJobAtItsLastPageAsync(WebhookReceiver receiver)
    {
        var held = new HeldPages(1);
        var site = NewSite();
        site.Answer = (request, ct) => request.Url.AbsolutePath == "/3"
            ? held.AnswerAsync(request, ct)
            : Task.FromResult(ScriptedSite.PageOf(request.Url));

        var id = await StartAsync(OneByOne(receiver.Webhook, site.Urls(3)));
        await held.Arrived.WaitAsync(Ct);

        return id;
    }

    private async Task GivenHeldLaneAsync(Guid id, TimeSpan time)
    {
        var lane = new WebhookLane
        {
            Id = id
        };

        await using var session = NewSession();
        session.Store(lane.Taken(Guid.CreateVersion7(Fixture.Clock.GetUtcNow()), Fixture.Clock.GetUtcNow() + time));
        await session.SaveChangesAsync(Ct);
    }

    // Zero breaks the connection off
    private static RequestDelegate AnswerOf(int status) =>
        status == 0
            ? SiteAnswers.Reset()
            : SiteAnswers.Status(status);

    private static bool AreDone(IReadOnlyList<WebhookDelivery> deliveries) =>
        deliveries.All(delivery => delivery.State is not WebhookDeliveryState.Pending);
}
