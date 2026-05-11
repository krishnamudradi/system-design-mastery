namespace SearchIndexer;

/// <summary>
/// TF-IDF scorer used by <see cref="InvertedIndex"/> for document ranking.
///
/// TF (Term Frequency):
///   How often does the term appear in this document?
///   Normalized by document length to avoid bias toward long documents.
///   tf(t, d) = count(t in d) / |d|
///
/// IDF (Inverse Document Frequency):
///   How rare is this term across the entire corpus?
///   Rare terms are more discriminating.
///   idf(t) = log((N + 1) / (df(t) + 1)) + 1   [smoothed variant]
///
/// TF-IDF = tf * idf
///
/// Production note: Elasticsearch uses BM25 which caps TF saturation:
///   BM25(t, d) = idf * (tf * (k1+1)) / (tf + k1*(1 - b + b*(|d|/avgDocLen)))
///   k1 ∈ [1.2, 2.0], b = 0.75
/// </summary>
public sealed class TfIdfScorer
{
    private readonly InvertedIndex _index;

    // Cache IDF values since corpus doesn't change between searches (in this demo)
    private readonly Dictionary<string, double> _idfCache = new(StringComparer.OrdinalIgnoreCase);

    public TfIdfScorer(InvertedIndex index)
    {
        _index = index;
    }

    /// <summary>
    /// Normalized term frequency: freq / docLength.
    /// Prevents longer documents from dominating.
    /// </summary>
    public double Tf(int termFrequency, int docLength)
    {
        if (docLength == 0) return 0;
        return (double)termFrequency / docLength;
    }

    /// <summary>
    /// Smoothed IDF using the formula: log((N + 1) / (df + 1)) + 1.
    /// The +1 smoothing prevents division by zero for new terms.
    /// Results are cached for the lifetime of this scorer instance.
    /// </summary>
    public double Idf(string term)
    {
        if (_idfCache.TryGetValue(term, out double cached))
            return cached;

        int n  = _index.TotalDocuments;
        int df = _index.DocumentFrequency(term);

        // Smoothed IDF (Lucene variant)
        double idf = Math.Log((n + 1.0) / (df + 1.0)) + 1.0;
        _idfCache[term] = idf;
        return idf;
    }

    /// <summary>
    /// Full TF-IDF score for a term in a document.
    /// </summary>
    public double Score(int termFrequency, int docLength, string term)
        => Tf(termFrequency, docLength) * Idf(term);
}
