using Crawlstone.Engine.Features.Fetching.Judging;
using Crawlstone.Engine.Tests.Features.Fetching.Support;

namespace Crawlstone.Engine.Tests.Features.Fetching.Judging;

public class BlockSignatureTests : UnitTestBase
{
    [Theory]
    [InlineData("Cloudflare", 503, "<title>Just a moment...</title>")]
    [InlineData("Cloudflare", 503, "<script src=\"/cdn-cgi/challenge-platform/h/b/orchestrate\"></script>")]
    [InlineData("Cloudflare", 503, "<script>window._cf_chl_opt={}</script>")]
    [InlineData("Cloudflare", 401, "<h1>Attention Required! | Cloudflare</h1>")]
    [InlineData("Cloudflare", 429, "error code: 1020")]
    [InlineData("AWS WAF", 202, "<script src=\"https://x.token.awswaf.com/challenge.js\"></script>")]
    [InlineData("AWS WAF", 405, "<script src=\"https://x.captcha.awswaf.com/captcha.js\"></script>")]
    [InlineData("DataDome", 403, "<script>var dd={'rt':'c'}</script>")]
    [InlineData("DataDome", 403, "<iframe src=\"https://geo.captcha-delivery.com/captcha\"></iframe>")]
    [InlineData("DataDome", 403, "<script src=\"https://ct.captcha-delivery.com/c.js\"></script>")]
    [InlineData("Akamai", 403, "<h1>Access Denied</h1> Reference #18.2d3e")]
    [InlineData("HUMAN", 403, "<script>window._pxAppId='PX1'</script>")]
    [InlineData("HUMAN", 403, "<div id=\"px-captcha\"></div>")]
    [InlineData("HUMAN", 403, "<script src=\"https://captcha.px-cdn.net/PX1/captcha.js\"></script>")]
    [InlineData("Imperva", 200, "<iframe src=\"/_Incapsula_Resource?x=1\"></iframe>")]
    [InlineData("Imperva", 200, "<div>Request unsuccessful. Incapsula incident ID: 1-2</div>")]
    [InlineData("Imperva", 403, "Request unsuccessful. Incapsula incident ID: 1-2")]
    [InlineData("Anubis", 200, "<script id=\"anubis_challenge\" type=\"application/json\">{}</script>")]
    [InlineData("Fastly", 200, "<title>Client Challenge</title><script src=\"/_fs-ch-1T1/script.js\"></script>")]
    [InlineData("Fastly", 200, "<TITLE>Client Challenge</TITLE><p>A required part of this site</p>/_fs-ch-1T1/")]
    [InlineData("Akamai", 200, "<script src=\"/_sec/verify?provider=interstitial\"></script>")]
    [InlineData("Akamai", 200, "<div id=\"sec-if-cpt-container\"></div>")]
    [InlineData("HUMAN", 200, "<h1>Robot or human?</h1><div id=\"px-captcha\"></div>")]
    [InlineData("Amazon", 200, "<form method=\"get\" action=\"/errors/validateCaptcha\"><button></button></form>")]
    [InlineData("Amazon", 200, "<h4>Klicke auf die Schaltfläche unten, um mit dem Einkauf fortzufahren</h4> © Amazon.com, Inc.")]
    [InlineData("Amazon", 503, "<h4>Click the button below to continue shopping</h4> © Amazon.com, Inc.")]
    [InlineData("a browser check", 200, "<h1>Checking your browser before accessing forum.example</h1>")]
    [InlineData("a browser check", 200, "<title>Checking your browser ...</title><p>One moment</p>")]
    [InlineData("DuckDuckGo", 202, "<script src=\"/anomaly.js\"></script>")]
    [InlineData("DuckDuckGo", 202, "<form id=\"challenge-form\"></form>")]
    [InlineData("a network filter", 403, "We detected automated queries from your network")]
    [InlineData("a network filter", 503, "Our systems have detected unusual traffic")]
    public void Given_A_Vendors_Challenge_Page_The_Vendor_Is_Named(string vendor, int status, string body)
    {
        // Act
        var verdict = PageJudge.Judge(FetchedPages.Html(body, status));

        // Assert
        verdict.State.Should().Be(PageState.Blocked);
        verdict.Reason.Should().Be($"Refused by {vendor}");
    }

    // What short good pages have in common with a wall
    [Theory]
    [InlineData("<p>Your cart is empty. Click the button below to continue shopping.</p><button>Shop</button>")]
    [InlineData("<p>Sign in to go on</p><script src=\"/_Incapsula_Resource?SWJIYLWA=1\"></script>")]
    [InlineData("<p>Sign in to go on</p><script>window._pxAppId='PX1'</script>")]
    [InlineData("<p>Sign in to go on</p><script src=\"/_fs-ch-1T1/script.js\"></script>")]
    [InlineData("<title>Client Challenge</title><p>Our coaches welcome every client to the winter challenge.</p>")]
    [InlineData("<h1>Access Denied</h1><p>A film of 1998</p>")]
    [InlineData("<p>Trouble with a page? Start by checking your browser and its version.</p>")]
    [InlineData("<p>If no video plays, try checking your browser settings.</p><script src=\"/player.js\"></script>")]
    [InlineData("<p>We have seen unusual traffic on the A1 today.</p>")]
    public void Given_A_Short_Page_With_Something_Of_A_Wall_It_Is_No_Refusal(string body)
    {
        // Act
        var verdict = PageJudge.Judge(FetchedPages.Html(body));

        // Assert
        verdict.State.Should().Be(PageState.Ok);
    }

    [Theory]
    [InlineData("<form action=\"/errors/validateCaptcha\"></form>")]
    [InlineData("<title>Client Challenge</title><script src=\"/_fs-ch-1T1/script.js\"></script>")]
    [InlineData("<div id=\"px-captcha\"></div>")]
    public void Given_A_Page_With_Text_Of_Its_Own_The_Marks_Of_A_Wall_Do_Not_Count(string mark)
    {
        // Arrange
        var page = FetchedPages.Html($"{mark}<p>{new string('a', 501)}</p>");

        // Act
        var verdict = PageJudge.Judge(page);

        // Assert
        verdict.State.Should().Be(PageState.Ok);
    }

    [Theory]
    [InlineData("Cloudflare", "cf-mitigated", "challenge")]
    [InlineData("AWS WAF", "x-amzn-waf-action", "challenge")]
    [InlineData("AWS WAF", "x-amzn-waf-action", "captcha")]
    public void Given_A_Challenge_Header_The_Status_Does_Not_Matter(string vendor, string header, string value)
    {
        // Arrange
        var page = FetchedPages.Html(Data.Of<FetchingTestData>().Page).With(header, value);

        // Act
        var verdict = PageJudge.Judge(page);

        // Assert
        verdict.State.Should().Be(PageState.Blocked);
        verdict.Reason.Should().Be($"Challenge by {vendor}");
    }

    [Theory]
    [InlineData("Cloudflare", "server", "cloudflare")]
    [InlineData("Cloudflare", "cf-ray", "8f1a-VIE")]
    [InlineData("DataDome", "x-datadome", "protected")]
    [InlineData("DataDome", "set-cookie", "lang=de; Path=/, datadome=abc; Path=/")]
    [InlineData("Akamai", "server", "AkamaiGHost")]
    [InlineData("Akamai", "set-cookie", "_abck=1; Path=/")]
    [InlineData("Akamai", "set-cookie", "bm_sz=1; Path=/")]
    [InlineData("HUMAN", "set-cookie", "_px3=1; Path=/")]
    [InlineData("HUMAN", "set-cookie", "_pxhd=1; Path=/")]
    [InlineData("Imperva", "x-iinfo", "1-2-3")]
    [InlineData("Imperva", "set-cookie", "incap_ses_12_34=1; Path=/")]
    public void Given_A_Header_Of_Good_Pages_It_Only_Names_Who_Refused(string vendor, string header, string value)
    {
        // Arrange
        var article = Data.Of<FetchingTestData>().Page;

        // Act
        var good = PageJudge.Judge(FetchedPages.Html(article).With(header, value));
        var refused = PageJudge.Judge(FetchedPages.Html(article, 403).With(header, value));

        // Assert
        good.State.Should().Be(PageState.Ok);
        refused.Reason.Should().Be($"The site answered 403 through {vendor}");
    }
}
