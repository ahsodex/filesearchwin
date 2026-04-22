using FileSearchWin.Models;
using FileSearchWin.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Text;

namespace FileSearchWin.Tests;

[TestClass]
public sealed class SearchServiceTests
{
    private readonly SearchService _searchService = new();

    [TestMethod]
    public async Task Name_search_finds_matching_file_names()
    {
        using var workspace = new TempSearchWorkspace();
        var filePath = workspace.WriteText("QuarterlyReport.txt", "no content match here");

        var results = await RunSearchAsync(new SearchOptions
        {
            RootPath = workspace.RootPath,
            Query = "Report",
            SearchNames = true,
            SearchContents = false,
        });

        Assert.IsTrue(results.Any(result => result.FilePath == filePath && result.Kind == MatchKind.Name));
    }

    [TestMethod]
    public async Task Content_search_returns_line_preview()
    {
        using var workspace = new TempSearchWorkspace();
        var filePath = workspace.WriteText("notes.txt", "first line\nneedle appears here\nthird line");

        var results = await RunSearchAsync(new SearchOptions
        {
            RootPath = workspace.RootPath,
            Query = "needle",
            SearchNames = false,
            SearchContents = true,
        });

        Assert.AreEqual(1, results.Count);
        var match = results[0];
        Assert.AreEqual(filePath, match.FilePath);
        Assert.AreEqual(MatchKind.Content, match.Kind);
        StringAssert.Contains(match.Preview, "Line 2");
        StringAssert.Contains(match.Preview, "needle appears here");
    }

    [TestMethod]
    public async Task Case_sensitive_search_respects_casing()
    {
        using var workspace = new TempSearchWorkspace();
        workspace.WriteText("Report.TXT", "content");

        var caseSensitiveResults = await RunSearchAsync(new SearchOptions
        {
            RootPath = workspace.RootPath,
            Query = "report",
            SearchNames = true,
            SearchContents = false,
            CaseSensitive = true,
        });

        var caseInsensitiveResults = await RunSearchAsync(new SearchOptions
        {
            RootPath = workspace.RootPath,
            Query = "report",
            SearchNames = true,
            SearchContents = false,
            CaseSensitive = false,
        });

        Assert.IsFalse(caseSensitiveResults.Any(result => result.Kind == MatchKind.Name));
        Assert.IsTrue(caseInsensitiveResults.Any(result => result.Kind == MatchKind.Name));
    }

    [TestMethod]
    public async Task Regex_content_search_matches_pattern()
    {
        using var workspace = new TempSearchWorkspace();
        workspace.WriteText("build.log", "prefix abc123xyz suffix");

        var results = await RunSearchAsync(new SearchOptions
        {
            RootPath = workspace.RootPath,
            Query = "abc\\d+xyz",
            SearchNames = false,
            SearchContents = true,
            UseRegex = true,
        });

        Assert.AreEqual(1, results.Count);
        var match = results[0];
        Assert.AreEqual(MatchKind.Content, match.Kind);
        StringAssert.Contains(match.Preview, "abc123xyz");
    }

    [TestMethod]
    public async Task Regex_content_search_supports_line_anchors()
    {
        using var workspace = new TempSearchWorkspace();
        workspace.WriteText("notes.txt", "first line\r\nSome More x text 123\r\nlast line");

        var results = await RunSearchAsync(new SearchOptions
        {
            RootPath = workspace.RootPath,
            Query = "^Some More \\w text.*$",
            SearchNames = false,
            SearchContents = true,
            UseRegex = true,
        });

        Assert.AreEqual(1, results.Count);
        Assert.AreEqual(MatchKind.Content, results[0].Kind);
        StringAssert.Contains(results[0].Preview, "Some More x text 123");
    }

    [TestMethod]
    public async Task Regex_content_search_reads_utf16_text()
    {
        using var workspace = new TempSearchWorkspace();
        workspace.WriteTextUtf16("utf16.txt", "start\r\nsome text\r\nend");

        var results = await RunSearchAsync(new SearchOptions
        {
            RootPath = workspace.RootPath,
            Query = "^some text$",
            SearchNames = false,
            SearchContents = true,
            UseRegex = true,
        });

        Assert.AreEqual(1, results.Count);
        Assert.AreEqual(MatchKind.Content, results[0].Kind);
        StringAssert.Contains(results[0].Preview, "some text");
    }

    [TestMethod]
    public async Task Binary_search_requires_binary_option()
    {
        using var workspace = new TempSearchWorkspace();
        var filePath = workspace.WriteBinary("sample.bin", [0x00, 0x01, (byte)'M', (byte)'A', (byte)'G', (byte)'I', (byte)'C', 0x02]);

        var skippedResults = await RunSearchAsync(new SearchOptions
        {
            RootPath = workspace.RootPath,
            Query = "MAGIC",
            SearchNames = false,
            SearchContents = true,
            SearchBinaryFiles = false,
        });

        var includedResults = await RunSearchAsync(new SearchOptions
        {
            RootPath = workspace.RootPath,
            Query = "MAGIC",
            SearchNames = false,
            SearchContents = true,
            SearchBinaryFiles = true,
        });

        Assert.AreEqual(0, skippedResults.Count);
        Assert.AreEqual(1, includedResults.Count);
        var match = includedResults[0];
        Assert.AreEqual(filePath, match.FilePath);
        Assert.AreEqual(MatchKind.Binary, match.Kind);
    }

    [TestMethod]
    public async Task Fuzzy_name_search_returns_scored_match()
    {
        using var workspace = new TempSearchWorkspace();
        var filePath = workspace.WriteText("project-report.txt", "content");

        var results = await RunSearchAsync(new SearchOptions
        {
            RootPath = workspace.RootPath,
            Query = "prjrep",
            SearchNames = true,
            SearchContents = false,
            FuzzyNameMatch = true,
        });

        Assert.IsTrue(results.Any(result => result.FilePath == filePath && result.Score is > 0));
    }

    private async Task<IReadOnlyList<SearchResult>> RunSearchAsync(SearchOptions options)
    {
        var results = new List<SearchResult>();
        await _searchService.SearchAsync(options, progress: null, new CollectingProgress<SearchResult>(results), CancellationToken.None);
        return results;
    }

    private sealed class CollectingProgress<T>(ICollection<T> items) : IProgress<T>
    {
        public void Report(T value)
        {
            items.Add(value);
        }
    }

    private sealed class TempSearchWorkspace : IDisposable
    {
        public TempSearchWorkspace()
        {
            RootPath = Path.Combine(Path.GetTempPath(), "FileSearchWin.Tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(RootPath);
        }

        public string RootPath { get; }

        public string WriteText(string relativePath, string content)
        {
            var filePath = Path.Combine(RootPath, relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
            File.WriteAllText(filePath, content);
            return filePath;
        }

        public string WriteTextUtf16(string relativePath, string content)
        {
            var filePath = Path.Combine(RootPath, relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
            File.WriteAllText(filePath, content, Encoding.Unicode);
            return filePath;
        }

        public string WriteBinary(string relativePath, byte[] content)
        {
            var filePath = Path.Combine(RootPath, relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
            File.WriteAllBytes(filePath, content);
            return filePath;
        }

        public void Dispose()
        {
            if (Directory.Exists(RootPath))
            {
                Directory.Delete(RootPath, recursive: true);
            }
        }
    }
}
