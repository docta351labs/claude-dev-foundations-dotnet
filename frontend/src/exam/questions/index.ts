import { DOMAIN_1 } from "./domain1";
import { DOMAIN_2 } from "./domain2";
import { DOMAIN_3, DOMAIN_4, DOMAIN_5 } from "./domains3to5";
import { DOMAIN_6, DOMAIN_7, DOMAIN_8 } from "./domains6to8";
import type { ExamQuestion } from "./types";

export type { ExamQuestion } from "./types";

/** Blueprint weights applied to 70 items: 12 / 14 / 6 / 7 / 8 / 10 / 6 / 7. */
export const QUESTIONS_BY_DOMAIN: Record<number, ExamQuestion[]> = {
  1: DOMAIN_1,
  2: DOMAIN_2,
  3: DOMAIN_3,
  4: DOMAIN_4,
  5: DOMAIN_5,
  6: DOMAIN_6,
  7: DOMAIN_7,
  8: DOMAIN_8
};

export const QUESTIONS: ExamQuestion[] = Object.values(QUESTIONS_BY_DOMAIN).flat();

export const QUESTION_BY_ID = new Map(QUESTIONS.map((q) => [q.id, q]));
