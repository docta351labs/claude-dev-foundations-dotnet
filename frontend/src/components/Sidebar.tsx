import type { ChapterMetadata, DomainSummary } from "../api/client";
import { CHAPTERS_EN } from "../i18n/chaptersEn";
import type { Language } from "../i18n/types";
import { DOMAIN_NAMES_BY_LANG, UI_TEXT } from "../i18n/ui";

interface Props {
  lang: Language;
  onLangChange: (lang: Language) => void;
  domains: DomainSummary[];
  chapters: ChapterMetadata[];
  selectedNumber: number;
  completed: number[];
  search: string;
  onSearchChange: (value: string) => void;
  onSelectChapter: (chapterNumber: number) => void;
}

export function Sidebar({
  lang,
  onLangChange,
  domains,
  chapters,
  selectedNumber,
  completed,
  search,
  onSearchChange,
  onSelectChapter
}: Props) {
  const ui = UI_TEXT[lang];
  const q = search.trim().toLowerCase();
  const byNumber = new Map(chapters.map((c) => [c.number, c]));

  return (
    <aside className="sidebar">
      <div className="brand">
        <div className="brand-top">
          <h1>ClaudeCert-Dev · CCDV-F</h1>
          <div className="lang-toggle" role="group" aria-label={ui.languageToggleLabel}>
            <button
              type="button"
              className={`lang-btn ${lang === "es" ? "active" : ""}`}
              aria-pressed={lang === "es"}
              onClick={() => onLangChange("es")}
            >
              ES
            </button>
            <button
              type="button"
              className={`lang-btn ${lang === "en" ? "active" : ""}`}
              aria-pressed={lang === "en"}
              onClick={() => onLangChange("en")}
            >
              EN
            </button>
          </div>
        </div>
        <p>{ui.sidebarSubtitle}</p>
        <a className="exam-link" href="/exam.html">
          {ui.practiceExam}
        </a>
      </div>

      {chapters.length > 0 && (
        <p className="progress-summary">
          {ui.completedCount(chapters.filter((c) => completed.includes(c.number)).length, chapters.length)}
        </p>
      )}

      <input
        className="search-input"
        type="search"
        placeholder={ui.searchPlaceholder}
        value={search}
        onChange={(e) => onSearchChange(e.target.value)}
      />

      {domains.map((domain) => {
        const domainChapters = domain.chapters
          .map((n) => byNumber.get(n))
          .filter((c): c is ChapterMetadata => Boolean(c))
          .filter((c) => {
            if (!q) return true;
            const enSummary = CHAPTERS_EN[c.number]?.summary ?? "";
            return (
              c.spanishTitle.toLowerCase().includes(q) ||
              c.title.toLowerCase().includes(q) ||
              c.summary.toLowerCase().includes(q) ||
              enSummary.toLowerCase().includes(q) ||
              c.examSkills.some((s) => s.toLowerCase().includes(q)) ||
              String(c.number) === q
            );
          });

        if (domainChapters.length === 0) return null;

        const domainTitle = DOMAIN_NAMES_BY_LANG[lang][domain.domainNumber] ?? domain.domainName;

        return (
          <div className="domain-group" key={domain.domainNumber}>
            <div className="domain-header">
              <span>
                {ui.domainShortPrefix}
                {domain.domainNumber}. {domainTitle}
              </span>
              <span className="weight-pill">{domain.weightPercent}%</span>
            </div>

            {domainChapters.map((ch) => (
              <button
                key={ch.number}
                type="button"
                className={`chapter-btn ${ch.number === selectedNumber ? "active" : ""}`}
                onClick={() => onSelectChapter(ch.number)}
              >
                <span className="ch-num">#{String(ch.number).padStart(2, "0")}</span>
                <span className="ch-title">{lang === "en" ? ch.title : ch.spanishTitle}</span>
                {completed.includes(ch.number) && (
                  <span className="ch-done" role="img" aria-label={ui.completedLabel} title={ui.completedLabel}>
                    ✓
                  </span>
                )}
              </button>
            ))}
          </div>
        );
      })}
    </aside>
  );
}
