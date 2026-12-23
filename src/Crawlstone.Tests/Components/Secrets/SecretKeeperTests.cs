using Crawlstone.Components.Secrets;
using Crawlstone.Tests.Components.Secrets.Support;

namespace Crawlstone.Tests.Components.Secrets;

public class SecretKeeperTests : SecretTestBase
{
    public SecretKeeperTests() => JSInterop.Mode = JSRuntimeMode.Loose;

    [Fact]
    public async Task Given_A_Browser_That_Does_Not_Answer_Nothing_Is_Made()
    {
        // Arrange
        var made = 0;
        JSInterop.SetupVoid("Date.now").SetException(new TaskCanceledException());

        // Act
        var isAnswered = await Keeper.MakeAsync(() => Made(ref made));

        // Assert
        made.Should().Be(0);
        isAnswered.Should().BeFalse();
        Keeper.MustStay.Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Browser_Still_To_Answer_Nothing_Is_Made_Until_It_Does()
    {
        // Arrange
        var made = 0;
        var answer = JSInterop.SetupVoid("Date.now");

        // Act
        var making = Keeper.MakeAsync(() => Made(ref made));
        var before = made;
        answer.SetVoidResult();
        await making;

        // Assert
        before.Should().Be(0);
        made.Should().Be(1);
    }

    [Fact]
    public async Task Given_A_Secret_On_Its_Way_A_Second_One_Is_Not_Made()
    {
        // Arrange
        var made = 0;
        var first = new TaskCompletionSource<string?>();
        var making = Keeper.MakeAsync(() => first.Task);

        // Act
        await Keeper.MakeAsync(() => Made(ref made));
        first.SetResult(Secret);
        await making;

        // Assert
        made.Should().Be(0);
        Keeper.Secret.Should().Be(Secret);
    }

    [Fact]
    public async Task Given_A_Secret_On_Screen_A_Second_One_Is_Not_Made()
    {
        // Arrange
        var made = 0;
        await MakeAsync();

        // Act
        await Keeper.MakeAsync(() => Made(ref made));

        // Assert
        made.Should().Be(0);
        Keeper.Secret.Should().Be(Secret);
    }

    [Fact]
    public async Task Given_A_Refusal_Nothing_Shows_And_Nobody_Is_Held()
    {
        // Act
        var isAnswered = await Keeper.MakeAsync(() => Task.FromResult<string?>(null));

        // Assert
        isAnswered.Should().BeTrue();
        Keeper.IsShowing.Should().BeFalse();
        Keeper.MustStay.Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Change_That_Fails_The_Next_One_Runs()
    {
        // Arrange
        var fail = () => Keeper.RunAsync(() => throw new InvalidOperationException("Down."));
        await fail.Should().ThrowAsync<InvalidOperationException>();

        // Act
        await MakeAsync();

        // Assert
        Keeper.IsShowing.Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Secret_Before_A_Copy_It_Cannot_Be_Put_Away()
    {
        // Arrange
        await MakeAsync();

        // Act
        Keeper.PutAway();

        // Assert
        Keeper.IsShowing.Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Secret_Still_On_Screen_It_Is_Not_Forgotten()
    {
        // Arrange
        await MakeAsync();

        // Act
        Keeper.Forget();

        // Assert
        Keeper.Secret.Should().Be(Secret);
    }

    [Fact]
    public async Task Given_An_Earlier_Secret_The_Next_One_Needs_A_Copy_Of_Its_Own()
    {
        // Arrange
        await MakeAsync();
        Keeper.CopyTried();
        Keeper.PutAway();

        // Act
        await MakeAsync();
        Keeper.PutAway();

        // Assert
        Keeper.IsShowing.Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Replaced_Secret_It_Goes_Only_Once_The_Browser_Has_Told()
    {
        // Arrange
        await MakeAsync();
        Keeper.CopyTried();

        // Act
        Keeper.Replaced(true);
        Keeper.PutAway();
        var before = (Keeper.IsShowing, Keeper.MustStay);
        Keeper.ReplacementShown();
        var held = Keeper.MustStay;
        Keeper.PutAway();

        // Assert
        before.Should().Be((true, true));
        held.Should().BeFalse();
        Keeper.IsShowing.Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Late_Word_About_An_Earlier_Secret_The_New_One_Must_Be_Stored()
    {
        // Arrange
        await MakeAsync();

        // Act
        Keeper.ReplacementShown();

        // Assert
        Keeper.MustBeStored.Should().BeTrue();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Given_A_Page_That_Is_Gone_Nothing_Is_Made(bool isAsked)
    {
        // Arrange
        var made = 0;
        var answer = JSInterop.SetupVoid("Date.now");
        if (!isAsked) Keeper.Leave();
        var making = Keeper.MakeAsync(() => Made(ref made));

        // Act
        Keeper.Leave();
        answer.SetVoidResult();
        await making;

        // Assert
        made.Should().Be(0);
    }

    private Task<bool> MakeAsync() => Keeper.MakeAsync(() => Task.FromResult<string?>(Secret));

    private static Task<string?> Made(ref int count)
    {
        count++;
        return Task.FromResult<string?>("fake-second-secret");
    }
}
