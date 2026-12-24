using System.Buffers.Binary;
using System.Buffers.Text;

namespace Crawlstone.Engine.Features.Jobs;

/// <summary>How long a part of a list is, and the cursors between two parts, which mean nothing to a caller.</summary>
internal static class ListRules
{
    private const int DefaultLimit = 50;

    private const int MaxLimit = 200;

    public static int LimitOf(int? asked) =>
        asked is < 1 or > MaxLimit
            ? throw JobRefusals.Of("limit", $"The limit must be between 1 and {MaxLimit}.")
            : asked ?? DefaultLimit;

    public static string CursorOf(Guid id) => Base64Url.EncodeToString(id.ToByteArray(bigEndian: true));

    public static string CursorOf(int place)
    {
        var bytes = new byte[sizeof(int)];
        BinaryPrimitives.WriteInt32BigEndian(bytes, place);

        return Base64Url.EncodeToString(bytes);
    }

    public static Guid? IdOf(string? cursor) =>
        cursor is null
            ? null
            : new Guid(BytesOf(cursor, 16), bigEndian: true);

    public static int? PlaceOf(string? cursor) =>
        cursor is null
            ? null
            : BinaryPrimitives.ReadInt32BigEndian(BytesOf(cursor, sizeof(int)));

    private static byte[] BytesOf(string cursor, int length)
    {
        var bytes = new byte[length];
        var isValid = Base64Url.IsValid(cursor, out var decoded) && decoded == length;
        if (!isValid) throw JobRefusals.Of("after", "Send the `next` of the answer before.");

        Base64Url.DecodeFromChars(cursor, bytes);
        return bytes;
    }
}
