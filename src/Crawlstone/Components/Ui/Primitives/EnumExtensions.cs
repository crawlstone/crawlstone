using System.Text;

namespace Crawlstone.Components.Ui.Primitives;

public static class EnumExtensions
{
    extension(Enum value)
    {
        /// <summary>
        /// The kebab-case name stylesheets select on: <c>ButtonSize.ExtraSmall</c> is "extra-small", and a number is a
        /// word of its own, so <c>Rotate3d</c> is "rotate-3d" as Lucide spells it.
        /// </summary>
        public string DataValue => Kebab(value.ToString());
    }

    private static string Kebab(string name)
    {
        var kebab = new StringBuilder(name.Length + 4);

        foreach (var character in name)
        {
            if (StartsWord(kebab, character)) kebab.Append('-');
            kebab.Append(char.ToLowerInvariant(character));
        }

        return kebab.ToString();
    }

    private static bool StartsWord(StringBuilder kebab, char character) =>
        kebab.Length > 0
        && (char.IsUpper(character) || (char.IsDigit(character) && char.IsLetter(kebab[^1])));
}
