import type { ChapterMetadata } from "../api/client";
import type { Language } from "./types";

/**
 * Every chapter has a title (its original name) and a subtitle (the topics it covers). The API sends the
 * title in English (`title`) and the subtitle in Spanish (`spanishTitle`); these are the missing halves.
 */
const TRANSLATIONS: Record<number, { titleEs: string; subtitleEn: string }> = {
  1: {
    titleEs: "Lo que evalúa este examen y una entrevista no",
    subtitleEn: "Generation mechanics, tokens, context window, and model options"
  },
  2: {
    titleEs: "Cuatro partes en cada llamada y tres puntos donde se rompe",
    subtitleEn: "The 4 parts of a call, SDK retries, and 3 failure seams"
  },
  3: {
    titleEs: "Mensajes, streaming y lotes: decide quién está esperando",
    subtitleEn: "Messages API, SSE streaming, and Message Batches"
  },
  4: {
    titleEs: "Elegir un modelo son tres números que no te dieron",
    subtitleEn: "Model selection, cost per task, and release planning"
  },
  5: {
    titleEs: "Dónde colocas una instrucción es una decisión de confianza",
    subtitleEn: "Where instructions go, and how to revise prompts"
  },
  6: {
    titleEs: "Que cumpla el esquema no significa que sea correcto",
    subtitleEn: "Structured outputs, defensive parsing, and independent verification"
  },
  7: {
    titleEs: "La ventana es un presupuesto y todo compite por él",
    subtitleEn: "Managing the context budget: clearing, compaction, and isolation"
  },
  8: {
    titleEs: "El costo depende de lo que reenvías, no de lo que preguntas",
    subtitleEn: "Token economics, attribution, and prompt caching"
  },
  9: {
    titleEs: "La descripción es la entrada, no la documentación",
    subtitleEn: "Tool design, boundary clauses, and safe dispatch"
  },
  10: {
    titleEs: "Un servidor, muchos clientes y el transporte según la localidad",
    subtitleEn: "MCP servers: primitives, transport by locality, and the trust boundary"
  },
  11: {
    titleEs: "Cuatro mecanismos, según lo que deba ejecutarse",
    subtitleEn: "Choosing a mechanism: Skill, built-in tool, custom tool, or MCP server"
  },
  12: {
    titleEs: "Si conoces los pasos, una cadena; si no, un agente",
    subtitleEn: "Workflows vs. agents: the enumeration test and handoff contracts"
  },
  13: {
    titleEs: "El bucle, el harness y lo que deja de ser responsabilidad tuya",
    subtitleEn: "The agent loop, SDK vs. Managed Agents, and deterministic hooks"
  },
  14: {
    titleEs: "Modos de permiso y dónde colocar la puerta humana",
    subtitleEn: "Permission modes, settings precedence, and human gates"
  },
  15: {
    titleEs: "Las restricciones que nadie menciona deciden el diseño",
    subtitleEn: "Verifiable requirements and hard deployment constraints"
  },
  16: {
    titleEs: "Las cinco fronteras que cruza tu aplicación",
    subtitleEn: "The 5 application boundaries, PII in schemas, and session hygiene"
  },
  17: {
    titleEs: "Construir sobre una dependencia con forma de modelo",
    subtitleEn: "Engineering on a probabilistic dependency: SDK, CI, and concurrency"
  },
  18: {
    titleEs: "Configuración, versiones e integración con el SDLC",
    subtitleEn: "Prompt registry, pinned models, and per-environment configuration"
  },
  19: {
    titleEs: "Evaluación, pruebas y trazas",
    subtitleEn: "SMART evaluations, structural traces, and failure-mode diagnosis"
  },
  20: {
    titleEs: "Defensa contra prompt injection y jailbreaks",
    subtitleEn: "Defending against prompt injection, jailbreaks, and untrusted tool results"
  },
  21: {
    titleEs: "Guardrails deterministas y mínimo privilegio",
    subtitleEn: "Deterministic guardrails, least privilege, and points of refusal"
  },
  22: {
    titleEs: "Manejo de claves API y credenciales",
    subtitleEn: "Secure API key management, copy set, scrubbing, and signed tokens"
  },
  23: {
    titleEs: "Operarlo después del lanzamiento",
    subtitleEn: "Production operations: day-1 telemetry, refusals, and retirements"
  },
  24: {
    titleEs: "Cómo extender Claude Code",
    subtitleEn: "Claude Code extensions: rules, skills, subagents, hooks, and plugins"
  },
  25: {
    titleEs: "Grounding y citación de fuentes",
    subtitleEn: "Grounding, native API citations (DocumentBlockParam), and the structured-output workaround"
  }
};

export function getChapterHeading(chapter: ChapterMetadata, lang: Language): { title: string; subtitle?: string } {
  const translation = TRANSLATIONS[chapter.number];
  return lang === "en"
    ? { title: chapter.title, subtitle: translation?.subtitleEn }
    : { title: translation?.titleEs ?? chapter.title, subtitle: chapter.spanishTitle };
}
