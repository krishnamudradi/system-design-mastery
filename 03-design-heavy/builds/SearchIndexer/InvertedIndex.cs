namespace SearchIndexer;

/// <summary>
/// Inverted index mapping terms to (docId, frequency) pairs with TF-IDF ranking.
///
/// Inverted index structure:
///   "hashing" -> [(1, 3), (6, 1), (13, 2)]   // term appears in doc 1 (3x), doc 6 (1x), doc 13 (2x)
///
/// Search pipeline:
///   1. Tokenize + normalize query
///   2. Look up each term in the index
///   3. Score each candidate document using TF-IDF
///   4. Return top-K by score
/// </summary>
public sealed class InvertedIndex
{
    // term -> { docId -> frequency }
    private readonly Dictionary<string, Dictionary<int, int>> _index = new(StringComparer.OrdinalIgnoreCase);

    // docId -> total term count (for TF normalization)
    private readonly Dictionary<int, int> _docLengths = new();

    private readonly TfIdfScorer _scorer;

    public int VocabularySize => _index.Count;
    public int DocumentCount => _docLengths.Count;

    public InvertedIndex()
    {
        _scorer = new TfIdfScorer(this);
    }

    /// <summary>Index a document. Re-indexing the same docId replaces the previous entry.</summary>
    public void Index(int docId, string text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);

        // Remove previous entries for this docId
        if (_docLengths.ContainsKey(docId))
        {
            foreach (var postings in _index.Values)
                postings.Remove(docId);
        }

        var terms = Tokenize(text);
        _docLengths[docId] = terms.Count;

        foreach (var term in terms)
        {
            if (!_index.TryGetValue(term, out var postings))
            {
                postings = new Dictionary<int, int>();
                _index[term] = postings;
            }
            postings[docId] = postings.GetValueOrDefault(docId, 0) + 1;
        }
    }

    /// <summary>
    /// Search for documents matching the query. Returns (docId, score) pairs sorted by score descending.
    /// Multi-term queries use union scoring (OR semantics with TF-IDF accumulation).
    /// </summary>
    public IEnumerable<(int DocId, double Score)> Search(string query, int topK = 10)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query);

        var queryTerms = Tokenize(query).Distinct().ToList();
        if (queryTerms.Count == 0) yield break;

        // Accumulate scores per document
        var scores = new Dictionary<int, double>();
        foreach (var term in queryTerms)
        {
            if (!_index.TryGetValue(term, out var postings)) continue;

            double idf = _scorer.Idf(term);
            foreach (var (docId, freq) in postings)
            {
                double tf  = _scorer.Tf(freq, _docLengths[docId]);
                double contribution = tf * idf;
                scores[docId] = scores.GetValueOrDefault(docId, 0.0) + contribution;
            }
        }

        foreach (var (docId, score) in scores.OrderByDescending(kv => kv.Value).Take(topK))
            yield return (docId, score);
    }

    /// <summary>Number of documents containing <paramref name="term"/>.</summary>
    internal int DocumentFrequency(string term) =>
        _index.TryGetValue(term, out var p) ? p.Count : 0;

    internal int TotalDocuments => _docLengths.Count;

    /// <summary>
    /// Tokenize: lowercase, split on non-word characters, remove stopwords, apply basic stemming.
    /// </summary>
    private static List<string> Tokenize(string text)
    {
        var stopwords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "a", "an", "the", "and", "or", "but", "is", "are", "was", "were",
            "in", "on", "at", "to", "for", "of", "with", "by", "as", "it",
            "its", "be", "been", "being", "have", "has", "had", "do", "does",
            "can", "use", "used", "uses", "using", "not", "no", "from", "that",
        };

        return text
            .ToLowerInvariant()
            .Split([' ', '\t', '\n', '\r', '.', ',', ':', ';', '!', '?', '(', ')', '-', '_', '/'],
                   StringSplitOptions.RemoveEmptyEntries)
            .Where(t => t.Length >= 3 && !stopwords.Contains(t))
            .ToList();
    }
}
