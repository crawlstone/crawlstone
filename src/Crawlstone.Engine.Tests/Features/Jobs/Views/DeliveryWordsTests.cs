using Crawlstone.Engine.Features.Jobs;
using Crawlstone.Engine.Features.Jobs.Views;
using Crawlstone.Engine.Features.Jobs.Webhooks;

namespace Crawlstone.Engine.Tests.Features.Jobs.Views;

public class DeliveryWordsTests : UnitTestBase
{
    private static WebhookDelivery Delivery =>
        new()
        {
            Id = Guid.Empty,
            JobId = Guid.Empty,
            Number = 1,
            Event = WebhookEvent.Page,
            CreatedAt = DateTimeOffset.UnixEpoch,
            DueAt = DateTimeOffset.UnixEpoch
        };

    [Theory]
    [InlineData(null, "The receiver gave no answer within 10 seconds.", "No answer in time")]
    [InlineData(null, "Crawlstone failed on this event.", "Crawlstone couldn't send it")]
    [InlineData(null, WebhookClient.HttpsOnly, "Not sent, the settings allow https only")]
    [InlineData(null, "No such host is known: hooks.internal.example", "Couldn't reach the receiver")]
    [InlineData(503, "The receiver answered 503.", "Answered HTTP 503")]
    public void Given_A_Try_Its_Outcome_Is_Said_Without_The_Sender_s_Words(int? status, string error, string words)
    {
        // Arrange
        var delivery = Delivery with { Attempts = [new(DateTimeOffset.UnixEpoch, status, error, 12)] };

        // Act
        var answer = DeliveryWords.AnswerOf(delivery);

        // Assert
        answer.Should().Be(words);
    }

    [Theory]
    [InlineData("The page has expired.", "The page had expired")]
    [InlineData("The request of this job can't be read anymore.", "The job's request couldn't be read")]
    [InlineData(WebhookLaneChange.StaysSilent, "Not sent, the receiver gave no answer before")]
    [InlineData(WebhookLaneChange.Cancelled, "Not sent, the job was cancelled")]
    [InlineData(WebhookClient.NoSecret, "Not sent, there was no signing secret")]
    [InlineData("Refused by hooks.internal.example.", "Not sent")]
    public void Given_An_Event_Given_Up_Unsent_It_Is_Said_Why(string error, string words)
    {
        // Act
        var answer = DeliveryWords.AnswerOf(Delivery.GivenUp(error));

        // Assert
        answer.Should().Be(words);
    }

    [Fact]
    public void Given_An_Event_That_Can_Not_Be_Signed_It_Says_What_It_Waits_For()
    {
        // Arrange
        var tried = Delivery with { Attempts = [new(DateTimeOffset.UnixEpoch, 503, "The receiver answered 503.", 12)] };

        // Act
        var answers = new[] { Delivery, tried }
            .Select(delivery => DeliveryWords.AnswerOf(delivery with { Error = WebhookClient.NoSecret }));

        // Assert
        answers.Should().AllBe("Needs a signing secret");
    }

    [Fact]
    public void Given_An_Event_Not_Tried_Yet_It_Says_So()
    {
        // Act
        var answer = DeliveryWords.AnswerOf(Delivery);

        // Assert
        answer.Should().Be("Not tried yet");
    }
}
