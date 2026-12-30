namespace Crawlstone.Engine.Extraction.Places;

// Places of several lines that one page holds together
internal sealed class HeldPlaces(IDisposable first, IDisposable second) : IDisposable
{
    public void Dispose()
    {
        first.Dispose();
        second.Dispose();
    }

    // The first is held already, and goes back when the second can't be had
    public static async Task<IDisposable> WithAsync(IDisposable first, Func<Task<IDisposable>> enterSecond)
    {
        try
        {
            return new HeldPlaces(first, await enterSecond());
        }
        catch
        {
            first.Dispose();
            throw;
        }
    }
}
