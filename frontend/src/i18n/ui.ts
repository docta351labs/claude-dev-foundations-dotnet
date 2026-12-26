import type { Language } from "./types";

export const DOMAIN_NAMES_BY_LANG: Record<Language, Record<number, string>> = {
  es: {
    1: "Agentes y Workflows",
    2: "Aplicaciones e Integración",
    3: "Claude Code",
    4: "Evaluación, Testing y Diagnóstico",
    5: "Selección y Optimización de Modelos",
    6: "Ingeniería de Prompts y Contexto",
    7: "Seguridad y Protección",
    8: "Herramientas y MCP"
  },
  en: {
    1: "Agents and Workflows",
    2: "Applications and Integration",
    3: "Claude Code",
    4: "Evaluation, Testing, and Debugging",
    5: "Model Selection and Optimization",
    6: "Prompt and Context Engineering",
    7: "Security and Safety",
    8: "Tools and MCP"
  }
};

export interface UiStrings {
  pageTitle: string;
  sidebarSubtitle: string;
  practiceExam: string;
  mockExam: string;
  completedLabel: string;
  completedCount: (done: number, total: number) => string;
  weightCovered: (percent: number) => string;
  showChapters: string;
  hideChapters: string;
  searchPlaceholder: string;
  languageToggleLabel: string;
  domainShortPrefix: string;
  banner: {
    backendUnreachable: string;
    runHintPrefix: string;
    checking: string;
    configuredTitle: string;
    sourceLabel: string;
    redactedHintLabel: string;
    neverLeavesServer: string;
    notConfiguredTitle: string;
    notConfiguredBodyBeforeEnv: string;
    notConfiguredInRoot: string;
    notConfiguredOrDefine: string;
  };
  chapterLab: {
    loading: string;
    chapterBadge: (n: number) => string;
    domainBadge: (domainNum: number, domainName: string, weight: number) => string;
    folderBadge: (folder: string) => string;
    skillBadge: (skill: string) => string;
    keyTakeawaysHeading: string;
    examTrapsHeading: string;
    rightAnswerLabel: string;
    trapLabel: string;
    markdownPreviewHeading: string;
    frontmatterLabel: string;
    filesHeading: (count: number) => string;
    runnerHeading: string;
    promptPlaceholder: string;
    dryRunLabel: string;
    runningBtn: string;
    runDryRunBtn: string;
    runLiveBtn: string;
    streamBtn: string;
    errorLabel: string;
    streamOutputHeading: (count: number) => string;
    executedLiveBadge: string;
    executedDryRunBadge: string;
    metrics: {
      model: string;
      inputTokens: string;
      outputTokens: string;
      cacheRead: string;
      stopReason: string;
      latency: string;
      estimatedCost: string;
    };
    responseHeading: string;
    structuredDataSummary: string;
  };
}

export const UI_TEXT: Record<Language, UiStrings> = {
  es: {
    pageTitle: "ClaudeCert-Dev: laboratorio CCDV-F",
    sidebarSubtitle: "Laboratorio en C# para el examen CCDV-F",
    practiceExam: "Hacer el simulacro de examen",
    mockExam: "Examen de 53 preguntas (en inglés)",
    completedLabel: "Completado",
    completedCount: (done, total) => `${done} de ${total} capítulos completados`,
    weightCovered: (percent) => `Cubres el ${percent} % del peso del examen`,
    showChapters: "Ver capítulos",
    hideChapters: "Ocultar capítulos",
    searchPlaceholder: "Buscar capítulo, skill o concepto...",
    languageToggleLabel: "Seleccionar idioma",
    domainShortPrefix: "D",
    banner: {
      backendUnreachable: "Backend .NET no accesible aún:",
      runHintPrefix: "Ejecuta",
      checking: "Verificando estado seguro de la API Key en el backend .NET...",
      configuredTitle: "API Key de Anthropic configurada de forma segura",
      sourceLabel: "Origen:",
      redactedHintLabel: "Hint redactado:",
      neverLeavesServer: "La clave nunca sale del servidor .NET · Modelo por defecto:",
      notConfiguredTitle: "Sin API Key Live configurada (Modo Dry-Run activo):",
      notConfiguredBodyBeforeEnv: "Puedes probar los 25 capítulos sin gastar tokens. Para modo Live, guarda",
      notConfiguredInRoot: "en el archivo .env de la raíz (ignorado por Git), usa",
      notConfiguredOrDefine: "o define"
    },
    chapterLab: {
      loading: "Cargando capítulo...",
      chapterBadge: (n) => `Capítulo ${n}`,
      domainBadge: (domainNum, domainName, weight) => `Dominio ${domainNum}: ${domainName} (${weight}%)`,
      folderBadge: (folder) => `Carpeta: chapters/${folder}`,
      skillBadge: (skill) => `Skill ${skill}`,
      keyTakeawaysHeading: "Puntos clave para el examen",
      examTrapsHeading: "Trampas frecuentes",
      rightAnswerLabel: "Respuesta correcta",
      trapLabel: "Trampa",
      markdownPreviewHeading: "Vista Previa Markdown",
      frontmatterLabel: "Metadatos (YAML Frontmatter)",
      filesHeading: (count) => `Archivos del capítulo (${count})`,
      runnerHeading: "Ejecuta el ejemplo",
      promptPlaceholder: "Escribe el prompt para este capítulo...",
      dryRunLabel: "Modo Dry-Run (simulación offline sin API Key ni coste)",
      runningBtn: "Ejecutando...",
      runDryRunBtn: "Ejecutar Dry-Run",
      runLiveBtn: "Ejecutar Live con Anthropic SDK",
      streamBtn: "Probar Streaming SSE",
      errorLabel: "Error:",
      streamOutputHeading: (count) => `Salida Streaming SSE (${count} eventos)`,
      executedLiveBadge: "Ejecutado en vivo",
      executedDryRunBadge: "Simulado (dry-run)",
      metrics: {
        model: "Modelo",
        inputTokens: "Tokens Entrada",
        outputTokens: "Tokens Salida",
        cacheRead: "Cache Read",
        stopReason: "Stop Reason",
        latency: "Latencia",
        estimatedCost: "Coste Est. (USD)"
      },
      responseHeading: "Respuesta",
      structuredDataSummary: "Ver datos estructurados devueltos por el capítulo (JSON)"
    }
  },
  en: {
    pageTitle: "ClaudeCert-Dev: CCDV-F lab",
    sidebarSubtitle: "C# lab for the CCDV-F exam",
    practiceExam: "Take the practice exam",
    mockExam: "53-question mock exam",
    completedLabel: "Completed",
    completedCount: (done, total) => `${done} of ${total} chapters completed`,
    weightCovered: (percent) => `You have covered ${percent}% of the exam weight`,
    showChapters: "Show chapters",
    hideChapters: "Hide chapters",
    searchPlaceholder: "Search chapter, skill, or concept...",
    languageToggleLabel: "Select language",
    domainShortPrefix: "D",
    banner: {
      backendUnreachable: ".NET backend not reachable yet:",
      runHintPrefix: "Run",
      checking: "Checking secure API Key status on the .NET backend...",
      configuredTitle: "Anthropic API Key securely configured",
      sourceLabel: "Source:",
      redactedHintLabel: "Redacted hint:",
      neverLeavesServer: "The key never leaves the .NET server · Default model:",
      notConfiguredTitle: "No Live API Key configured (Dry-Run Mode active):",
      notConfiguredBodyBeforeEnv: "You can test all 25 chapters with zero token spend. For Live mode, set",
      notConfiguredInRoot: "in the root .env file (Git-ignored), run",
      notConfiguredOrDefine: "or set"
    },
    chapterLab: {
      loading: "Loading chapter...",
      chapterBadge: (n) => `Chapter ${n}`,
      domainBadge: (domainNum, domainName, weight) => `Domain ${domainNum}: ${domainName} (${weight}%)`,
      folderBadge: (folder) => `Folder: chapters/${folder}`,
      skillBadge: (skill) => `Skill ${skill}`,
      keyTakeawaysHeading: "Key points for the exam",
      examTrapsHeading: "Common traps",
      rightAnswerLabel: "Right answer",
      trapLabel: "Trap",
      markdownPreviewHeading: "Markdown Preview",
      frontmatterLabel: "Metadata (YAML Frontmatter)",
      filesHeading: (count) => `Chapter files (${count})`,
      runnerHeading: "Run the example",
      promptPlaceholder: "Enter a prompt for this chapter...",
      dryRunLabel: "Dry-Run Mode (offline simulation with no API Key or cost)",
      runningBtn: "Running...",
      runDryRunBtn: "Run Dry-Run",
      runLiveBtn: "Run Live with Anthropic SDK",
      streamBtn: "Test SSE Streaming",
      errorLabel: "Error:",
      streamOutputHeading: (count) => `SSE Streaming Output (${count} events)`,
      executedLiveBadge: "Ran live",
      executedDryRunBadge: "Simulated (dry-run)",
      metrics: {
        model: "Model",
        inputTokens: "Input Tokens",
        outputTokens: "Output Tokens",
        cacheRead: "Cache Read",
        stopReason: "Stop Reason",
        latency: "Latency",
        estimatedCost: "Est. Cost (USD)"
      },
      responseHeading: "Response",
      structuredDataSummary: "Inspect structured data returned by the chapter (JSON)"
    }
  }
};
