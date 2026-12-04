using System.Text.RegularExpressions;
using HireFlow.Api.Dtos;

namespace HireFlow.Api.Services;

public static partial class CvKeywordAnalyzer
{
    private static readonly HashSet<string> StopWords =
    [
        "the", "and", "for", "with", "you", "are", "our", "will", "have", "has", "that", "this", "from", "your",
        "who", "can", "all", "not", "but", "any", "their", "they", "them", "its", "such", "per", "etc", "able",
        "work", "working", "team", "experience", "years", "year", "role", "job", "must", "should", "strong",
        "good", "skills", "ability", "including", "using", "use", "new", "also", "more", "other", "into", "about",
    ];

    public static CvCheckResult Analyze(string cvText, string jobDescription)
    {
        var cvWords = Tokenize(cvText).ToHashSet();
        var jobKeywords = Tokenize(jobDescription)
            .GroupBy(w => w)
            .OrderByDescending(g => g.Count())
            .ThenBy(g => g.Key)
            .Select(g => g.Key)
            .Take(40)
            .ToList();

        var matched = jobKeywords.Where(cvWords.Contains).ToList();
        var missing = jobKeywords.Where(w => !cvWords.Contains(w)).ToList();
        var percent = jobKeywords.Count == 0 ? 0 : (int)Math.Round(100.0 * matched.Count / jobKeywords.Count);

        return new CvCheckResult(
            percent, matched, missing,
            "Keyword overlap only. This is guidance, not a prediction of how any employer's ATS will rank your CV.");
    }

    private static IEnumerable<string> Tokenize(string text) =>
        WordPattern().Matches(text.ToLowerInvariant())
            .Select(m => m.Value)
            .Where(w => w.Length > 2 && !StopWords.Contains(w));

    [GeneratedRegex(@"[a-z0-9#+.]+")]
    private static partial Regex WordPattern();
}
