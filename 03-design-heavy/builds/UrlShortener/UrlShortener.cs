namespace UrlShortener;

/// <summary>
/// URL Shortener using Base62 encoding of a monotonically increasing ID.
/// Thread-safe for single-process demos; production would use distributed ID generation (Snowflake).
/// </summary>
public sealed class UrlShortenerService
{
    private readonly Dictionary<string, string> _codeToUrl = new();
    private readonly Dictionary<string, string> _urlToCode = new();
    private ulong _nextId = 1;
    private readonly int _codeLength;
    private readonly object _lock = new();

    public UrlShortenerService(int codeLength = 7)
    {
        if (codeLength < 1 || codeLength > 12)
            throw new ArgumentOutOfRangeException(nameof(codeLength), "Code length must be between 1 and 12.");
        _codeLength = codeLength;
    }

    /// <summary>
    /// Shorten a URL. Returns existing code if URL was already shortened.
    /// </summary>
    public string Shorten(string url)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(url);

        lock (_lock)
        {
            // Idempotent: same URL returns same code
            if (_urlToCode.TryGetValue(url, out string? existing))
                return existing;

            ulong id = _nextId++;
            string code = PadCode(Base62Encoder.Encode(id));

            _codeToUrl[code] = url;
            _urlToCode[url] = code;
            return code;
        }
    }

    /// <summary>
    /// Resolve a short code back to the original URL. Returns null if not found.
    /// </summary>
    public string? Resolve(string code)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        lock (_lock)
        {
            return _codeToUrl.TryGetValue(code, out string? url) ? url : null;
        }
    }

    /// <summary>Total number of shortened URLs stored.</summary>
    public int Count { get { lock (_lock) { return _codeToUrl.Count; } } }

    /// <summary>
    /// Left-pad encoded string with the Base62 '0' character to fixed length.
    /// In practice, codes grow naturally; padding is cosmetic for fixed-length appearance.
    /// </summary>
    private string PadCode(string encoded)
    {
        return encoded.Length >= _codeLength
            ? encoded[^_codeLength..] // take last N chars for shorter IDs
            : encoded.PadLeft(_codeLength, Base62Encoder.Alphabet[0]);
    }
}
