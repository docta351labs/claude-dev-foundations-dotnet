import { useState } from "react";
import type { ChapterMetadata, DomainSummary } from "../api/client";
import { CHAPTERS_EN } from "../i18n/chaptersEn";
import { getChapterHeading } from "../i18n/chapterTitles";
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
  const [menuOpen, setMenuOpen] = useState(false); // only matters on narrow screens

  const domainProgress = domains.map((d) => ({
    number: d.domainNumber,
    weight: d.weightPercent,
    fraction: d.chapters.filter((n) => completed.includes(n)).length / d.chapters.length
  }));
  const weightCovered = Math.round(domainProgress.reduce((sum, d) => sum + d.weight * d.fraction, 0));

  return (
    <aside className="sidebar">
      <div className="brand">
        <h1>ClaudeCert-Dev</h1>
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
      <p className="sidebar-subtitle">{ui.sidebarSubtitle}</p>

      {chapters.length > 0 && (
        <>
          <div className="blueprint" aria-hidden="true">
            {domainProgress.map((d) => (
              <div key={d.number} className="blueprint-domain" style={{ flex: `${d.weight} 1 0` }}>
                <div className="blueprint-fill" style={{ width: `${d.fraction * 100}%` }} />
              </div>
            ))}
          </div>
          <p className="progress-summary">
            <strong>
              {ui.completedCount(
                chapters.filter((c) => completed.includes(c.number)).length,
                chapters.length
              )}
            </strong>
            {ui.weightCovered(weightCovered)}
          </p>
        </>
      )}

      <a className="exam-link" href="/exam.html">
        {ui.practiceExam}
      </a>
      {__HAS_MOCK_EXAM__ && (
        <a className="exam-link secondary" href="/mock-exam/">
          {ui.mockExam}
        </a>
      )}

      <button
        type="button"
        className="menu-toggle"
        aria-expanded={menuOpen}
        aria-controls="chapter-menu"
        onClick={() => setMenuOpen((open) => !open)}
      >
        {menuOpen ? ui.hideChapters : ui.showChapters}
      </button>

      <nav id="chapter-menu" className={`chapter-menu ${menuOpen ? "open" : ""}`}>
        <input
          className="search-input"
          type="search"
          placeholder={ui.searchPlaceholder}
          aria-label={ui.searchPlaceholder}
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
              const heading = getChapterHeading(c, lang);
              return (
                heading.title.toLowerCase().includes(q) ||
                heading.subtitle?.toLowerCase().includes(q) ||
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
            <section key={domain.domainNumber}>
              <h2 className="domain-header">
                {domainTitle}
                <span className="weight">{domain.weightPercent}%</span>
              </h2>

              {domainChapters.map((ch) => (
                <button
                  key={ch.number}
                  type="button"
                  className={`chapter-btn ${ch.number === selectedNumber ? "active" : ""}`}
                  aria-current={ch.number === selectedNumber}
                  onClick={() => {
                    onSelectChapter(ch.number);
                    setMenuOpen(false);
                  }}
                >
                  <span className={`bubble ${completed.includes(ch.number) ? "filled" : ""}`}>
                    {ch.number}
                  </span>
                  <span>{getChapterHeading(ch, lang).title}</span>
                  {completed.includes(ch.number) && (
                    <span
                      className="ch-done"
                      role="img"
                      aria-label={ui.completedLabel}
                      title={ui.completedLabel}
                    >
                      ✓
                    </span>
                  )}
                </button>
              ))}
            </section>
          );
        })}
      </nav>
    </aside>
  );
}
