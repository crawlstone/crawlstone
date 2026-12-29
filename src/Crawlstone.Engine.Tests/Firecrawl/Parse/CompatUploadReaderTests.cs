using Crawlstone.Engine.Fetch.Options;
using Crawlstone.Engine.Firecrawl.Parse;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Microsoft.AspNetCore.Http;

namespace Crawlstone.Engine.Tests.Firecrawl.Parse;

public class CompatUploadReaderTests : UnitTestBase
{
    [Theory]
    [InlineData(500, 50)]
    [InlineData(5, 5)]
    public async Task Given_A_File_Past_The_Setting_Or_What_The_Reader_Takes_It_Is_Refused(int setting, int allowed)
    {
        // Arrange
        var fetching = new OptionsMonitorStub<FetchingOptions>(new FetchingOptions { MaxBodyMegabytes = setting });
        var reader = new CompatUploadReader(fetching, new UploadRoom(), TimeProvider.System);
        var caller = new Caller(CallerKind.User, null, "Anna Gruber");
        var request = RequestWith(allowed * 1024 * 1024 + 1);

        // Act
        var refused = await Record.ExceptionAsync(() => reader.ReadAsync(request, caller, Ct));

        // Assert
        refused.Assert.Refused(ErrorCode.TooLarge);
        refused!.Message.Should().Be($"The file is larger than {allowed} MB.");
    }

    // A form that has been read already, as only its size counts
    private static HttpRequest RequestWith(long bytes)
    {
        var file = new FormFile(Stream.Null, 0, bytes, "file", "a.pdf");
        var context = new DefaultHttpContext();
        context.Request.ContentType = "multipart/form-data; boundary=b";
        context.Request.Form = new FormCollection([], new FormFileCollection { file });

        return context.Request;
    }
}
