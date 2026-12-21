namespace Flint.Features.Fetching.Judging;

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
            Fragments = [["Access Denied", "Reference #"]]
        },
        new("HUMAN")
        {
            HintCookies = ["_px3=", "_pxhd="],
            Fragments = [["_pxAppId"], ["id=\"px-captcha\""], ["captcha.px-cdn.net"]]
        },
        new("Imperva")
        {
            AnswersOk = true,
            HintHeaders = [("x-iinfo", "")],
            HintCookies = ["incap_ses_"],
            Fragments = [["_Incapsula_Resource"], ["Incapsula incident ID"]]
        },
        new("Anubis")
        {
            AnswersOk = true,
            Fragments = [["id=\"anubis_challenge\""]]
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
