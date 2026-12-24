import type { Language } from "../i18n/types";

const es = {
  title: "Simulacro CCDV-F",
  subtitle: "Claude Certified Developer – Foundations",
  backToLab: "Volver al laboratorio",
  language: "Idioma",
  introLead:
    "70 preguntas basadas en los 25 capítulos, con los pesos oficiales de cada dominio y el mismo tiempo que el examen real.",
  rules: [
    "Tienes 120 minutos. El reloj sigue corriendo aunque cierres la página, y al llegar a cero el examen se entrega solo.",
    "La mayoría de las preguntas tiene una única respuesta correcta. En otras debes elegir dos, y siempre se indica.",
    "En las preguntas de dos respuestas solo puntúa acertar ambas.",
    "No se descuentan puntos por fallar: contesta todas.",
    "Puedes marcar preguntas y volver a ellas antes de entregar. Las correcciones aparecen al final."
  ],
  passNote: "Se aprueba con 720 en una escala de 100 a 1000.",
  distribution: "Preguntas por dominio",
  start: "Empezar examen",
  question: (n: number, total: number) => `Pregunta ${n} de ${total}`,
  selectOne: "Elige UNA respuesta.",
  selectTwo: "Elige DOS respuestas.",
  twoChosen: "Ya has elegido dos. Desmarca una para cambiarla.",
  timeLeft: "Tiempo restante",
  flag: "Marcar para revisar",
  previous: "Anterior",
  next: "Siguiente",
  review: "Revisar y entregar",
  reviewTitle: "Revisión antes de entregar",
  reviewSummary: (answered: number, total: number, flagged: number) =>
    `${answered} de ${total} contestadas · ${flagged} marcadas`,
  incompleteWarning: (n: number) =>
    n === 1 ? "Queda 1 pregunta sin completar." : `Quedan ${n} preguntas sin completar.`,
  allAnswered: "Has contestado todas las preguntas.",
  stateAnswered: "Contestada",
  stateIncomplete: "Sin completar",
  stateFlagged: "Marcada",
  backToExam: "Volver al examen",
  submit: "Entregar examen",
  passed: "Aprobado",
  failed: "No aprobado",
  scoreOf: "de 1000",
  resultLine: (correct: number, total: number, minutes: number) =>
    `${correct} de ${total} correctas en ${minutes} min`,
  scoreNote:
    "Puntuación aproximada: Anthropic no publica cómo convierte los aciertos a la escala de 100 a 1000. Aquí se usa una conversión lineal, y para aprobar hacen falta 49 aciertos.",
  byDomain: "Resultado por dominio",
  corrections: "Corrección",
  filterWrong: "Falladas",
  filterFlagged: "Marcadas",
  filterAll: "Todas",
  noneInFilter: "No hay preguntas en este filtro.",
  right: "Correcta",
  wrong: "Incorrecta",
  unanswered: "Sin completar",
  yourAnswer: "Tu respuesta",
  correctAnswer: "Respuesta correcta",
  chapter: "Capítulo",
  newAttempt: "Hacer otro intento"
};

const en: typeof es = {
  title: "CCDV-F practice exam",
  subtitle: "Claude Certified Developer – Foundations",
  backToLab: "Back to the lab",
  language: "Language",
  introLead:
    "70 questions based on the 25 chapters, with the official domain weights and the same time limit as the real exam.",
  rules: [
    "You have 120 minutes. The clock keeps running if you close the page, and the exam submits itself at zero.",
    "Most questions have a single correct answer. Others ask you to choose two, and always say so.",
    "Two-answer questions only score if both answers are right.",
    "There is no penalty for wrong answers: answer everything.",
    "You can flag questions and return to them before submitting. Corrections appear at the end."
  ],
  passNote: "The passing score is 720 on a scale of 100 to 1000.",
  distribution: "Questions per domain",
  start: "Start exam",
  question: (n, total) => `Question ${n} of ${total}`,
  selectOne: "Select ONE answer.",
  selectTwo: "Select TWO answers.",
  twoChosen: "You have already chosen two. Clear one to change it.",
  timeLeft: "Time remaining",
  flag: "Flag for review",
  previous: "Previous",
  next: "Next",
  review: "Review and submit",
  reviewTitle: "Review before submitting",
  reviewSummary: (answered, total, flagged) =>
    `${answered} of ${total} answered · ${flagged} flagged`,
  incompleteWarning: (n) =>
    n === 1 ? "1 question is still incomplete." : `${n} questions are still incomplete.`,
  allAnswered: "You have answered every question.",
  stateAnswered: "Answered",
  stateIncomplete: "Incomplete",
  stateFlagged: "Flagged",
  backToExam: "Back to the exam",
  submit: "Submit exam",
  passed: "Passed",
  failed: "Not passed",
  scoreOf: "out of 1000",
  resultLine: (correct, total, minutes) => `${correct} of ${total} correct in ${minutes} min`,
  scoreNote:
    "Approximate score: Anthropic does not publish how correct answers convert to the 100 to 1000 scale. This uses a linear conversion, and passing takes 49 correct answers.",
  byDomain: "Results by domain",
  corrections: "Corrections",
  filterWrong: "Missed",
  filterFlagged: "Flagged",
  filterAll: "All",
  noneInFilter: "No questions match this filter.",
  right: "Correct",
  wrong: "Incorrect",
  unanswered: "Incomplete",
  yourAnswer: "Your answer",
  correctAnswer: "Correct answer",
  chapter: "Chapter",
  newAttempt: "Take it again"
};

export type ExamText = typeof es;
export const EXAM_TEXT: Record<Language, ExamText> = { es, en };
