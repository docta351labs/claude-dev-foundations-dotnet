import { useEffect, useMemo, useState } from "react";
import {
  type ChapterDetailResponse,
  type ChapterFileInfo,
  type ChapterRunResponse,
  type StreamChunkEvent,
  runChapter,
  streamChapter3
} from "../api/client";
import { CHAPTERS_EN } from "../i18n/chaptersEn";
import type { Language } from "../i18n/types";
import { DOMAIN_NAMES_BY_LANG, UI_TEXT } from "../i18n/ui";
import { MarkdownPreview } from "./MarkdownPreview";

interface Props {
  lang: Language;
  detail: ChapterDetailResponse | null;
  loading: boolean;
  completed: number[];
  onCompletedChange: (chapterNumber: number, done: boolean) => void;
  apiKeyConfigured: boolean;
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

export function ChapterLab({
  lang,
  detail,
  loading,
  completed,
  onCompletedChange,
  apiKeyConfigured
}: Props) {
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

  const visibleFiles = useMemo(
    () => (detail ? orderAndFilterFiles(detail.files, lang) : []),
    [detail, lang]
  );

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
    return <div className="card">{ui.loading}</div>;
  }

  const { metadata } = detail;
  const enData = CHAPTERS_EN[metadata.number];

  const primaryTitle = lang === "en" ? metadata.title : metadata.spanishTitle;
  const secondaryTitle = lang === "en" ? metadata.spanishTitle : metadata.title;
  const localizedSummary = lang === "en" && enData ? enData.summary : metadata.summary;
  const localizedTakeaways = lang === "en" && enData ? enData.keyTakeaways : metadata.keyTakeaways;
  const localizedTraps = lang === "en" && enData ? enData.examTraps : metadata.examTraps;
  const localizedDomainName = DOMAIN_NAMES_BY_LANG[lang][metadata.domainNumber] ?? metadata.domainName;

  const activeFile =
    visibleFiles.find((f) => getTabKey(f.fileName) === selectedTabKey) ?? visibleFiles[0];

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
      <section className="card">
        <div className="chapter-header">
          <div className="chapter-heading">
            <div className="badge-row">
              <span className="badge accent">{ui.chapterBadge(metadata.number)}</span>
              <span className="badge">
                {ui.domainBadge(metadata.domainNumber, localizedDomainName, metadata.domainWeightPercent)}
              </span>
              <span className="badge">{ui.folderBadge(metadata.folderName)}</span>
            </div>
            <h2>{primaryTitle}</h2>
            <div style={{ fontSize: "0.85rem", color: "var(--muted)" }}>{secondaryTitle}</div>
          </div>
          <label className="complete-toggle">
            <input
              type="checkbox"
              checked={completed.includes(metadata.number)}
              onChange={(e) => onCompletedChange(metadata.number, e.target.checked)}
            />
            {UI_TEXT[lang].completedLabel}
          </label>
        </div>

        <p style={{ marginTop: 12 }}>{localizedSummary}</p>

        <div className="badge-row">
          {metadata.examSkills.map((skill) => (
            <span className="badge" key={skill}>
              {ui.skillBadge(skill)}
            </span>
          ))}
        </div>
      </section>

      <div className="grid-2">
        <section className="card">
          <h3 style={{ marginTop: 0 }}>{ui.keyTakeawaysHeading}</h3>
          <ul style={{ paddingLeft: 18, marginBottom: 0 }}>
            {localizedTakeaways.map((item, i) => (
              <li key={i} style={{ marginBottom: 8, fontSize: "0.9rem" }}>
                {item}
              </li>
            ))}
          </ul>
        </section>

        <section className="card">
          <h3 style={{ marginTop: 0 }}>{ui.examTrapsHeading}</h3>
          {localizedTraps.map((trap, i) => (
            <div className="trap-item" key={i}>
              <div>
                <strong>{ui.scenarioLabel}</strong> {trap.scenario}
              </div>
              <div style={{ marginTop: 4, color: "var(--ok)" }}>
                <strong>{ui.rightAnswerLabel}</strong> {trap.rightAnswer}
              </div>
              <div style={{ marginTop: 4, color: "var(--err)" }}>
                <strong>{ui.trapLabel}</strong> {trap.trap}
              </div>
            </div>
          ))}
        </section>
      </div>

      {markdownFiles.length > 0 && activeMdFile && (
        <section className="card">
          <div className="md-preview-header">
            {markdownFiles.length === 1 ? (
              <span className="badge">{activeMdFile.fileName}</span>
            ) : (
              <div className="tabs" style={{ marginBottom: 0 }}>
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
          </div>
          <MarkdownPreview
            content={activeMdFile.content}
            frontmatterLabel={ui.frontmatterLabel}
          />
        </section>
      )}

      <section className="card">
        <h3 style={{ marginTop: 0 }}>{ui.filesHeading(visibleFiles.length)}</h3>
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

      <section className="card">
        <h3 style={{ marginTop: 0 }}>{ui.runnerHeading}</h3>

        <div className="runner-controls">
          <textarea
            className="prompt-box"
            value={prompt}
            onChange={(e) => setPrompt(e.target.value)}
            placeholder={ui.promptPlaceholder}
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
            <label style={{ display: "flex", alignItems: "center", gap: 6, fontSize: "0.88rem" }}>
              <input
                type="checkbox"
                checked={dryRun}
                onChange={(e) => setDryRun(e.target.checked)}
              />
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
          <div className="banner warn" style={{ marginTop: 14, marginBottom: 0 }}>
            <div>
              <strong>{ui.errorLabel}</strong> {runError}
            </div>
          </div>
        )}

        {streamText && (
          <div style={{ marginTop: 16 }}>
            <h4>{ui.streamOutputHeading(streamEvents.length)}</h4>
            <pre className="output-pre">{streamText}</pre>
          </div>
        )}

        {runResult && (
          <div style={{ marginTop: 16 }}>
            <div className="badge-row" style={{ marginBottom: 10 }}>
              <span className="badge accent">
                {runResult.executedLive ? ui.executedLiveBadge : ui.executedDryRunBadge}
              </span>
              {runResult.metrics && (
                <span className="badge">RequestId: {runResult.metrics.requestId ?? "n/a"}</span>
              )}
            </div>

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

            <h4 style={{ marginBottom: 6 }}>{ui.responseHeading}</h4>
            <pre className="output-pre">{runResult.output}</pre>

            {runResult.data !== undefined && runResult.data !== null && (
              <details style={{ marginTop: 10 }}>
                <summary style={{ cursor: "pointer", fontSize: "0.85rem", color: "var(--muted)" }}>
                  {ui.structuredDataSummary}
                </summary>
                <pre className="code-viewer" style={{ marginTop: 8 }}>
                  {JSON.stringify(runResult.data, null, 2)}
                </pre>
              </details>
            )}
          </div>
        )}
      </section>
    </div>
  );
}
