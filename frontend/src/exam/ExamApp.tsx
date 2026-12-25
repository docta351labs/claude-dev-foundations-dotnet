import { useEffect, useRef, useState } from "react";
import type { Language } from "../i18n/types";
import { DOMAIN_NAMES_BY_LANG } from "../i18n/ui";
import {
  createAttempt,
  gradeAttempt,
  isComplete,
  isCorrect,
  loadAttempt,
  saveAttempt,
  type Attempt
} from "./attempt";
import { QUESTION_BY_ID, QUESTIONS_BY_DOMAIN, type ExamQuestion } from "./questions";
import { EXAM_TEXT, type ExamText } from "./text";

const LANG_STORAGE_KEY = "claudecert-lang"; // shared with the main lab UI

function initialLanguage(): Language {
  try {
    return window.localStorage.getItem(LANG_STORAGE_KEY) === "en" ? "en" : "es";
  } catch {
    return "es";
  }
}

function getQuestion(id: string): ExamQuestion {
  return QUESTION_BY_ID.get(id)!;
}

const letter = (i: number) => String.fromCharCode(65 + i);

function formatClock(ms: number): string {
  const total = Math.max(0, Math.ceil(ms / 1000));
  const pad = (n: number) => String(n).padStart(2, "0");
  return `${Math.floor(total / 3600)}:${pad(Math.floor((total % 3600) / 60))}:${pad(total % 60)}`;
}

/** Renders `code` spans written with backticks. */
function Rich({ text }: { text: string }) {
  return <>{text.split("`").map((part, i) => (i % 2 ? <code key={i}>{part}</code> : part))}</>;
}

export function ExamApp() {
  const [lang, setLang] = useState<Language>(initialLanguage);
  const [attempt, setAttempt] = useState<Attempt | null>(loadAttempt);
  const [reviewing, setReviewing] = useState(false);
  const [now, setNow] = useState(Date.now);
  const t = EXAM_TEXT[lang];
  const running = attempt !== null && attempt.submittedAt === null;

  useEffect(() => {
    document.documentElement.lang = lang;
    document.title = EXAM_TEXT[lang].title;
    try {
      window.localStorage.setItem(LANG_STORAGE_KEY, lang);
    } catch {
      // ignore storage errors
    }
  }, [lang]);

  useEffect(() => saveAttempt(attempt), [attempt]);

  useEffect(() => {
    if (!running) return;
    const tick = () => setNow(Date.now());
    tick();
    const timer = window.setInterval(tick, 500);
    return () => window.clearInterval(timer);
  }, [running]);

  useEffect(() => {
    if (running && now >= attempt.endsAt) {
      setAttempt({ ...attempt, submittedAt: attempt.endsAt });
    }
  }, [running, now, attempt]);

  function goTo(index: number) {
    setAttempt((a) => a && { ...a, current: index });
    setReviewing(false);
  }

  function start() {
    setNow(Date.now());
    setReviewing(false);
    setAttempt(createAttempt());
  }

  function submit() {
    setAttempt((a) => a && { ...a, submittedAt: Math.min(Date.now(), a.endsAt) });
    window.scrollTo(0, 0);
  }

  const remaining = attempt ? attempt.endsAt - now : 0;

  return (
    <>
      <header className="topbar">
        <div className="topbar-inner">
          <strong>{t.title}</strong>
          {running ? (
            <span className={`clock ${remaining < 5 * 60_000 ? "low" : ""}`} role="timer" aria-label={t.timeLeft}>
              {formatClock(remaining)}
            </span>
          ) : (
            <a href="/">{t.backToLab}</a>
          )}
          <div className="langs" role="group" aria-label={t.language}>
            {(["es", "en"] as const).map((code) => (
              <button key={code} type="button" aria-pressed={lang === code} onClick={() => setLang(code)}>
                {code.toUpperCase()}
              </button>
            ))}
          </div>
        </div>
      </header>

      <main>
        {!attempt && <Intro t={t} lang={lang} onStart={start} />}
        {running && !reviewing && (
          <QuestionView
            key={attempt.order[attempt.current]}
            t={t}
            lang={lang}
            attempt={attempt}
            onChange={setAttempt}
            onGoTo={goTo}
            onReview={() => setReviewing(true)}
          />
        )}
        {running && reviewing && (
          <Review t={t} attempt={attempt} onGoTo={goTo} onSubmit={submit} />
        )}
        {attempt && !running && (
          <Results t={t} lang={lang} attempt={attempt} onRestart={() => setAttempt(null)} />
        )}
      </main>
    </>
  );
}

function Intro({ t, lang, onStart }: { t: ExamText; lang: Language; onStart: () => void }) {
  return (
    <>
      <p className="muted">{t.subtitle}</p>
      <h1>{t.title}</h1>
      <p className="lead">{t.introLead}</p>
      <ul className="rules">
        {t.rules.map((rule) => (
          <li key={rule}>{rule}</li>
        ))}
      </ul>
      <p>{t.passNote}</p>
      <button type="button" className="primary" onClick={onStart}>
        {t.start}
      </button>

      <h2>{t.distribution}</h2>
      <table>
        <tbody>
          {Object.entries(QUESTIONS_BY_DOMAIN).map(([domain, questions]) => (
            <tr key={domain}>
              <th scope="row">{DOMAIN_NAMES_BY_LANG[lang][Number(domain)]}</th>
              <td className="num">{questions.length}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </>
  );
}

interface QuestionViewProps {
  t: ExamText;
  lang: Language;
  attempt: Attempt;
  onChange: (attempt: Attempt) => void;
  onGoTo: (index: number) => void;
  onReview: () => void;
}

function QuestionView({ t, lang, attempt, onChange, onGoTo, onReview }: QuestionViewProps) {
  const { order, current } = attempt;
  const q = getQuestion(order[current]);
  const selected = attempt.answers[q.id] ?? [];
  const flagged = attempt.flagged.includes(q.id);
  const multiple = q.correct === 2;
  const full = multiple && isComplete(q, selected);
  const isLast = current === order.length - 1;

  // Move focus to the new question so keyboard and screen-reader users start at the stem.
  const stemRef = useRef<HTMLHeadingElement>(null);
  useEffect(() => {
    stemRef.current?.focus({ preventScroll: true });
    window.scrollTo(0, 0);
  }, []);

  function toggle(option: number) {
    const next = !multiple
      ? [option]
      : selected.includes(option)
        ? selected.filter((i) => i !== option)
        : [...selected, option];
    onChange({ ...attempt, answers: { ...attempt.answers, [q.id]: next } });
  }

  function toggleFlag() {
    onChange({
      ...attempt,
      flagged: flagged ? attempt.flagged.filter((id) => id !== q.id) : [...attempt.flagged, q.id]
    });
  }

  return (
    <>
      <div className="question-head">
        <span>{t.question(current + 1, order.length)}</span>
        <label className="flag">
          <input type="checkbox" checked={flagged} onChange={toggleFlag} />
          {t.flag}
        </label>
      </div>
      <progress value={current + 1} max={order.length} aria-hidden="true" />

      <h1 className="stem" id="stem" ref={stemRef} tabIndex={-1}>
        <Rich text={q[lang].stem} />
      </h1>
      <p className="instruction" id="instruction">
        {multiple ? t.selectTwo : t.selectOne}
      </p>

      <div role={multiple ? "group" : "radiogroup"} aria-labelledby="stem" aria-describedby="instruction">
        {attempt.optionOrder[q.id].map((option, i) => {
          const checked = selected.includes(option);
          const disabled = full && !checked;
          return (
            <label key={option} className={`option ${checked ? "checked" : ""} ${disabled ? "disabled" : ""}`}>
              <input
                className="visually-hidden"
                type={multiple ? "checkbox" : "radio"}
                name={q.id}
                checked={checked}
                disabled={disabled}
                onChange={() => toggle(option)}
              />
              <span className={`bubble ${checked ? "filled" : ""}`}>{letter(i)}</span>
              <span>
                <Rich text={q[lang].options[option]} />
              </span>
            </label>
          );
        })}
      </div>
      {multiple && (
        <p className="hint" aria-live="polite">
          {full ? t.twoChosen : ""}
        </p>
      )}

      <nav className="actions">
        <button type="button" disabled={current === 0} onClick={() => onGoTo(current - 1)}>
          {t.previous}
        </button>
        {!isLast && (
          <button type="button" className="primary" onClick={() => onGoTo(current + 1)}>
            {t.next}
          </button>
        )}
        <button type="button" className={isLast ? "primary" : "push-right"} onClick={onReview}>
          {t.review}
        </button>
      </nav>
    </>
  );
}

interface ReviewProps {
  t: ExamText;
  attempt: Attempt;
  onGoTo: (index: number) => void;
  onSubmit: () => void;
}

function Review({ t, attempt, onGoTo, onSubmit }: ReviewProps) {
  const { order } = attempt;
  const answered = order.filter((id) => isComplete(getQuestion(id), attempt.answers[id])).length;
  const missing = order.length - answered;

  return (
    <>
      <h1>{t.reviewTitle}</h1>
      <p>{t.reviewSummary(answered, order.length, attempt.flagged.length)}</p>
      <p className={missing ? "warning" : ""}>{missing ? t.incompleteWarning(missing) : t.allAnswered}</p>

      <div className="legend">
        <span><i className="bubble filled" />{t.stateAnswered}</span>
        <span><i className="bubble" />{t.stateIncomplete}</span>
        <span><i className="bubble flagged" />{t.stateFlagged}</span>
      </div>
      <div className="grid">
        {order.map((id, i) => {
          const done = isComplete(getQuestion(id), attempt.answers[id]);
          const flagged = attempt.flagged.includes(id);
          const states = [done ? t.stateAnswered : t.stateIncomplete, flagged && t.stateFlagged].filter(Boolean);
          return (
            <button
              key={id}
              type="button"
              className={`bubble ${done ? "filled" : ""} ${flagged ? "flagged" : ""}`}
              aria-label={`${t.question(i + 1, order.length)}: ${states.join(", ")}`}
              onClick={() => onGoTo(i)}
            >
              {i + 1}
            </button>
          );
        })}
      </div>

      <nav className="actions">
        <button type="button" onClick={() => onGoTo(attempt.current)}>
          {t.backToExam}
        </button>
        <button type="button" className="primary" onClick={onSubmit}>
          {t.submit}
        </button>
      </nav>
    </>
  );
}

type Filter = "wrong" | "flagged" | "all";

interface ResultsProps {
  t: ExamText;
  lang: Language;
  attempt: Attempt;
  onRestart: () => void;
}

function Results({ t, lang, attempt, onRestart }: ResultsProps) {
  const [filter, setFilter] = useState<Filter>("wrong");
  const { domains, correct, score, passed } = gradeAttempt(attempt);
  const minutes = Math.round((attempt.submittedAt! - attempt.startedAt) / 60_000);

  const items = attempt.order.map((id, i) => {
    const q = getQuestion(id);
    return { q, n: i + 1, ok: isCorrect(q, attempt.answers[id]) };
  });
  const byFilter: Record<Filter, typeof items> = {
    wrong: items.filter((item) => !item.ok),
    flagged: items.filter((item) => attempt.flagged.includes(item.q.id)),
    all: items
  };
  const filterLabels: Record<Filter, string> = {
    wrong: t.filterWrong,
    flagged: t.filterFlagged,
    all: t.filterAll
  };

  return (
    <>
      <h1 className={passed ? "good" : "bad"}>{passed ? t.passed : t.failed}</h1>
      <p className="score">
        <strong>{score}</strong> {t.scoreOf}
      </p>
      <p>{t.resultLine(correct, attempt.order.length, minutes)}</p>
      <p className="muted small">{t.scoreNote}</p>
      <button type="button" onClick={onRestart}>
        {t.newAttempt}
      </button>

      <h2>{t.byDomain}</h2>
      <table>
        <tbody>
          {domains.map((d) => (
            <tr key={d.domain}>
              <th scope="row">{DOMAIN_NAMES_BY_LANG[lang][d.domain]}</th>
              <td className="bar">
                <progress value={d.correct} max={d.total} aria-hidden="true" />
              </td>
              <td className="num">
                {d.correct}/{d.total}
              </td>
            </tr>
          ))}
        </tbody>
      </table>

      <h2>{t.corrections}</h2>
      <div className="filters" role="group" aria-label={t.corrections}>
        {(Object.keys(byFilter) as Filter[]).map((key) => (
          <button key={key} type="button" aria-pressed={filter === key} onClick={() => setFilter(key)}>
            {filterLabels[key]} ({byFilter[key].length})
          </button>
        ))}
      </div>
      {byFilter[filter].length === 0 && <p className="muted">{t.noneInFilter}</p>}
      {byFilter[filter].map(({ q, n, ok }) => (
        <Correction key={q.id} t={t} lang={lang} attempt={attempt} q={q} n={n} ok={ok} />
      ))}
    </>
  );
}

interface CorrectionProps {
  t: ExamText;
  lang: Language;
  attempt: Attempt;
  q: ExamQuestion;
  n: number;
  ok: boolean;
}

function Correction({ t, lang, attempt, q, n, ok }: CorrectionProps) {
  const selected = attempt.answers[q.id] ?? [];
  const verdict = ok ? t.right : isComplete(q, selected) ? t.wrong : t.unanswered;

  return (
    <article className="correction">
      <p className="correction-head">
        <span>
          {n}. <span className={ok ? "good" : "bad"}>{verdict}</span>
        </span>
        <span className="muted">
          {t.chapter} {q.chapter}
        </span>
      </p>
      <h3>
        <Rich text={q[lang].stem} />
      </h3>
      <ul>
        {attempt.optionOrder[q.id].map((option, i) => {
          const right = option < q.correct;
          const mine = selected.includes(option);
          const tags = [right && t.correctAnswer, mine && t.yourAnswer].filter(Boolean);
          return (
            <li key={option} className={right ? "is-right" : mine ? "is-wrong" : ""}>
              <span className={`bubble ${mine ? "filled" : ""}`}>{letter(i)}</span>
              <span>
                <Rich text={q[lang].options[option]} />
                {tags.length > 0 && <em>{tags.join(", ")}</em>}
              </span>
            </li>
          );
        })}
      </ul>
      <p>
        <Rich text={q[lang].why} />
      </p>
    </article>
  );
}
