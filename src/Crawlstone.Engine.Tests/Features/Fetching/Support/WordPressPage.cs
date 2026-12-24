namespace Crawlstone.Engine.Tests.Features.Fetching.Support;

// A short page as WordPress and its plugins send it: complete, behind kilobytes of settings and small scripts
public static class WordPressPage
{
    public const string Contact =
        """
        <!doctype html><html lang="en"><head><title>Contact</title>
        <script>
        window._wpemojiSettings = {"baseUrl":"https:\/\/s.w.org\/images\/core\/emoji\/15.0.3\/72x72\/","ext":".png",
        "svgUrl":"https:\/\/s.w.org\/images\/core\/emoji\/15.0.3\/svg\/","svgExt":".svg",
        "source":{"concatemoji":"https:\/\/shop.example\/wp-includes\/js\/wp-emoji-release.min.js?ver=6.5"}};
        /*! It's a loader, don't edit it */
        !function(i,n){var o,s,e;function c(e){try{var t={supportTests:e,timestamp:(new Date).valueOf()};
        sessionStorage.setItem(o,JSON.stringify(t))}catch(e){}}function p(e,t,n){e.clearRect(0,0,e.canvas.width,
        e.canvas.height),e.fillText(t,0,0);var t=new Uint32Array(e.getImageData(0,0,e.canvas.width,
        e.canvas.height).data);return t.every(function(e,t){return e===n[t]})}function u(e,t,n){switch(t){
        case"flag":return n(e,"\ud83c\udff3\ufe0f\u200d\u26a7\ufe0f","\ud83c\udff3\ufe0f\u200b\u26a7\ufe0f")?!1:
        !n(e,"\ud83c\uddfa\ud83c\uddf3","\ud83c\uddfa\u200b\ud83c\uddf3");case"emoji":return!n(e,
        "\ud83d\udc26\u200d\u2b1b","\ud83d\udc26\u200b\u2b1b")}return!1}function f(e,t,n){var r="undefined"!=typeof
        WorkerGlobalScope&&self instanceof WorkerGlobalScope?new OffscreenCanvas(300,150):i.createElement("canvas"),
        a=r.getContext("2d",{willReadFrequently:!0}),o=(a.textBaseline="top",a.font="600 32px Arial",{});
        return e.forEach(function(e){o[e]=t(a,e,n)}),o}}(document,window._wpemojiSettings);
        </script>
        <script>
        // Doesn't run before consent
        window.dataLayer = window.dataLayer || [];
        function gtag(){dataLayer.push(arguments);}
        gtag("consent", "default", {"ad_storage":"denied","analytics_storage":"denied","wait_for_update":500});
        gtag("js", new Date()); gtag("config", "G-0000000000");
        var name = location.href.replace(/["']/g, "").split("/");
        </script>
        </head><body><header><a href="/">Home</a> <a href="/shop">Shop</a> <a href="/contact">Contact</a></header>
        <h1>Contact</h1><p>Write to us or call us. We answer within a day, from Monday to Friday.</p>
        <p>Example Shop, Main Street 1, 1010 Vienna. Phone 01 000 00 00.</p>
        <script id="contact-form-7-js-extra">
        var wpcf7 = {"api":{"root":"https:\/\/shop.example\/wp-json\/","namespace":"contact-form-7\/v1"},"cached":"1"};
        </script>
        <script id="elementor-frontend-js-before">
        var elementorFrontendConfig = {"environmentMode":{"edit":false,"wpPreview":false,"isScriptDebug":false},
        "i18n":{"shareOnFacebook":"Share on Facebook","shareOnX":"Share on X","pinIt":"Pin it","download":"Download",
        "downloadImage":"Download image","fullscreen":"Fullscreen","zoom":"Zoom","share":"Share",
        "playVideo":"Play Video","previous":"Previous","next":"Next","close":"Close",
        "a11yCarouselPrevSlideMessage":"Previous slide","a11yCarouselNextSlideMessage":"Next slide",
        "a11yCarouselFirstSlideMessage":"This is the first slide","a11yCarouselLastSlideMessage":
        "This is the last slide","a11yCarouselPaginationBulletMessage":"Go to slide"},"is_rtl":false,
        "breakpoints":{"xs":0,"sm":480,"md":768,"lg":1025,"xl":1440,"xxl":1600}};
        </script></body></html>
        """;
}
