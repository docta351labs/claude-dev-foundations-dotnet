export type Language = "es" | "en";

export interface LocalizedExamTrap {
  scenario: string;
  rightAnswer: string;
  trap: string;
}

export interface ChapterTranslation {
  summary: string;
  keyTakeaways: string[];
  examTraps: LocalizedExamTrap[];
  defaultPrompt: string;
}
