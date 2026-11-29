namespace PublicSafetyHub.Core.Helpers;

public static class TextHelper
{
    public static string TruncatePreservingSurrogatePairs(string text, int maxLength)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maxLength);

        if (text is null || text.Length <= maxLength)
        {
            return text;
        }

        var length = maxLength;

        if (length > 0 && char.IsHighSurrogate(text[length - 1]) && char.IsLowSurrogate(text[length]))
        {
            length--;
        }

        return text[..length];
    }
}
