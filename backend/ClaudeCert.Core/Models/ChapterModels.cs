namespace ClaudeCert.Core.Models;

public sealed record ExamTrap(
    string Scenario,
    string RightAnswer,
    string Trap
);

public sealed record ChapterMetadata(
    int Number,
    string FolderName,
    string Title,
    string SpanishTitle,
    int DomainNumber,
    string DomainName,
    int DomainWeightPercent,
    IReadOnlyList<string> ExamSkills,
    string Summary,
    IReadOnlyList<string> KeyTakeaways,
    IReadOnlyList<ExamTrap> ExamTraps,
    string DefaultPrompt,
    bool SupportsStreaming = false,
    IReadOnlyDictionary<string, string>? SuggestedOptions = null
);

public sealed record ChapterRunRequest(
    string? Prompt = null,
    bool DryRun = false,
    IReadOnlyDictionary<string, string>? Options = null
);

public sealed record ExecutionStep(
    string Name,
    string Status,
    string Detail
);

public sealed record UsageMetrics(
    string Model,
    long InputTokens,
    long OutputTokens,
    long CacheCreationInputTokens,
    long CacheReadInputTokens,
    string StopReason,
    string? RequestId,
    long LatencyMs,
    decimal EstimatedCostUsd
);

public sealed record ChapterRunResponse(
    int ChapterNumber,
    string Title,
    bool ExecutedLive,
    string Output,
    IReadOnlyList<ExecutionStep> Steps,
    UsageMetrics? Metrics = null,
    object? Data = null,
    IReadOnlyList<string>? Warnings = null
);

public sealed record StreamChunkEvent(
    string EventType,
    string? TextDelta = null,
    string? StopReason = null,
    UsageMetrics? Metrics = null,
    string? Detail = null
);

public sealed record ChapterFileInfo(
    string FileName,
    string Language,
    string Content
);

public sealed record ChapterDetailResponse(
    ChapterMetadata Metadata,
    IReadOnlyList<ChapterFileInfo> Files
);

public sealed record DomainSummary(
    int DomainNumber,
    string DomainName,
    int WeightPercent,
    IReadOnlyList<int> Chapters
);
