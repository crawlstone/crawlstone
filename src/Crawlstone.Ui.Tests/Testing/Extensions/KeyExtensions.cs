namespace Crawlstone.Ui.Tests.Testing.Extensions;

// A key pressed with a modifier the widgets leave to the browser, named as the DOM does: Alt, Control or Meta
public static class KeyExtensions
{
    extension(Key key)
    {
        public Key HeldWith(string modifier) =>
            modifier switch
            {
                "Alt" => key + Key.Alt,
                "Control" => key + Key.Control,
                "Meta" => key + Key.Command,
                _ => throw new ArgumentOutOfRangeException(nameof(modifier), modifier, "Not a modifier")
            };
    }
}
