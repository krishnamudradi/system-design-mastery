namespace UrlShortener;

/// <summary>
/// Encodes and decodes unsigned 64-bit integers to/from Base62.
/// Alphabet: 0-9, A-Z, a-z (in that order, 62 characters total).
///
/// Why Base62?  URL-safe without special chars (unlike Base64 which uses +, /, =).
/// 7 Base62 chars = 62^7 = ~3.52 trillion unique values — enough for any URL shortener.
/// </summary>
public static class Base62Encoder
{
    public const string Alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";
    private const int Base = 62;

    // Reverse lookup: char -> index in alphabet
    private static readonly Dictionary<char, int> _reverseMap = BuildReverseMap();

    private static Dictionary<char, int> BuildReverseMap()
    {
        var map = new Dictionary<char, int>(Base);
        for (int i = 0; i < Alphabet.Length; i++)
            map[Alphabet[i]] = i;
        return map;
    }

    /// <summary>
    /// Encode a non-negative integer to Base62 string.
    /// encode(0) => "0"
    /// encode(61) => "Z"  (last single-char value)
    /// encode(62) => "10"
    /// </summary>
    public static string Encode(ulong value)
    {
        if (value == 0) return Alphabet[0].ToString();

        Span<char> buffer = stackalloc char[13]; // max 13 chars for ulong.MaxValue in base62
        int pos = 13;

        while (value > 0)
        {
            buffer[--pos] = Alphabet[(int)(value % Base)];
            value /= Base;
        }

        return new string(buffer[pos..]);
    }

    /// <summary>
    /// Decode a Base62 string back to ulong.
    /// Throws ArgumentException on invalid characters.
    /// </summary>
    public static ulong Decode(string encoded)
    {
        ArgumentException.ThrowIfNullOrEmpty(encoded);

        ulong result = 0;
        foreach (char c in encoded)
        {
            if (!_reverseMap.TryGetValue(c, out int digit))
                throw new ArgumentException($"Invalid Base62 character: '{c}'", nameof(encoded));

            checked { result = result * Base + (ulong)digit; }
        }
        return result;
    }

    /// <summary>Maximum value encodable in <paramref name="length"/> Base62 characters.</summary>
    public static ulong MaxValueForLength(int length)
    {
        ulong result = 1;
        for (int i = 0; i < length; i++) result *= Base;
        return result - 1;
    }
}
