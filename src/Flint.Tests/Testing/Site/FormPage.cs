namespace Flint.Tests.Testing.Site;

// A page with a form that must not be sent twice, and the page behind it, which leads on
public static class FormPage
{
    public const string Html =
        """
        <!doctype html>
        <title>Order</title>
        <h1>Order form</h1>
        <form method="post" action="/order"><input name="item" value="1"><button id="send">Send</button></form>
        """;

    public const string Sent =
        """
        <!doctype html>
        <title>Sent</title>
        <h1>Thank you</h1>
        <p>The order has arrived and is on its way.</p>
        <a id="next" href="/next">Next</a>
        """;

    // What a site shows that takes Flint for a robot
    public const string Challenge =
        "<html><head><title>Just a moment...</title></head><body></body></html>";
}
