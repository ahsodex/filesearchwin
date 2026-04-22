using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using FileSearchWin.Models;

namespace FileSearchWin.Services;

public sealed class SearchService
{
    public Task<SearchSummary> SearchAsync(
        SearchOptions options,
        IProgress<SearchProgressInfo>? progress,
        IProgress<SearchResult>? resultProgress,
        CancellationToken cancellationToken)
    {
        return Task.Run(() => SearchCore(options, progress, resultProgress, cancellationToken), cancellationToken);
    }

    private static SearchSummary SearchCore(
        SearchOptions options,
        IProgress<SearchProgressInfo>? progress,
        IProgress<SearchResult>? resultProgress,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        var comparison = options.CaseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        var queryBytes = Encoding.UTF8.GetBytes(options.Query);
        var regexOptions = RegexOptions.Compiled | RegexOptions.Multiline;
        if (!options.CaseSensitive)
        {
            regexOptions |= RegexOptions.IgnoreCase;
        }

        var regex = options.UseRegex
            ? new Regex(
                options.Query,
                regexOptions)
            : null;

        var scannedFiles = 0;
        var matchedResults = 0;

        foreach (var filePath in EnumerateFilesSafe(options.RootPath, cancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();
            scannedFiles++;

            if (options.SearchNames)
            {
                foreach (var result in MatchPath(filePath, options, regex, comparison))
                {
                    matchedResults++;
                    resultProgress?.Report(result);
                }
            }

            if (options.SearchContents)
            {
                var contentResult = MatchContents(filePath, options, regex, queryBytes, comparison);
                if (contentResult is not null)
                {
                    matchedResults++;
                    resultProgress?.Report(contentResult);
                }
            }

            if (scannedFiles == 1 || scannedFiles % 200 == 0)
            {
                progress?.Report(new SearchProgressInfo
                {
                    ScannedFiles = scannedFiles,
                    MatchedResults = matchedResults,
                    CurrentPath = filePath,
                });
            }
        }

        stopwatch.Stop();

        return new SearchSummary
        {
            ScannedFiles = scannedFiles,
            MatchedResults = matchedResults,
            ElapsedMilliseconds = stopwatch.ElapsedMilliseconds,
            Cancelled = cancellationToken.IsCancellationRequested,
        };
    }

    private static IEnumerable<string> EnumerateFilesSafe(string rootPath, CancellationToken cancellationToken)
    {
        var pendingDirectories = new Stack<string>();
        pendingDirectories.Push(rootPath);

        while (pendingDirectories.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var currentDirectory = pendingDirectories.Pop();

            IEnumerable<string> childDirectories;
            try
            {
                childDirectories = Directory.EnumerateDirectories(currentDirectory);
            }
            catch
            {
                continue;
            }

            foreach (var directory in childDirectories)
            {
                pendingDirectories.Push(directory);
            }

            IEnumerable<string> files;
            try
            {
                files = Directory.EnumerateFiles(currentDirectory);
            }
            catch
            {
                continue;
            }

            foreach (var file in files)
            {
                yield return file;
            }
        }
    }

    private static IEnumerable<SearchResult> MatchPath(
        string filePath,
        SearchOptions options,
        Regex? regex,
        StringComparison comparison)
    {
        var fileName = Path.GetFileName(filePath);

        if (options.FuzzyNameMatch && !options.UseRegex)
        {
            var nameScore = ComputeFuzzyScore(fileName, options.Query, options.CaseSensitive);
            var pathScore = ComputeFuzzyScore(filePath, options.Query, options.CaseSensitive);
            var bestScore = Math.Max(nameScore, pathScore);

            if (bestScore > 0)
            {
                yield return new SearchResult
                {
                    FilePath = filePath,
                    Kind = nameScore >= pathScore ? MatchKind.Name : MatchKind.Path,
                    Score = bestScore,
                    Preview = $"Fuzzy match score {bestScore}",
                };
            }

            yield break;
        }

        if (options.UseRegex && regex is not null)
        {
            if (regex.IsMatch(fileName))
            {
                yield return new SearchResult
                {
                    FilePath = filePath,
                    Kind = MatchKind.Name,
                    Preview = $"Name match: {fileName}",
                };
            }

            if (regex.IsMatch(filePath))
            {
                yield return new SearchResult
                {
                    FilePath = filePath,
                    Kind = MatchKind.Path,
                    Preview = $"Path match: {filePath}",
                };
            }

            yield break;
        }

        if (fileName.Contains(options.Query, comparison))
        {
            yield return new SearchResult
            {
                FilePath = filePath,
                Kind = MatchKind.Name,
                Preview = $"Name match: {fileName}",
            };
        }

        if (filePath.Contains(options.Query, comparison))
        {
            yield return new SearchResult
            {
                FilePath = filePath,
                Kind = MatchKind.Path,
                Preview = $"Path match: {filePath}",
            };
        }
    }

    private static SearchResult? MatchContents(
        string filePath,
        SearchOptions options,
        Regex? regex,
        byte[] queryBytes,
        StringComparison comparison)
    {
        byte[] bytes;
        try
        {
            bytes = File.ReadAllBytes(filePath);
        }
        catch
        {
            return null;
        }

        var isBinary = IsBinary(bytes);
        if (isBinary && !options.SearchBinaryFiles)
        {
            return null;
        }

        if (options.UseRegex && regex is not null)
        {
            if (isBinary)
            {
                var binaryText = Encoding.Latin1.GetString(bytes);
                var binaryMatch = regex.Match(binaryText);
                if (!binaryMatch.Success)
                {
                    return null;
                }

                return new SearchResult
                {
                    FilePath = filePath,
                    Kind = MatchKind.Binary,
                    Preview = $"Binary regex match at byte {binaryMatch.Index}..{binaryMatch.Index + binaryMatch.Length}",
                };
            }

            var text = DecodeText(bytes);
            var normalizedText = NormalizeLineEndings(text);
            var textMatch = regex.Match(normalizedText);
            if (!textMatch.Success)
            {
                return null;
            }

            return new SearchResult
            {
                FilePath = filePath,
                Kind = MatchKind.Content,
                Preview = BuildTextPreview(normalizedText, textMatch.Index, textMatch.Length),
            };
        }

        if (isBinary)
        {
            var offset = IndexOfBytes(bytes, queryBytes, options.CaseSensitive);
            return offset >= 0
                ? new SearchResult
                {
                    FilePath = filePath,
                    Kind = MatchKind.Binary,
                    Preview = $"Binary literal match at byte {offset}",
                }
                : null;
        }

        var content = DecodeText(bytes);
        var index = content.IndexOf(options.Query, comparison);
        if (index < 0)
        {
            return null;
        }

        return new SearchResult
        {
            FilePath = filePath,
            Kind = MatchKind.Content,
            Preview = BuildTextPreview(content, index, options.Query.Length),
        };
    }

    private static string DecodeText(byte[] bytes)
    {
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
        {
            return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        }

        if (bytes.Length >= 2)
        {
            if (bytes[0] == 0xFF && bytes[1] == 0xFE)
            {
                return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
            }

            if (bytes[0] == 0xFE && bytes[1] == 0xFF)
            {
                return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);
            }
        }

        try
        {
            return new UTF8Encoding(false, true).GetString(bytes);
        }
        catch
        {
            // Many Windows text files are UTF-16 without a BOM.
            if (LooksLikeUtf16Le(bytes))
            {
                return Encoding.Unicode.GetString(bytes);
            }

            return Encoding.Latin1.GetString(bytes);
        }
    }

    private static bool LooksLikeUtf16Le(byte[] bytes)
    {
        if (bytes.Length < 4)
        {
            return false;
        }

        var sampleLength = Math.Min(2048, bytes.Length);
        var asciiPairCount = 0;
        var zeroHighByteCount = 0;

        for (var i = 0; i + 1 < sampleLength; i += 2)
        {
            var low = bytes[i];
            var high = bytes[i + 1];
            if (high == 0)
            {
                zeroHighByteCount++;
                if (low is >= 0x20 and <= 0x7E || low is 0x0A or 0x0D or 0x09)
                {
                    asciiPairCount++;
                }
            }
        }

        if (zeroHighByteCount == 0)
        {
            return false;
        }

        var zeroRatio = zeroHighByteCount / (double)(sampleLength / 2);
        var asciiRatio = asciiPairCount / (double)zeroHighByteCount;
        return zeroRatio >= 0.6 && asciiRatio >= 0.6;
    }

    private static bool LooksLikeUtf16Be(byte[] bytes)
    {
        if (bytes.Length < 4)
        {
            return false;
        }

        var sampleLength = Math.Min(2048, bytes.Length);
        var asciiPairCount = 0;
        var zeroLowByteCount = 0;

        for (var i = 0; i + 1 < sampleLength; i += 2)
        {
            var high = bytes[i];
            var low = bytes[i + 1];
            if (high == 0)
            {
                zeroLowByteCount++;
                if (low is >= 0x20 and <= 0x7E || low is 0x0A or 0x0D or 0x09)
                {
                    asciiPairCount++;
                }
            }
        }

        if (zeroLowByteCount == 0)
        {
            return false;
        }

        var zeroRatio = zeroLowByteCount / (double)(sampleLength / 2);
        var asciiRatio = asciiPairCount / (double)zeroLowByteCount;
        return zeroRatio >= 0.6 && asciiRatio >= 0.6;
    }

    private static bool IsBinary(byte[] bytes)
    {
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
        {
            return false;
        }

        if (bytes.Length >= 2)
        {
            if ((bytes[0] == 0xFF && bytes[1] == 0xFE) || (bytes[0] == 0xFE && bytes[1] == 0xFF))
            {
                return false;
            }
        }

        if (LooksLikeUtf16Le(bytes) || LooksLikeUtf16Be(bytes))
        {
            return false;
        }

        var sampleLength = Math.Min(1024, bytes.Length);
        for (var i = 0; i < sampleLength; i++)
        {
            if (bytes[i] == 0)
            {
                return true;
            }
        }

        return false;
    }

    private static int IndexOfBytes(byte[] haystack, byte[] needle, bool caseSensitive)
    {
        if (needle.Length == 0 || haystack.Length < needle.Length)
        {
            return -1;
        }

        for (var index = 0; index <= haystack.Length - needle.Length; index++)
        {
            var matched = true;
            for (var offset = 0; offset < needle.Length; offset++)
            {
                var left = haystack[index + offset];
                var right = needle[offset];
                if (!caseSensitive)
                {
                    left = ToAsciiLower(left);
                    right = ToAsciiLower(right);
                }

                if (left != right)
                {
                    matched = false;
                    break;
                }
            }

            if (matched)
            {
                return index;
            }
        }

        return -1;
    }

    private static byte ToAsciiLower(byte value)
    {
        return value is >= 65 and <= 90 ? (byte)(value + 32) : value;
    }

    private static string NormalizeLineEndings(string text)
    {
        return text.Replace("\r\n", "\n").Replace('\r', '\n');
    }

    private static string BuildTextPreview(string text, int matchIndex, int matchLength)
    {
        var safeIndex = Math.Clamp(matchIndex, 0, text.Length);
        var endIndex = Math.Clamp(matchIndex + matchLength, 0, text.Length);
        var lineStart = text.LastIndexOf('\n', Math.Max(0, safeIndex - 1));
        lineStart = lineStart < 0 ? 0 : lineStart + 1;
        var lineEnd = text.IndexOf('\n', endIndex);
        lineEnd = lineEnd < 0 ? text.Length : lineEnd;

        var lineText = text[lineStart..lineEnd].Trim().Replace('\t', ' ');
        if (lineText.Length > 220)
        {
            lineText = lineText[..220] + "…";
        }

        var lineNumber = 1;
        for (var i = 0; i < safeIndex; i++)
        {
            if (text[i] == '\n')
            {
                lineNumber++;
            }
        }

        return string.IsNullOrWhiteSpace(lineText)
            ? $"Line {lineNumber}"
            : $"Line {lineNumber}: {lineText}";
    }

    private static int ComputeFuzzyScore(string candidate, string query, bool caseSensitive)
    {
        if (string.IsNullOrWhiteSpace(candidate) || string.IsNullOrWhiteSpace(query))
        {
            return 0;
        }

        var source = caseSensitive ? candidate : candidate.ToLowerInvariant();
        var pattern = caseSensitive ? query : query.ToLowerInvariant();

        var score = 0;
        var lastMatch = -1;

        foreach (var ch in pattern)
        {
            var nextIndex = source.IndexOf(ch, lastMatch + 1);
            if (nextIndex < 0)
            {
                return 0;
            }

            score += 10;
            if (nextIndex == lastMatch + 1)
            {
                score += 5;
            }
            if (nextIndex == 0 || source[nextIndex - 1] is '\\' or '/' or '_' or '-' or ' ' or '.')
            {
                score += 8;
            }

            lastMatch = nextIndex;
        }

        if (source.Contains(pattern, StringComparison.Ordinal))
        {
            score += 25;
        }

        return score;
    }
}
