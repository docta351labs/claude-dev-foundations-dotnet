export interface ApiKeyStatus {
  isConfigured: boolean;
  source: string;
  redactedHint?: string | null;
  defaultModel: string;
  fastModel: string;
  fallbackModel: string;
  maxRetries: number;
}

export interface HealthResponse {
  status: string;
  chaptersLoaded: number;
  apiKey: ApiKeyStatus;
}

export interface ExamTrap {
  scenario: string;
  rightAnswer: string;
  trap: string;
}

export interface ChapterMetadata {
  number: number;
  folderName: string;
  title: string;
  spanishTitle: string;
  domainNumber: number;
  domainName: string;
  domainWeightPercent: number;
  examSkills: string[];
  summary: string;
  keyTakeaways: string[];
  examTraps: ExamTrap[];
  defaultPrompt: string;
  supportsStreaming: boolean;
  suggestedOptions?: Record<string, string> | null;
}

export interface DomainSummary {
  domainNumber: number;
  domainName: string;
  weightPercent: number;
  chapters: number[];
}

export interface ChaptersListResponse {
  domains: DomainSummary[];
  chapters: ChapterMetadata[];
}

export interface ChapterFileInfo {
  fileName: string;
  language: string;
  content: string;
}

export interface ChapterDetailResponse {
  metadata: ChapterMetadata;
  files: ChapterFileInfo[];
}

export interface ExecutionStep {
  name: string;
  status: string;
  detail: string;
}

export interface UsageMetrics {
  model: string;
  inputTokens: number;
  outputTokens: number;
  cacheCreationInputTokens: number;
  cacheReadInputTokens: number;
  stopReason: string;
  requestId?: string | null;
  latencyMs: number;
  estimatedCostUsd: number;
}

export interface ChapterRunResponse {
  chapterNumber: number;
  title: string;
  executedLive: boolean;
  output: string;
  steps: ExecutionStep[];
  metrics?: UsageMetrics | null;
  data?: unknown;
  warnings?: string[] | null;
}

export interface StreamChunkEvent {
  eventType: string;
  textDelta?: string | null;
  stopReason?: string | null;
  metrics?: UsageMetrics | null;
  detail?: string | null;
}

export async function fetchHealth(): Promise<HealthResponse> {
  const res = await fetch("/api/health");
  if (!res.ok) throw new Error(`Error /api/health (${res.status})`);
  return res.json();
}

export async function fetchChapters(): Promise<ChaptersListResponse> {
  const res = await fetch("/api/chapters");
  if (!res.ok) throw new Error(`Error /api/chapters (${res.status})`);
  return res.json();
}

export async function fetchChapterDetail(chapterNumber: number): Promise<ChapterDetailResponse> {
  const res = await fetch(`/api/chapters/${chapterNumber}`);
  if (!res.ok) throw new Error(`Error cargando capítulo ${chapterNumber} (${res.status})`);
  return res.json();
}

export async function runChapter(
  chapterNumber: number,
  prompt: string,
  dryRun: boolean,
  options: Record<string, string>
): Promise<ChapterRunResponse> {
  const res = await fetch(`/api/chapters/${chapterNumber}/run`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ prompt, dryRun, options })
  });
  const body = await res.json();
  if (!res.ok) {
    throw new Error(body?.error || `HTTP ${res.status}`);
  }
  return body;
}

export async function streamChapter3(
  prompt: string,
  dryRun: boolean,
  options: Record<string, string>,
  onEvent: (ev: StreamChunkEvent) => void
): Promise<void> {
  const res = await fetch("/api/chapters/3/stream", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ prompt, dryRun, options })
  });

  if (!res.ok || !res.body) {
    throw new Error(`Error SSE (${res.status})`);
  }

  const reader = res.body.getReader();
  const decoder = new TextDecoder();
  let buffer = "";

  while (true) {
    const { done, value } = await reader.read();
    if (done) break;
    buffer += decoder.decode(value, { stream: true });

    const parts = buffer.split("\n\n");
    buffer = parts.pop() ?? "";

    for (const part of parts) {
      const line = part.trim();
      if (!line.startsWith("data:")) continue;
      const jsonStr = line.slice(5).trim();
      if (!jsonStr) continue;
      onEvent(JSON.parse(jsonStr) as StreamChunkEvent);
    }
  }
}
