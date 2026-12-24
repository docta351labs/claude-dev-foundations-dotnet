import type { ExamQuestion } from "./types";

// D1 · Agents and Workflows (17%) — 12 questions
export const DOMAIN_1: ExamQuestion[] = [
  {
    id: "d1-01",
    chapter: 12,
    correct: 1,
    es: {
      stem: "Un equipo de finanzas procesa cada factura con los mismos cuatro pasos y en el mismo orden: extraer campos, validar el proveedor, asignar la cuenta contable y redactar el asiento. Una persona lo hacía así desde hace años. ¿Qué arquitectura conviene?",
      options: [
        "Una cadena de prompts (prompt chaining) cuyo orden controla el código",
        "Un agente autónomo con cuatro herramientas que decide el siguiente paso",
        "Un orquestador que reparte los cuatro pasos entre workers en paralelo",
        "Un bucle evaluator-optimizer que repite los pasos hasta converger"
      ],
      why: "El test de enumeración se cumple: la secuencia puede escribirse antes de ver la factura, así que el código debe controlar el flujo. Un agente gastaría llamadas en decidir un orden ya conocido, y paralelizar pasos dependientes no aporta nada."
    },
    en: {
      stem: "A finance team processes every invoice with the same four steps in the same order: extract fields, validate the vendor, assign the ledger account, and draft the entry. A person has done it this way for years. Which architecture fits best?",
      options: [
        "A prompt chain whose step order is controlled by code",
        "An autonomous agent with four tools that decides each next step",
        "An orchestrator that spreads the four steps across parallel workers",
        "An evaluator-optimizer loop that repeats the steps until it converges"
      ],
      why: "It passes the enumeration test: the sequence can be written before seeing the invoice, so code should own the flow. An agent would spend calls deciding an order that is already known, and parallelising dependent steps gains nothing."
    }
  },
  {
    id: "d1-02",
    chapter: 12,
    correct: 1,
    es: {
      stem: "En una aplicación de soporte, el 90 % de los tickets sigue una ruta fija y el 10 % restante requiere una investigación cuyo siguiente paso depende de lo que se vaya encontrando. ¿Qué diseño es el más adecuado?",
      options: [
        "Secuencia fija en código, con un paso agéntico acotado solo en las excepciones",
        "Un agente único para todos los tickets, de modo que haya un solo patrón que mantener",
        "Una cadena fija para todos los tickets, ampliada con más pasos para cubrir las excepciones",
        "Un sistema multiagente en el que cada ticket se investiga desde varios ángulos a la vez"
      ],
      why: "El test de enumeración se aplica por ruta, no por producto. La mayoría enumerable va en código y solo la bifurcación impredecible necesita un agente con techos. Imponer un único patrón encarece el 90 % o deja sin resolver el 10 %."
    },
    en: {
      stem: "In a support application, 90% of tickets follow a fixed path and the other 10% need an investigation where each next step depends on what was just found. Which design is most appropriate?",
      options: [
        "A fixed sequence in code, with a bounded agentic step only for the exceptions",
        "A single agent for every ticket, so there is only one pattern to maintain",
        "A fixed chain for every ticket, extended with more steps to cover the exceptions",
        "A multi-agent system in which each ticket is investigated from several angles at once"
      ],
      why: "The enumeration test applies per route, not per product. The enumerable majority belongs in code and only the unpredictable branch needs a bounded agent. Imposing one pattern either makes the 90% more expensive or leaves the 10% unsolved."
    }
  },
  {
    id: "d1-03",
    chapter: 12,
    correct: 1,
    es: {
      stem: "Varios subagentes revisan módulos distintos de un repositorio. El informe de síntesis contiene hallazgos correctos, pero muchos aparecen atribuidos al archivo equivocado. ¿Cuál es la mejor corrección?",
      options: [
        "Exigir que cada subagente registre path, símbolo, líneas y fragmento donde observó el hallazgo",
        "Pasar a la síntesis las transcripciones completas para que disponga de todo el contexto original",
        "Pedir en el prompt de síntesis que deduzca el archivo a partir de la descripción de cada hallazgo",
        "Usar un modelo más capaz en la etapa de síntesis para que atribuya mejor cada hallazgo"
      ],
      why: "La evidencia se registra de forma estructurada en el punto de observación, que es el único que la conoce con certeza. Reconstruirla después, con más contexto o con un modelo mayor, sigue siendo adivinar."
    },
    en: {
      stem: "Several subagents review different modules of a repository. The synthesis report contains correct findings, but many are attributed to the wrong file. What is the best fix?",
      options: [
        "Require each subagent to record the path, symbol, lines, and snippet where it saw the finding",
        "Pass the full transcripts to the synthesis step so that it has all of the original context",
        "Tell the synthesis prompt to infer the file from the description of each finding",
        "Use a more capable model in the synthesis step so that it attributes findings better"
      ],
      why: "Evidence must be recorded in structured form at the point of observation, the only place that knows it for certain. Reconstructing it later, with more context or a larger model, is still guessing."
    }
  },
  {
    id: "d1-04",
    chapter: 12,
    correct: 2,
    es: {
      stem: "Un arquitecto propone sustituir un agente único por un sistema multiagente, que consume alrededor de 15 veces los tokens de un chat. ¿Qué dos condiciones, juntas, justificarían ese costo?",
      options: [
        "Las líneas de exploración son independientes entre sí y pueden avanzar en paralelo",
        "El material que hay que explorar no cabe en una sola ventana de contexto",
        "Cada paso necesita el resultado del paso anterior y se quiere bajar la latencia",
        "El orden de los pasos es fijo y se conoce antes de recibir la entrada",
        "El equipo quiere que los subagentes compartan automáticamente el historial del padre"
      ],
      why: "El multiagente solo se amortiza en exploración paralela genuinamente independiente que además supera una ventana. En una cadena dependiente multiplica el costo sin bajar la latencia, y un subagente arranca vacío: no hereda el historial del padre."
    },
    en: {
      stem: "An architect proposes replacing a single agent with a multi-agent system, which uses roughly 15 times the tokens of a chat. Which two conditions, together, would justify that cost?",
      options: [
        "The lines of exploration are independent and can progress in parallel",
        "The material to explore does not fit in a single context window",
        "Each step needs the result of the previous one and latency must come down",
        "The order of the steps is fixed and known before the input arrives",
        "The team wants subagents to share the parent's history automatically"
      ],
      why: "Multi-agent only pays off for genuinely independent parallel exploration that also exceeds one window. On a dependent chain it multiplies cost without reducing latency, and a subagent starts empty: it does not inherit the parent's history."
    }
  },
  {
    id: "d1-05",
    chapter: 12,
    correct: 1,
    es: {
      stem: "Una aplicación genera descripciones de producto. Existe una rúbrica escrita con criterios claros y se ha medido que una segunda pasada con comentarios concretos mejora la puntuación de forma consistente. ¿Qué patrón de workflow encaja?",
      options: [
        "Evaluator-optimizer",
        "Routing",
        "Orchestrator-workers",
        "Parallelisation por votación"
      ],
      why: "Evaluator-optimizer exige justo esas dos condiciones: criterios escritos y mejora medible al iterar. Routing clasifica entre categorías conocidas, orchestrator-workers descompone subtareas que dependen de la entrada, y la votación agrega intentos independientes sin comentarios."
    },
    en: {
      stem: "An application generates product descriptions. There is a written rubric with clear criteria, and measurements show that a second pass with specific feedback consistently improves the score. Which workflow pattern fits?",
      options: [
        "Evaluator-optimizer",
        "Routing",
        "Orchestrator-workers",
        "Parallelisation by voting"
      ],
      why: "Evaluator-optimizer needs exactly those two conditions: written criteria and measurable improvement from iterating. Routing sorts into known categories, orchestrator-workers decomposes input-dependent subtasks, and voting aggregates independent attempts without feedback."
    }
  },
  {
    id: "d1-06",
    chapter: 13,
    correct: 1,
    es: {
      stem: "Un hospital exige Zero Data Retention y cobertura HIPAA para un agente que lee historias clínicas. Un ingeniero sugiere Managed Agents porque reduce el código propio. ¿Qué respuesta es la correcta?",
      options: [
        "Descartarlo: guarda sesiones con estado y no está cubierto por ZDR ni por el BAA de HIPAA",
        "Hacer un piloto con Managed Agents y migrar a una opción conforme antes de la auditoría",
        "Usarlo con un sandbox autoalojado, porque así la orquestación también queda fuera de Anthropic",
        "Aceptarlo si se redactan los identificadores del paciente en el prompt de sistema"
      ],
      why: "La retención y HIPAA son filtros binarios: eliminan la opción antes de comparar comodidad. Con sandbox autoalojado, la orquestación sigue en Anthropic. Un piloto con datos reales ya sería un incumplimiento."
    },
    en: {
      stem: "A hospital requires Zero Data Retention and HIPAA coverage for an agent that reads medical records. An engineer suggests Managed Agents because it reduces custom code. What is the correct response?",
      options: [
        "Rule it out: it stores stateful sessions and is not covered by ZDR or the HIPAA BAA",
        "Pilot on Managed Agents and migrate to a compliant option before the audit",
        "Use it with a self-hosted sandbox, since that also moves orchestration out of Anthropic",
        "Accept it if patient identifiers are redacted in the system prompt"
      ],
      why: "Retention and HIPAA are binary filters: they remove the option before convenience is compared. With a self-hosted sandbox, orchestration still runs at Anthropic. A pilot with real data would already be a breach."
    }
  },
  {
    id: "d1-07",
    chapter: 13,
    correct: 1,
    es: {
      stem: "Un agente de operaciones nunca debe ejecutar la herramienta `restart_service` en producción. ¿Dónde se impone esa regla?",
      options: [
        "En un hook PreToolUse que devuelve deny antes de la ejecución",
        "En un hook PostToolUse que revierte el reinicio si se produce",
        "En el prompt de sistema, con la prohibición escrita al principio",
        "En la descripción de la herramienta, indicando que es peligrosa"
      ],
      why: "Solo PreToolUse actúa antes del efecto y sin depender de la cooperación del modelo. PostToolUse llega cuando el servicio ya se ha reiniciado; el prompt y la descripción son orientación probabilística."
    },
    en: {
      stem: "An operations agent must never run the `restart_service` tool in production. Where should that rule be enforced?",
      options: [
        "In a PreToolUse hook that returns deny before execution",
        "In a PostToolUse hook that rolls the restart back if it happens",
        "In the system prompt, with the prohibition stated at the top",
        "In the tool description, stating that the tool is dangerous"
      ],
      why: "Only PreToolUse acts before the effect and without depending on the model's cooperation. PostToolUse runs once the service has already restarted; the prompt and the description are probabilistic guidance."
    }
  },
  {
    id: "d1-08",
    chapter: 13,
    correct: 2,
    es: {
      stem: "Un bucle agéntico en producción quedó girando toda una noche repitiendo llamadas a herramientas y generó una factura inesperada. ¿Qué dos acciones corrigen el problema de raíz?",
      options: [
        "Fijar topes explícitos de turnos y de gasto (MaxTurns y MaxBudgetUsd)",
        "Ramificar según el subtype del resultado para tratar los cortes por tope como fallos",
        "Reducir max_tokens para que cada respuesta del modelo sea más corta",
        "Añadir al prompt la instrucción de terminar cuando la tarea esté completa",
        "Registrar el costo solo en los resultados success, que son los que se facturan"
      ],
      why: "Un bucle sin condición de salida no se detiene solo: hacen falta topes en código y distinguir error_max_turns o error_max_budget_usd de success. max_tokens solo trunca cada respuesta, el prompt no garantiza la parada y el costo llega en todos los subtypes, también en los fallos."
    },
    en: {
      stem: "An agentic loop in production spun all night repeating tool calls and produced an unexpected bill. Which two actions fix the root problem?",
      options: [
        "Set explicit turn and spend ceilings (MaxTurns and MaxBudgetUsd)",
        "Branch on the result subtype so that ceiling stops are handled as failures",
        "Lower max_tokens so that each model response is shorter",
        "Add an instruction to the prompt to finish once the task is complete",
        "Record cost only on success results, since those are the ones billed"
      ],
      why: "A loop with no exit condition does not stop by itself: you need ceilings in code and must tell error_max_turns or error_max_budget_usd apart from success. max_tokens only truncates each response, a prompt does not guarantee stopping, and cost arrives on every subtype, failures included."
    }
  },
  {
    id: "d1-09",
    chapter: 13,
    correct: 1,
    es: {
      stem: "Un agente lanza subagentes que usan modelos distintos. El panel de costos lee el campo `usage` del bucle principal y muestra mucho menos que la factura. ¿Qué hay que cambiar?",
      options: [
        "Leer el desglose por modelo (modelUsage), que abarca todo el árbol de agentes",
        "Multiplicar el uso del bucle principal por el número de subagentes lanzados",
        "Contar los tokens de los mensajes finales que los subagentes devuelven al padre",
        "Usar el mismo modelo en todos los subagentes para que las tarifas coincidan"
      ],
      why: "El campo usage del bucle principal no incluye a los subagentes; modelUsage recoge el consumo de todo el árbol por modelo. El mensaje final es solo una fracción de lo que consumió cada hijo."
    },
    en: {
      stem: "An agent launches subagents that use different models. The cost dashboard reads the main loop's `usage` field and shows far less than the invoice. What should change?",
      options: [
        "Read the per-model breakdown (modelUsage), which covers the whole agent tree",
        "Multiply the main loop's usage by the number of subagents launched",
        "Count the tokens of the final messages that subagents return to the parent",
        "Use the same model for every subagent so that the rates line up"
      ],
      why: "The main loop's usage field does not include subagents; modelUsage captures consumption across the whole tree by model. The final message is only a fraction of what each child consumed."
    }
  },
  {
    id: "d1-10",
    chapter: 15,
    correct: 1,
    es: {
      stem: "¿Cuál de estos enunciados es un requisito comprobable para un clasificador de mensajes?",
      options: [
        "Menos de un 0,1 % de falsos positivos sobre un conjunto de 10 000 mensajes",
        "El clasificador debe ser preciso, seguro y agradable para el usuario final",
        "El sistema debe usar el modelo más capaz que haya disponible en cada momento",
        "Las respuestas deben ser rápidas incluso en los momentos de mayor demanda"
      ],
      why: "Un requisito admite una observación que demuestre que ha fallado. El primero tiene métrica, umbral y muestra. «Preciso», «rápido» o «el más capaz» son preferencias: nadie puede suspenderlas."
    },
    en: {
      stem: "Which of these statements is a testable requirement for a message classifier?",
      options: [
        "Fewer than 0.1% false positives on a set of 10,000 messages",
        "The classifier must be accurate, safe, and pleasant for the end user",
        "The system must use the most capable model available at any given time",
        "Responses must be fast, even at times of highest demand"
      ],
      why: "A requirement allows an observation that would prove it failed. The first has a metric, a threshold, and a sample. \"Accurate\", \"fast\", and \"most capable\" are preferences: nothing can fail them."
    }
  },
  {
    id: "d1-11",
    chapter: 15,
    correct: 2,
    es: {
      stem: "Se pide añadir una caché al módulo de autorización de una plataforma multi-tenant para reducir la latencia. El ticket no menciona nada más. ¿Qué dos acciones corresponden antes de diseñar?",
      options: [
        "Averiguar las reglas de aislamiento entre tenants y de invalidación que la caché debe respetar",
        "Identificar qué exigencias de auditoría existen y quién es responsable de cada una",
        "Publicar la caché detrás de un feature flag y retirarla si algún cliente informa de un error",
        "Elegir ya la tecnología de caché con menor latencia y revisar las restricciones en el code review",
        "Pedir a Claude que infiera las restricciones a partir del código y continuar con el diseño"
      ],
      why: "Las restricciones permanentes del entorno no aparecen en el ticket, pero deciden el diseño, y se obtienen preguntando. Un fallo de aislamiento entre tenants es silencioso y raro, así que un feature flag no lo detecta a tiempo."
    },
    en: {
      stem: "You are asked to add a cache to the authorization module of a multi-tenant platform to reduce latency. The ticket mentions nothing else. Which two actions come before designing?",
      options: [
        "Find out the tenant isolation and invalidation rules that the cache must respect",
        "Identify which audit obligations exist and who owns each of them",
        "Ship the cache behind a feature flag and remove it if a customer reports an error",
        "Pick the lowest-latency cache technology now and review constraints in code review",
        "Ask Claude to infer the constraints from the code and carry on with the design"
      ],
      why: "Standing constraints do not appear in the ticket yet decide the design, and you get them by asking. A tenant isolation failure is silent and rare, so a feature flag will not catch it in time."
    }
  },
  {
    id: "d1-12",
    chapter: 15,
    correct: 2,
    es: {
      stem: "Un cliente exige por contrato que la inferencia se ejecute en Estados Unidos. ¿Qué dos afirmaciones son correctas al planificar el despliegue en la API de Anthropic?",
      options: [
        "`inference_geo` controla dónde corre la inferencia y se ajusta aparte de la geografía del workspace",
        "La exigencia descarta las opciones no conformes antes de comparar costo o latencia",
        "La geografía del workspace puede cambiarse después si el cliente modifica el contrato",
        "Elegir un workspace en Estados Unidos obliga a que toda la inferencia se ejecute allí",
        "La residencia puede ponderarse frente a la latencia si la diferencia de velocidad es grande"
      ],
      why: "Son dos ajustes independientes: dónde corre la inferencia (inference_geo) y dónde está el workspace, que queda fijo al crearse. La residencia es un filtro binario de admisibilidad, no una variable que se pondera."
    },
    en: {
      stem: "A customer contract requires inference to run in the United States. Which two statements are correct when planning the deployment on the Anthropic API?",
      options: [
        "`inference_geo` controls where inference runs and is set separately from workspace geography",
        "The requirement removes non-compliant options before cost or latency is compared",
        "Workspace geography can be changed later if the customer amends the contract",
        "Choosing a US workspace forces all inference to run in the United States",
        "Residency can be weighed against latency if the speed difference is large enough"
      ],
      why: "They are two independent settings: where inference runs (inference_geo) and where the workspace lives, which is fixed at creation. Residency is a binary admissibility filter, not a variable to trade off."
    }
  }
];
