namespace Crawlstone.Engine.Features.Fetching.Browsing;

/// <summary>
/// Services of ads, tracking and consent banners, written for Crawlstone from what is publicly known.
/// </summary>
internal static class AdHosts
{
    private static readonly HashSet<string> Domains =
        new(
            [
                // Ads
                "2mdn.net", "33across.com", "360yield.com", "3lift.com", "a-mo.net", "ad-delivery.net", "ad.gt",
                "adcolony.com", "adform.net", "adition.com", "adkernel.com", "admixer.net", "adnxs.com",
                "adnxs-simple.com", "adroll.com", "ads-twitter.com", "adsafeprotected.com", "adsrvr.org", "adtago.at",
                "adthrive.com", "advertising.com", "adzerk.net", "amazon-adsystem.com", "aniview.com", "aralego.com",
                "bidswitch.net", "bidr.io", "bluekai.com", "carbonads.com", "carbonads.net", "casalemedia.com",
                "connatix.com", "contextweb.com", "criteo.com", "criteo.net", "districtm.io", "doubleclick.net",
                "doubleverify.com", "emxdgt.com", "exoclick.com", "ezoic.net", "gumgum.com", "googleadservices.com",
                "googlesyndication.com", "googletagservices.com", "imasdk.googleapis.com", "indexww.com",
                "inmobi.com", "justpremium.com", "kargo.com", "lijit.com", "liadm.com", "media.net", "mediavine.com",
                "mgid.com", "moatads.com", "mopub.com", "nativo.com", "openx.net", "outbrain.com", "outbrainimg.com",
                "popads.net", "propellerads.com", "pubmatic.com", "pubmine.com", "revcontent.com", "rfihub.com",
                "rlcdn.com", "rubiconproject.com", "serving-sys.com", "sharethrough.com", "smaato.net",
                "smartadserver.com", "sonobi.com", "sovrn.com", "spotxchange.com", "taboola.com",
                "taboolasyndication.com", "teads.tv", "tremorhub.com", "tribalfusion.com", "undertone.com",
                "unrulymedia.com", "yieldlab.net", "yieldlove.com", "yieldmo.com", "zedo.com",

                // Tracking
                "adjust.com", "agkn.com", "amplitude.com", "app-measurement.com", "appsflyer.com", "bat.bing.com",
                "branch.io", "bugsnag.com", "chartbeat.com", "chartbeat.net", "clarity.ms", "cloudflareinsights.com",
                "connect.facebook.net", "crazyegg.com", "crwdcntrl.net", "demdex.net", "everesttech.net",
                "exelator.com", "etracker.com", "etracker.de", "eyeota.net", "facebook.net", "fullstory.com",
                "google-analytics.com", "googletagmanager.com", "heap.io", "heapanalytics.com", "hotjar.com",
                "hotjar.io", "hs-analytics.net", "hs-banner.com", "id5-sync.com", "imrworldwide.com", "ioam.de",
                "kissmetrics.com", "krxd.net", "logrocket.com", "luckyorange.com", "mathtag.com", "matomo.cloud",
                "mixpanel.com", "mouseflow.com", "mxpnl.com", "newrelic.com", "nr-data.net", "omtrdc.net",
                "optimizely.com", "parsely.com", "permutive.com", "pingdom.net", "plausible.io",
                "px.ads.linkedin.com", "quantcount.com", "quantserve.com", "scorecardresearch.com", "segment.com",
                "segment.io", "sentry-cdn.com", "smartlook.com", "snap.licdn.com", "statcounter.com", "tapad.com",
                "tiqcdn.com", "tns-counter.ru", "mc.yandex.ru", "visualwebsiteoptimizer.com", "vwo.com",
                "wt-safetag.com", "zemanta.com"
            ],
            StringComparer.OrdinalIgnoreCase);

    private static readonly HashSet<string> ConsentDomains =
        new(
            [
                "axept.io", "consensu.org", "consentmanager.net", "cookie-script.com", "cookiebot.com",
                "cookiefirst.com", "cookielaw.org", "cookiepro.com", "didomi.io", "iubenda.com", "onetrust.com",
                "osano.com", "privacy-center.org", "privacy-mgmt.com", "quantcast.com", "quantcast.mgr.consensu.org",
                "sourcepoint.com", "trustarc.com", "trustcommander.net", "usercentrics.eu"
            ],
            StringComparer.OrdinalIgnoreCase);

    /// <summary>Whether the host is one of them or below one.</summary>
    public static bool Contains(string host) => IsIn(Domains, host) || IsConsentService(host);

    public static bool IsConsentService(string host) => IsIn(ConsentDomains, host);

    private static bool IsIn(HashSet<string> domains, string host)
    {
        while (true)
        {
            if (domains.Contains(host)) return true;

            var dot = host.IndexOf('.');
            if (dot < 0) return false;

            host = host[(dot + 1)..];
        }
    }
}
