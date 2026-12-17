using ClaudeCert.Core.Abstractions;
using ClaudeCert.Core.Models;
using Microsoft.Extensions.DependencyInjection;

namespace ClaudeCert.Chapters;

public static class ChapterRegistrationExtensions
{
    public static IServiceCollection AddAllChapters(this IServiceCollection services)
    {
        services.AddSingleton<IChapterExample, Chapter01.Chapter01Example>();
        services.AddSingleton<IChapterExample, Chapter02.Chapter02Example>();
        services.AddSingleton<IChapterExample, Chapter03.Chapter03Example>();
        services.AddSingleton<IChapterExample, Chapter04.Chapter04Example>();
        services.AddSingleton<IChapterExample, Chapter05.Chapter05Example>();
        services.AddSingleton<IChapterExample, Chapter06.Chapter06Example>();
        services.AddSingleton<IChapterExample, Chapter07.Chapter07Example>();
        services.AddSingleton<IChapterExample, Chapter08.Chapter08Example>();
        services.AddSingleton<IChapterExample, Chapter09.Chapter09Example>();
        services.AddSingleton<IChapterExample, Chapter10.Chapter10Example>();
        services.AddSingleton<IChapterExample, Chapter11.Chapter11Example>();
        services.AddSingleton<IChapterExample, Chapter12.Chapter12Example>();
        services.AddSingleton<IChapterExample, Chapter13.Chapter13Example>();
        services.AddSingleton<IChapterExample, Chapter14.Chapter14Example>();
        services.AddSingleton<IChapterExample, Chapter15.Chapter15Example>();
        services.AddSingleton<IChapterExample, Chapter16.Chapter16Example>();
        services.AddSingleton<IChapterExample, Chapter17.Chapter17Example>();
        services.AddSingleton<IChapterExample, Chapter18.Chapter18Example>();
        services.AddSingleton<IChapterExample, Chapter19.Chapter19Example>();
        services.AddSingleton<IChapterExample, Chapter20.Chapter20Example>();
        services.AddSingleton<IChapterExample, Chapter21.Chapter21Example>();
        services.AddSingleton<IChapterExample, Chapter22.Chapter22Example>();
        services.AddSingleton<IChapterExample, Chapter23.Chapter23Example>();
        services.AddSingleton<IChapterExample, Chapter24.Chapter24Example>();
        services.AddSingleton<IChapterExample, Chapter25.Chapter25Example>();
        services.AddSingleton<ChapterRegistry>();
        return services;
    }
}

public sealed class ChapterRegistry
{
    private readonly IReadOnlyDictionary<int, IChapterExample> _chaptersByNumber;
    private readonly IReadOnlyList<IChapterExample> _orderedChapters;
    private readonly string? _chaptersRootPath;

    public ChapterRegistry(IEnumerable<IChapterExample> chapters)
    {
        _orderedChapters = chapters.OrderBy(c => c.Metadata.Number).ToList();
        _chaptersByNumber = _orderedChapters.ToDictionary(c => c.Metadata.Number);
        _chaptersRootPath = LocateChaptersRoot();
    }

    public IReadOnlyList<ChapterMetadata> GetAllMetadata()
        => _orderedChapters.Select(c => c.Metadata).ToList();

    public IChapterExample? GetChapter(int number)
        => _chaptersByNumber.GetValueOrDefault(number);

    public IReadOnlyList<DomainSummary> GetDomainSummaries()
        => _orderedChapters
            .GroupBy(c => new { c.Metadata.DomainNumber, c.Metadata.DomainName, c.Metadata.DomainWeightPercent })
            .OrderBy(g => g.Key.DomainNumber)
            .Select(g => new DomainSummary(
                DomainNumber: g.Key.DomainNumber,
                DomainName: g.Key.DomainName,
                WeightPercent: g.Key.DomainWeightPercent,
                Chapters: g.Select(c => c.Metadata.Number).OrderBy(n => n).ToList()
            ))
            .ToList();

    public IReadOnlyList<ChapterFileInfo> GetChapterFiles(int number)
    {
        if (_chaptersRootPath is null || !_chaptersByNumber.TryGetValue(number, out var chapter))
        {
            return [];
        }

        var chapterDir = Path.Combine(_chaptersRootPath, chapter.Metadata.FolderName);
        if (!Directory.Exists(chapterDir))
        {
            return [];
        }

        var allowedExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".cs", ".md", ".json" };
        var files = Directory
            .EnumerateFiles(chapterDir, "*.*", SearchOption.AllDirectories)
            .Where(f => allowedExtensions.Contains(Path.GetExtension(f)))
            .Select(fullPath =>
            {
                var relPath = Path.GetRelativePath(chapterDir, fullPath).Replace('\\', '/');
                var lang = Path.GetExtension(fullPath).ToLowerInvariant() switch
                {
                    ".cs" => "csharp",
                    ".json" => "json",
                    _ => "markdown"
                };
                return new ChapterFileInfo(relPath, lang, File.ReadAllText(fullPath));
            })
            .OrderBy(f => f.FileName.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) ? 0
                        : f.FileName.Equals("README.md", StringComparison.OrdinalIgnoreCase) ? 1 : 2)
            .ThenBy(f => f.FileName, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return files;
    }

    public static string? LocateChaptersRoot()
    {
        string[] seeds = [Directory.GetCurrentDirectory(), AppContext.BaseDirectory];
        foreach (var seed in seeds)
        {
            var dir = new DirectoryInfo(seed);
            while (dir is not null)
            {
                var candidate = Path.Combine(dir.FullName, "chapters");
                if (Directory.Exists(candidate) &&
                    Directory.EnumerateDirectories(candidate, "Chapter*").Any())
                {
                    return candidate;
                }
                dir = dir.Parent;
            }
        }
        return null;
    }
}
