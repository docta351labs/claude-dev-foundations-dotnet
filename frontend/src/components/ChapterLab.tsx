import { useEffect, useMemo, useState } from "react";
import {
  type ApiKeyStatus,
  type ChapterDetailResponse,
  type ChapterFileInfo,
  type ChapterRunResponse,
  type StreamChunkEvent,
  runChapter,
  streamChapter3
} from "../api/client";
import { CHAPTERS_EN } from "../i18n/chaptersEn";
import { CHAPTER_SUBTITLES } from "../i18n/chapterSubtitles";
import type { Language } from "../i18n/types";
import { DOMAIN_NAMES_BY_LANG, UI_TEXT } from "../i18n/ui";
import { ApiKeyBanner } from "./ApiKeyBanner";
import { MarkdownPreview } from "./MarkdownPreview";

interface Props {
  lang: Language;
  detail: ChapterDetailResponse | null;
  loading: boolean;
  completed: number[];
  onCompletedChange: (chapterNumber: number, done: boolean) => void;
  apiKeyStatus: ApiKeyStatus | null;
}

function isEnglishReadme(fileName: string): boolean {
  return fileName.toLowerCase() === "readme.en.md" || fileName.toLowerCase().endsWith("/readme.en.md");
}

function isSpanishReadme(fileName: string): boolean {
  return fileName.toLowerCase() === "readme.md" || fileName.toLowerCase().endsWith("/readme.md");
}

function getTabKey(fileName: string): string {
  return isSpanishReadme(fileName) || isEnglishReadme(fileName) ? "__readme__" : fileName;
}

function orderAndFilterFiles(files: ChapterFileInfo[], lang: Language): ChapterFileInfo[] {
  const filtered = files.filter((f) =>
    lang === "en" ? !isSpanishReadme(f.fileName) : !isEnglishReadme(f.fileName)
  );
  return [...filtered].sort((a, b) => {
    const rank = (name: string) =>
      name.toLowerCase().endsWith(".cs") ? 0 : getTabKey(name) === "__readme__" ? 1 : 2;
    const ra = rank(a.fileName);
    const rb = rank(b.fileName);
    if (ra !== rb) return ra - rb;
    return a.fileName.localeCompare(b.fileName);
  });
}

export function ChapterLab({ lang, detail, loading, completed, onCompletedChange, apiKeyStatus }: Props) {
  const apiKeyConfigured = Boolean(apiKeyStatus?.isConfigured);
  const [selectedTabKey, setSelectedTabKey] = useState<string>("");
  const [selectedMdTabKey, setSelectedMdTabKey] = useState<string>("__readme__");
  const [prompt, setPrompt] = useState("");
  const [options, setOptions] = useState<Record<string, string>>({});
  const [dryRun, setDryRun] = useState(true);
  const [running, setRunning] = useState(false);
  const [runError, setRunError] = useState<string | null>(null);
  const [runResult, setRunResult] = useState<ChapterRunResponse | null>(null);
  const [streamText, setStreamText] = useState("");
  const [streamEvents, setStreamEvents] = useState<StreamChunkEvent[]>([]);

  const ui = UI_TEXT[lang].chapterLab;

  const visibleFiles = useMemo(() => (detail ? orderAndFilterFiles(detail.files, lang) : []), [detail, lang]);

  const markdownFiles = useMemo(() => {
    const mds = visibleFiles.filter(
      (f) => f.language === "markdown" || f.fileName.toLowerCase().endsWith(".md")
    );
    return [...mds].sort((a, b) => {
      const ra = getTabKey(a.fileName) === "__readme__" ? 0 : 1;
      const rb = getTabKey(b.fileName) === "__readme__" ? 0 : 1;
      if (ra !== rb) return ra - rb;
      return a.fileName.localeCompare(b.fileName);
    });
  }, [visibleFiles]);

  // Reset form/output only when switching chapter (detail.metadata.number) or apiKeyConfigured changes
  const chapterNumber = detail?.metadata.number;
  useEffect(() => {
    if (!detail) return;
    const initialFiles = orderAndFilterFiles(detail.files, lang);
    setSelectedTabKey(initialFiles[0] ? getTabKey(initialFiles[0].fileName) : "");
    setSelectedMdTabKey("__readme__");
    const enDefault = CHAPTERS_EN[detail.metadata.number]?.defaultPrompt ?? detail.metadata.defaultPrompt;
    setPrompt(lang === "en" ? enDefault : detail.metadata.defaultPrompt);
    setOptions({ ...(detail.metadata.suggestedOptions ?? {}) });
    setDryRun(!apiKeyConfigured);
    setRunError(null);
    setRunResult(null);
    setStreamText("");
    setStreamEvents([]);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [chapterNumber, apiKeyConfigured]);

  // If the user switches language and hasn't edited the prompt away from the default, update the prompt language smoothly
  useEffect(() => {
    if (!detail) return;
    const esDefault = detail.metadata.defaultPrompt;
    const enDefault = CHAPTERS_EN[detail.metadata.number]?.defaultPrompt ?? esDefault;
    setPrompt((curr) => {
      if (!curr || curr === esDefault || curr === enDefault) {
        return lang === "en" ? enDefault : esDefault;
      }
      return curr;
    });
  }, [lang, detail]);

  if (loading || !detail) {
    return <p>{ui.loading}</p>;
  }

  const { metadata } = detail;
  const enData = CHAPTERS_EN[metadata.number];

  const primaryTitle = lang === "en" ? metadata.title : metadata.spanishTitle;
  const subtitle = CHAPTER_SUBTITLES[metadata.number]?.[lang];
  const localizedSummary = lang === "en" && enData ? enData.summary : metadata.summary;
  const localizedTakeaways = lang === "en" && enData ? enData.keyTakeaways : metadata.keyTakeaways;
  const localizedTraps = lang === "en" && enData ? enData.examTraps : metadata.examTraps;
  const localizedDomainName = DOMAIN_NAMES_BY_LANG[lang][metadata.domainNumber] ?? metadata.domainName;

  const isCompleted = completed.includes(metadata.number);

  const activeFile = visibleFiles.find((f) => getTabKey(f.fileName) === selectedTabKey) ?? visibleFiles[0];

  const activeMdFile =
    markdownFiles.find((f) => getTabKey(f.fileName) === selectedMdTabKey) ?? markdownFiles[0];

  const handleRun = async () => {
    setRunning(true);
    setRunError(null);
    setRunResult(null);
    setStreamText("");
    setStreamEvents([]);
    try {
      const res = await runChapter(metadata.number, prompt, dryRun, options);
      setRunResult(res);
    } catch (err) {
      setRunError(err instanceof Error ? err.message : String(err));
    } finally {
      setRunning(false);
    }
  };

  const handleStream = async () => {
    setRunning(true);
    setRunError(null);
    setRunResult(null);
    setStreamText("");
    setStreamEvents([]);
    try {
      await streamChapter3(prompt, dryRun, options, (ev) => {
        setStreamEvents((prev) => [...prev, ev]);
        if (ev.textDelta) {
          setStreamText((prev) => prev + ev.textDelta);
        }
        if (ev.eventType === "error" && ev.detail) {
          setRunError(ev.detail);
        }
      });
    } catch (err) {
      setRunError(err instanceof Error ? err.message : String(err));
    } finally {
      setRunning(false);
    }
  };

  return (
    <div>
      <header>
        <div className="chapter-header">
          <span
            className={`bubble ${isCompleted ? "filled" : ""}`}
            role="img"
            aria-label={ui.chapterBadge(metadata.number)}
          >
            {metadata.number}
          </span>
          <div className="chapter-heading">
            <h2>{primaryTitle}</h2>
            {subtitle && <p className="secondary-title">{subtitle}</p>}
          </div>
          <label className="complete-toggle">
            <input
              type="checkbox"
              checked={isCompleted}
              onChange={(e) => onCompletedChange(metadata.number, e.target.checked)}
            />
            {UI_TEXT[lang].completedLabel}
          </label>
        </div>

        <p className="chapter-summary">{localizedSummary}</p>

        <ul className="chapter-facts">
          <li>{ui.domainBadge(metadata.domainNumber, localizedDomainName, metadata.domainWeightPercent)}</li>
          {metadata.examSkills.map((skill) => (
            <li key={skill}>{ui.skillBadge(skill)}</li>
          ))}
          <li>{ui.folderBadge(metadata.folderName)}</li>
        </ul>
      </header>

      <section className="chapter-section">
        <h3>{ui.keyTakeawaysHeading}</h3>
        <ul className="takeaways">
          {localizedTakeaways.map((item, i) => (
            <li key={i}>{item}</li>
          ))}
        </ul>
      </section>

      <section className="chapter-section">
        <h3>{ui.examTrapsHeading}</h3>
        {localizedTraps.map((trap, i) => (
          <div className="trap-item" key={i}>
            <p className="trap-scenario">{trap.scenario}</p>
            <div className="trap-answers">
              <div className="trap-answer right">
                <strong>{ui.rightAnswerLabel}</strong>
                {trap.rightAnswer}
              </div>
              <div className="trap-answer wrong">
                <strong>{ui.trapLabel}</strong>
                {trap.trap}
              </div>
            </div>
          </div>
        ))}
      </section>

      {markdownFiles.length > 0 && activeMdFile && (
        <section className="chapter-section">
          {markdownFiles.length > 1 && (
            <div className="tabs">
              {markdownFiles.map((f) => {
                const tabKey = getTabKey(f.fileName);
                const isActive = getTabKey(activeMdFile.fileName) === tabKey;
                return (
                  <button
                    key={f.fileName}
                    type="button"
                    className={`tab-btn ${isActive ? "active" : ""}`}
                    onClick={() => setSelectedMdTabKey(tabKey)}
                  >
                    {f.fileName}
                  </button>
                );
              })}
            </div>
          )}
          <MarkdownPreview content={activeMdFile.content} frontmatterLabel={ui.frontmatterLabel} />
        </section>
      )}

      <section className="chapter-section">
        <h3>{ui.filesHeading(visibleFiles.length)}</h3>
        <div className="tabs">
          {visibleFiles.map((f) => {
            const tabKey = getTabKey(f.fileName);
            const isActive = activeFile ? getTabKey(activeFile.fileName) === tabKey : false;
            return (
              <button
                key={f.fileName}
                type="button"
                className={`tab-btn ${isActive ? "active" : ""}`}
                onClick={() => setSelectedTabKey(tabKey)}
              >
                {f.fileName}
              </button>
            );
          })}
        </div>
        {activeFile && <pre className="code-viewer">{activeFile.content}</pre>}
      </section>

      <section className="chapter-section">
        <h3>{ui.runnerHeading}</h3>
        <div className="runner">
          <ApiKeyBanner lang={lang} status={apiKeyStatus} />

          <div className="runner-controls">
            <textarea
              className="prompt-box"
              value={prompt}
              onChange={(e) => setPrompt(e.target.value)}
              placeholder={ui.promptPlaceholder}
              aria-label={ui.promptPlaceholder}
            />

            {Object.keys(options).length > 0 && (
              <div className="options-row">
                {Object.entries(options).map(([k, v]) => (
                  <label className="opt-field" key={k}>
                    <span>{k}</span>
                    <input
                      value={v}
                      onChange={(e) => setOptions((prev) => ({ ...prev, [k]: e.target.value }))}
                    />
                  </label>
                ))}
              </div>
            )}

            <div className="actions-bar">
              <label className="dry-run">
                <input type="checkbox" checked={dryRun} onChange={(e) => setDryRun(e.target.checked)} />
                {ui.dryRunLabel}
              </label>

              <button type="button" className="primary-btn" disabled={running} onClick={handleRun}>
                {running ? ui.runningBtn : dryRun ? ui.runDryRunBtn : ui.runLiveBtn}
              </button>

              {metadata.supportsStreaming && (
                <button type="button" className="secondary-btn" disabled={running} onClick={handleStream}>
                  {ui.streamBtn}
                </button>
              )}
            </div>
          </div>

          {runError && (
            <div className="banner error" role="alert">
              <strong>{ui.errorLabel}</strong> {runError}
            </div>
          )}

          {streamText && (
            <div className="run-result">
              <h4>{ui.streamOutputHeading(streamEvents.length)}</h4>
              <pre className="output-pre">{streamText}</pre>
            </div>
          )}

          {runResult && (
            <div className="run-result">
              <p className="run-status">
                {runResult.executedLive ? ui.executedLiveBadge : ui.executedDryRunBadge}
                {runResult.metrics && <span>RequestId: {runResult.metrics.requestId ?? "n/a"}</span>}
              </p>

              <ul className="step-list">
                {runResult.steps.map((s, idx) => (
                  <li className="step-item" key={idx}>
                    <span className={`step-status ${s.status}`}>{s.status}</span>
                    <div>
                      <strong>{s.name}:</strong> {s.detail}
                    </div>
                  </li>
                ))}
              </ul>

              {runResult.metrics && (
                <div className="metrics-grid">
                  <div className="metric-box">
                    <span>{ui.metrics.model}</span>
                    <strong>{runResult.metrics.model}</strong>
                  </div>
                  <div className="metric-box">
                    <span>{ui.metrics.inputTokens}</span>
                    <strong>{runResult.metrics.inputTokens}</strong>
                  </div>
                  <div className="metric-box">
                    <span>{ui.metrics.outputTokens}</span>
                    <strong>{runResult.metrics.outputTokens}</strong>
                  </div>
                  <div className="metric-box">
                    <span>{ui.metrics.cacheRead}</span>
                    <strong>{runResult.metrics.cacheReadInputTokens}</strong>
                  </div>
                  <div className="metric-box">
                    <span>{ui.metrics.stopReason}</span>
                    <strong>{runResult.metrics.stopReason}</strong>
                  </div>
                  <div className="metric-box">
                    <span>{ui.metrics.latency}</span>
                    <strong>{runResult.metrics.latencyMs} ms</strong>
                  </div>
                  <div className="metric-box">
                    <span>{ui.metrics.estimatedCost}</span>
                    <strong>${runResult.metrics.estimatedCostUsd.toFixed(6)}</strong>
                  </div>
                </div>
              )}

              <h4>{ui.responseHeading}</h4>
              <pre className="output-pre">{runResult.output}</pre>

              {runResult.data !== undefined && runResult.data !== null && (
                <details className="structured-data">
                  <summary>{ui.structuredDataSummary}</summary>
                  <pre className="code-viewer">{JSON.stringify(runResult.data, null, 2)}</pre>
                </details>
              )}
            </div>
          )}
        </div>
      </section>
    </div>
  );
}
