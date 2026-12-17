using ClaudeCert.Core.Models;

namespace ClaudeCert.Core.Abstractions;

public interface IChapterExample
{
    ChapterMetadata Metadata { get; }

    Task<ChapterRunResponse> RunAsync(ChapterRunRequest request, CancellationToken ct = default);
}

public interface IStreamingChapterExample : IChapterExample
{
    IAsyncEnumerable<StreamChunkEvent> RunStreamingAsync(ChapterRunRequest request, CancellationToken ct = default);
}
