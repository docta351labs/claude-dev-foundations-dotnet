import { QUESTION_BY_ID, QUESTIONS, QUESTIONS_BY_DOMAIN, type ExamQuestion } from "./questions";

export const EXAM_MINUTES = 120;
export const PASSING_SCORE = 720;
const STORAGE_KEY = "claudecert-exam-attempt";

export interface Attempt {
  /** Question ids in the order they are shown. */
  order: string[];
  /** Per question: original option indexes in the order they are shown. */
  optionOrder: Record<string, number[]>;
  /** Per question: original indexes of the selected options. */
  answers: Record<string, number[]>;
  flagged: string[];
  current: number;
  startedAt: number;
  endsAt: number;
  submittedAt: number | null;
}

function shuffle<T>(items: T[]): T[] {
  const out = [...items];
  for (let i = out.length - 1; i > 0; i--) {
    const j = Math.floor(Math.random() * (i + 1));
    [out[i], out[j]] = [out[j], out[i]];
  }
  return out;
}

export function createAttempt(now = Date.now()): Attempt {
  return {
    order: shuffle(QUESTIONS.map((q) => q.id)),
    optionOrder: Object.fromEntries(
      QUESTIONS.map((q) => [q.id, shuffle(q.es.options.map((_, i) => i))])
    ),
    answers: {},
    flagged: [],
    current: 0,
    startedAt: now,
    endsAt: now + EXAM_MINUTES * 60_000,
    submittedAt: null
  };
}

export function loadAttempt(): Attempt | null {
  try {
    const raw = window.localStorage.getItem(STORAGE_KEY);
    if (!raw) return null;
    const attempt = JSON.parse(raw) as Attempt;
    // Drop attempts saved against a different version of the question bank.
    const matchesBank =
      attempt.order.length === QUESTIONS.length &&
      attempt.order.every(
        (id) => attempt.optionOrder[id]?.length === QUESTION_BY_ID.get(id)?.es.options.length
      );
    return matchesBank ? attempt : null;
  } catch {
    return null;
  }
}

export function saveAttempt(attempt: Attempt | null) {
  try {
    if (attempt) window.localStorage.setItem(STORAGE_KEY, JSON.stringify(attempt));
    else window.localStorage.removeItem(STORAGE_KEY);
  } catch {
    // Storage unavailable: the exam still works, it just won't survive a reload.
  }
}

export function isComplete(q: ExamQuestion, selected: number[] = []): boolean {
  return selected.length === q.correct;
}

/** All-or-nothing: every correct option selected and nothing else. */
export function isCorrect(q: ExamQuestion, selected: number[] = []): boolean {
  return isComplete(q, selected) && selected.every((i) => i < q.correct);
}

export function gradeAttempt(attempt: Attempt) {
  const domains = Object.entries(QUESTIONS_BY_DOMAIN).map(([domain, questions]) => ({
    domain: Number(domain),
    total: questions.length,
    correct: questions.filter((q) => isCorrect(q, attempt.answers[q.id])).length
  }));
  const correct = domains.reduce((sum, d) => sum + d.correct, 0);
  // Linear approximation of the 100-1000 scale; the real conversion is not public.
  const score = Math.round(100 + (900 * correct) / QUESTIONS.length);
  return { domains, correct, score, passed: score >= PASSING_SCORE };
}
