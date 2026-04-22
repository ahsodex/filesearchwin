namespace FileSearchWin.Models;

public sealed class SearchOptions
{
    public required string RootPath { get; init; }
    public required string Query { get; init; }
    public bool SearchNames { get; init; }
    public bool SearchContents { get; init; }
    public bool CaseSensitive { get; init; }
    public bool UseRegex { get; init; }
    public bool SearchBinaryFiles { get; init; }
    public bool FuzzyNameMatch { get; init; }
}

public enum MatchKind
{
    Name,
    Path,
    Content,
    Binary,
}

public sealed class SearchResult
{
    public required string FilePath { get; init; }
    public required MatchKind Kind { get; init; }
    public required string Preview { get; init; }
    public int? Score { get; init; }
}

public sealed class SearchProgressInfo
{
    public required int ScannedFiles { get; init; }
    public required int MatchedResults { get; init; }
    public required string CurrentPath { get; init; }
}

public sealed class SearchSummary
{
    public required int ScannedFiles { get; init; }
    public required int MatchedResults { get; init; }
    public required long ElapsedMilliseconds { get; init; }
    public required bool Cancelled { get; init; }
}
