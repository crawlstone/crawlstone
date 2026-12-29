namespace Crawlstone.Engine.Infrastructure.Urls;

internal static class HostNames
{
    extension(Uri url)
    {
        // System.Uri takes a host no name can be, as one with a zero-width joiner, and throws once it is read
        public bool HasReadableHost
        {
            get
            {
                try
                {
                    return url.IdnHost is not null;
                }
                catch (UriFormatException)
                {
                    return false;
                }
            }
        }
    }
}
