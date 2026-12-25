import type { Language } from "./types";

/**
 * Each chapter has two titles that are not translations of each other: the book title (English) and a
 * descriptive one (Spanish). The heading shows the one written in the UI language; this subtitle is the
 * other one, translated into that same language.
 */
export const CHAPTER_SUBTITLES: Record<number, Record<Language, string>> = {
  1: {
    es: "Lo que evalúa este examen y una entrevista no",
    en: "Generation mechanics, tokens, context window, and model options"
  },
  2: {
    es: "Cuatro partes en cada llamada y tres puntos donde se rompe",
    en: "The 4 parts of a call, SDK retries, and 3 failure seams"
  },
  3: {
    es: "Mensajes, streaming y lotes: decide quién está esperando",
    en: "Messages API, SSE streaming, and Message Batches"
  },
  4: {
    es: "Elegir un modelo son tres números que no te dieron",
    en: "Model selection, cost per task, and release planning"
  },
  5: {
    es: "Dónde colocas una instrucción es una decisión de confianza",
    en: "Where instructions go, and how to revise prompts"
  },
  6: {
    es: "Que cumpla el esquema no significa que sea correcto",
    en: "Structured outputs, defensive parsing, and independent verification"
  },
  7: {
    es: "La ventana es un presupuesto y todo compite por él",
    en: "Managing the context budget: clearing, compaction, and isolation"
  },
  8: {
    es: "El costo depende de lo que reenvías, no de lo que preguntas",
    en: "Token economics, attribution, and prompt caching"
  },
  9: {
    es: "La descripción es la entrada, no la documentación",
    en: "Tool design, boundary clauses, and safe dispatch"
  },
  10: {
    es: "Un servidor, muchos clientes y el transporte según la localidad",
    en: "MCP servers: primitives, transport by locality, and the trust boundary"
  },
  11: {
    es: "Cuatro mecanismos, según lo que deba ejecutarse",
    en: "Choosing a mechanism: Skill, built-in tool, custom tool, or MCP server"
  },
  12: {
    es: "Si conoces los pasos, una cadena; si no, un agente",
    en: "Workflows vs. agents: the enumeration test and handoff contracts"
  },
  13: {
    es: "El bucle, el harness y lo que deja de ser responsabilidad tuya",
    en: "The agent loop, SDK vs. Managed Agents, and deterministic hooks"
  },
  14: {
    es: "Modos de permiso y dónde colocar la puerta humana",
    en: "Permission modes, settings precedence, and human gates"
  },
  15: {
    es: "Las restricciones que nadie menciona deciden el diseño",
    en: "Verifiable requirements and hard deployment constraints"
  },
  16: {
    es: "Las cinco fronteras que cruza tu aplicación",
    en: "The 5 application boundaries, PII in schemas, and session hygiene"
  },
  17: {
    es: "Construir sobre una dependencia con forma de modelo",
    en: "Engineering on a probabilistic dependency: SDK, CI, and concurrency"
  },
  18: {
    es: "Configuración, versiones e integración con el SDLC",
    en: "Prompt registry, pinned models, and per-environment configuration"
  },
  19: {
    es: "Evaluación, pruebas y trazas",
    en: "SMART evaluations, structural traces, and failure-mode diagnosis"
  },
  20: {
    es: "Defensa contra prompt injection y jailbreaks",
    en: "Defending against prompt injection, jailbreaks, and untrusted tool results"
  },
  21: {
    es: "Guardrails deterministas y mínimo privilegio",
    en: "Deterministic guardrails, least privilege, and points of refusal"
  },
  22: {
    es: "Manejo de claves API y credenciales",
    en: "Secure API key management, copy set, scrubbing, and signed tokens"
  },
  23: {
    es: "Operarlo después del lanzamiento",
    en: "Production operations: day-1 telemetry, refusals, and retirements"
  },
  24: {
    es: "Cómo extender Claude Code",
    en: "Claude Code extensions: rules, skills, subagents, hooks, and plugins"
  },
  25: {
    es: "Grounding y citación de fuentes",
    en: "Grounding, native API citations (DocumentBlockParam), and the structured-output workaround"
  }
};
