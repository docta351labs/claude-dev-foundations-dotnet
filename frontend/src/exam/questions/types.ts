export interface QuestionText {
  stem: string;
  /** The correct options ALWAYS come first (see `correct`); the UI shuffles them per attempt. */
  options: string[];
  why: string;
}

export interface ExamQuestion {
  id: string;
  chapter: number;
  /** How many options are correct: options[0 .. correct - 1]. */
  correct: 1 | 2;
  es: QuestionText;
  en: QuestionText;
}
