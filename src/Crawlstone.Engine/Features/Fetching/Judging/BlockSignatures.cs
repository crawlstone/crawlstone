namespace Crawlstone.Engine.Features.Fetching.Judging;

/// <summary>Every refusal the judge knows. A new row gets a row in BlockSignatureTests.</summary>
internal static class BlockSignatures
{
    public static IReadOnlyList<BlockSignature> All { get; } =
    [
        new("Cloudflare")
        {
            ChallengeHeaders = [("cf-mitigated", "challenge")],
            HintHeaders = [("server", "cloudflare"), ("cf-ray", "")],
            Fragments =
            [
                ["<title>Just a moment..."],
                ["/cdn-cgi/challenge-platform/"],
                ["_cf_chl_opt"],
                ["Attention Required!", "Cloudflare"],
                ["error code: 1020"]
            ]
        },
        new("AWS WAF")
        {
            ChallengeHeaders = [("x-amzn-waf-action", "challenge"), ("x-amzn-waf-action", "captcha")],
            Fragments = [["awswaf.com"]]
        },
        new("DataDome")
        {
            HintHeaders = [("x-datadome", "")],
            HintCookies = ["datadome="],
            Fragments = [["var dd={"], ["geo.captcha-delivery.com"], ["ct.captcha-delivery.com"]]
        },
        new("Akamai")
        {
            HintHeaders = [("server", "AkamaiGHost")],
            HintCookies = ["_abck=", "bm_sz="],
            Fragments = [["Access Denied", "Reference #"]],
            OkFragments = [["/_sec/verify?provider=interstitial"], ["sec-if-cpt-container"]]
        },
        new("HUMAN")
        {
            HintCookies = ["_px3=", "_pxhd="],
            Fragments = [["_pxAppId"], ["captcha.px-cdn.net"]],
            OkFragments = [["id=\"px-captcha\""]]
        },
        new("Imperva")
        {
            HintHeaders = [("x-iinfo", "")],
            HintCookies = ["incap_ses_"],

            // Good pages load it too
            OkFragments = [["_Incapsula_Resource"]],
            MostOkText = 0
        },
        new("Imperva")
        {
            // The browser shows what the frame of the refusal says
            OkFragments = [["Incapsula incident ID"]]
        },
        new("Anubis")
        {
            OkFragments = [["id=\"anubis_challenge\""]],

            // It explains itself at length
            MostOkText = HtmlScanner.EnoughText - 1
        },
        new("Fastly")
        {
            OkFragments = [["<title>Client Challenge</title>", "/_fs-ch-"]]
        },
        new("Amazon")
        {
            OkFragments =
            [
                ["action=\"/errors/validateCaptcha\""],
                ["um mit dem Einkauf fortzufahren", "Amazon.com"],
                ["Click the button below to continue shopping", "Amazon.com"]
            ]
        },
        new("a browser check")
        {
            OkFragments =
            [
                ["checking your browser before accessing"],
                ["<title>checking your browser"],
                ["<h1>checking your browser"]
            ]
        },
        new("DuckDuckGo")
        {
            Fragments = [["anomaly.js"], ["id=\"challenge-form\""]]
        },
        new("a network filter")
        {
            Fragments = [["automated queries"], ["unusual traffic"]]
        }
    ];
}
