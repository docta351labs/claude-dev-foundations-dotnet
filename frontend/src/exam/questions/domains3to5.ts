import type { ExamQuestion } from "./types";

// D3 · Claude Code (8%) — 6 questions
export const DOMAIN_3: ExamQuestion[] = [
  {
    id: "d3-01",
    chapter: 14,
    correct: 1,
    es: {
      stem: "Un equipo quiere que ciertas reglas de permisos se apliquen igual en la terminal de cada desarrollador y en las sesiones web/cloud de Claude Code. ¿Dónde deben definirse?",
      options: [
        "En .claude/settings.json, versionado en el repositorio",
        "En ~/.claude/settings.json de cada desarrollador",
        "En .claude/settings.local.json de cada copia de trabajo",
        "En variables de entorno del perfil de cada terminal"
      ],
      why: "Una sesión cloud solo ve lo que está commiteado en el repositorio. El archivo de usuario, el local y las variables de entorno viven en la máquina del desarrollador y no viajan."
    },
    en: {
      stem: "A team wants certain permission rules to apply equally in every developer's terminal and in Claude Code web/cloud sessions. Where should they be defined?",
      options: [
        "In .claude/settings.json, committed to the repository",
        "In each developer's ~/.claude/settings.json",
        "In .claude/settings.local.json in each working copy",
        "In environment variables in each terminal profile"
      ],
      why: "A cloud session only sees what is committed to the repository. The user file, the local file, and environment variables live on the developer's machine and do not travel."
    }
  },
  {
    id: "d3-02",
    chapter: 14,
    correct: 2,
    es: {
      stem: "Un job de CI ejecuta `claude -p` sin nadie delante y otro programa consume el resultado. ¿Qué dos elecciones son las adecuadas?",
      options: [
        "Usar --output-format json junto con --json-schema para fijar el contrato",
        "Usar el modo dontAsk, que deniega todo lo que no esté preaprobado",
        "Usar el modo default, para que Claude pida confirmación ante cada edición",
        "Pedir JSON en el prompt y extraerlo del Markdown con expresiones regulares",
        "Usar bypassPermissions en el runner compartido para que nada se bloquee"
      ],
      why: "Sin una persona delante, el contrato debe ser estricto y lo no preaprobado, denegado. El modo default esperaría una confirmación que no llega, y bypassPermissions se reserva a contenedores aislados."
    },
    en: {
      stem: "A CI job runs `claude -p` with nobody watching, and another program consumes the result. Which two choices are appropriate?",
      options: [
        "Use --output-format json together with --json-schema to fix the contract",
        "Use dontAsk mode, which denies anything not pre-approved",
        "Use default mode, so that Claude asks for confirmation before each edit",
        "Ask for JSON in the prompt and extract it from Markdown with regular expressions",
        "Use bypassPermissions on the shared runner so that nothing gets blocked"
      ],
      why: "With nobody present, the contract must be strict and anything not pre-approved must be denied. Default mode would wait for a confirmation that never comes, and bypassPermissions is reserved for isolated containers."
    }
  },
  {
    id: "d3-03",
    chapter: 14,
    correct: 1,
    es: {
      stem: "El settings.json del proyecto incluye `Bash(git push *)` en deny. Un desarrollador añade la misma regla en allow en su settings.local.json, que tiene mayor precedencia. ¿Qué sucede al intentar un git push?",
      options: [
        "Se deniega, porque deny gana en cualquier nivel",
        "Se permite, porque el archivo local tiene más precedencia",
        "Se pide confirmación, porque las dos reglas se contradicen",
        "Se permite solo si la sesión está en modo bypassPermissions"
      ],
      why: "Las listas de permisos se fusionan entre niveles y deny siempre prevalece sobre allow, incluso en bypassPermissions. La precedencia entre archivos no crea excepciones a un deny."
    },
    en: {
      stem: "The project settings.json has `Bash(git push *)` in deny. A developer adds the same rule to allow in their settings.local.json, which has higher precedence. What happens on a git push?",
      options: [
        "It is denied, because deny wins at any level",
        "It is allowed, because the local file has higher precedence",
        "It asks for confirmation, because the two rules conflict",
        "It is allowed only if the session is in bypassPermissions mode"
      ],
      why: "Permission lists are merged across levels and deny always beats allow, even in bypassPermissions. File precedence does not carve out exceptions to a deny."
    }
  },
  {
    id: "d3-04",
    chapter: 24,
    correct: 1,
    es: {
      stem: "Para impedir que una skill use Bash, su autor escribe `allowed-tools: Read, Grep` en el frontmatter. En las pruebas, la skill sigue ejecutando Bash. ¿Por qué?",
      options: [
        "allowed-tools preaprueba herramientas, pero no restringe las demás",
        "allowed-tools solo surte efecto cuando la skill va dentro de un plugin",
        "allowed-tools exige patrones entre paréntesis para cada herramienta",
        "allowed-tools solo se aplica a los subagentes que lance la skill"
      ],
      why: "allowed-tools evita la petición de permiso durante un turno, pero no es una lista blanca. Para prohibir hay que usar disallowed-tools o una regla deny."
    },
    en: {
      stem: "To stop a skill from using Bash, its author writes `allowed-tools: Read, Grep` in the frontmatter. In testing, the skill still runs Bash. Why?",
      options: [
        "allowed-tools pre-approves tools but does not restrict the others",
        "allowed-tools only takes effect when the skill ships inside a plugin",
        "allowed-tools requires a parenthesized pattern for each tool",
        "allowed-tools only applies to subagents launched by the skill"
      ],
      why: "allowed-tools skips the permission prompt for one turn, but it is not a whitelist. To prohibit a tool, use disallowed-tools or a deny rule."
    }
  },
  {
    id: "d3-05",
    chapter: 24,
    correct: 1,
    es: {
      stem: "Una skill `deploy-prod` tiene efectos secundarios importantes. Solo debe ejecutarse cuando una persona la invoque de forma explícita. ¿Qué configuración corresponde?",
      options: [
        "disable-model-invocation: true",
        "user-invocable: false",
        "context: fork",
        "allowed-tools: Bash"
      ],
      why: "disable-model-invocation retira la skill del contexto del modelo y deja solo la invocación humana. user-invocable: false hace lo contrario: la oculta del menú del usuario y la mantiene disponible para el modelo."
    },
    en: {
      stem: "A `deploy-prod` skill has significant side effects. It must run only when a person invokes it explicitly. Which setting is appropriate?",
      options: [
        "disable-model-invocation: true",
        "user-invocable: false",
        "context: fork",
        "allowed-tools: Bash"
      ],
      why: "disable-model-invocation removes the skill from the model's context and leaves only human invocation. user-invocable: false does the opposite: it hides it from the user's menu and keeps it available to the model."
    }
  },
  {
    id: "d3-06",
    chapter: 24,
    correct: 2,
    es: {
      stem: "Vas a publicar en claude.ai una skill que funciona en Claude Code. Su frontmatter contiene name, description, license, `context: fork` y `disable-model-invocation: true`. ¿Qué dos afirmaciones son correctas?",
      options: [
        "Hay que quitar context y disable-model-invocation, que no son claves portables",
        "Si no se quitan esas claves, el empaquetado portable falla con un error",
        "claude.ai ignora sin más las claves que no reconoce, así que no hay que tocar nada",
        "También hay que quitar license, porque solo se aceptan name y description",
        "Basta con mover las claves exclusivas de Claude Code al final del frontmatter"
      ],
      why: "El empaquetado portable solo acepta seis claves: name, description, license, compatibility, metadata y allowed-tools. Las demás provocan un error, no se ignoran."
    },
    en: {
      stem: "You are about to publish to claude.ai a skill that works in Claude Code. Its frontmatter has name, description, license, `context: fork`, and `disable-model-invocation: true`. Which two statements are correct?",
      options: [
        "context and disable-model-invocation must be removed; they are not portable keys",
        "If those keys are left in, portable packaging fails with an error",
        "claude.ai simply ignores keys it does not recognize, so nothing needs changing",
        "license must be removed too, because only name and description are accepted",
        "It is enough to move the Claude Code-only keys to the end of the frontmatter"
      ],
      why: "Portable packaging accepts only six keys: name, description, license, compatibility, metadata, and allowed-tools. Any others cause an error; they are not ignored."
    }
  }
];

// D4 · Evaluation, Testing, and Debugging (10%) — 7 questions
export const DOMAIN_4: ExamQuestion[] = [
  {
    id: "d4-01",
    chapter: 19,
    correct: 1,
    es: {
      stem: "Una función que extrae datos empieza a fallar y el equipo propone reescribir el prompt. ¿Cuál debe ser el primer paso del diagnóstico?",
      options: [
        "Leer en la traza la entrada y la salida crudas del modelo",
        "Cambiar a un modelo más capaz y comprobar si el fallo persiste",
        "Añadir más ejemplos al prompt y volver a ejecutar la suite",
        "Bajar la temperature para que el fallo sea reproducible"
      ],
      why: "Primero se aísla el origen: la traza indica si el modelo recibió lo correcto y si su salida ya era errónea, o si falló el código de alrededor. Cambiar prompt o modelo antes de eso es adivinar."
    },
    en: {
      stem: "A data extraction feature starts failing and the team proposes rewriting the prompt. What should the first diagnostic step be?",
      options: [
        "Read the model's raw input and raw output in the trace",
        "Switch to a more capable model and see if the failure persists",
        "Add more examples to the prompt and rerun the suite",
        "Lower the temperature so that the failure is reproducible"
      ],
      why: "First isolate the origin: the trace shows whether the model received the right input and whether its output was already wrong, or whether the surrounding code failed. Changing the prompt or model before that is guessing."
    }
  },
  {
    id: "d4-02",
    chapter: 19,
    correct: 1,
    es: {
      stem: "La traza muestra que Claude devolvió el objeto JSON correcto envuelto en un bloque de código Markdown, y que el parser falló al leerlo. ¿Cómo se clasifica y se corrige?",
      options: [
        "Deriva de formato: usar salida estructurada con OutputConfig.Format",
        "Alucinación: añadir documentos de referencia y exigir citas",
        "Pérdida de contexto: compactar el historial antes de la llamada",
        "Under-acting: forzar la herramienta adecuada con tool_choice"
      ],
      why: "Los datos eran correctos y solo cambió la envoltura: es format drift, un fallo en la costura entre salida y parser. La salida estructurada fija la forma; las demás opciones curan fallos distintos."
    },
    en: {
      stem: "The trace shows that Claude returned the correct JSON object wrapped in a Markdown code block, and the parser failed to read it. How is this classified and fixed?",
      options: [
        "Format drift: use structured output with OutputConfig.Format",
        "Hallucination: add reference documents and require citations",
        "Context loss: compact the history before the call",
        "Under-acting: force the right tool with tool_choice"
      ],
      why: "The data was correct and only the wrapping changed: this is format drift, a failure at the seam between output and parser. Structured output fixes the shape; the other options cure different failures."
    }
  },
  {
    id: "d4-03",
    chapter: 19,
    correct: 2,
    es: {
      stem: "Un LLM-as-judge da un 92 % de media global y el equipo quiere lanzar. Al revisar a mano se ve que fallan todos los casos de seguridad. ¿Qué dos cambios necesita la evaluación?",
      options: [
        "Reglas auto-fail deterministas para los casos críticos",
        "Resultados desglosados por categoría además de la media",
        "Un umbral global más alto, por ejemplo del 95 %",
        "Una segunda ejecución del juez para promediar ambas notas",
        "Menos casos de seguridad, para que no distorsionen la media"
      ],
      why: "La media oculta un fallo total en una categoría pequeña. El desglose lo hace visible y el auto-fail impide aprobar pese a él. Un umbral global más alto sigue siendo una media."
    },
    en: {
      stem: "An LLM-as-judge gives a 92% overall average and the team wants to launch. A manual review shows that every safety case fails. Which two changes does the evaluation need?",
      options: [
        "Deterministic auto-fail rules for critical cases",
        "Results broken down by category in addition to the average",
        "A higher overall threshold, for example 95%",
        "A second judge run so that both scores can be averaged",
        "Fewer safety cases, so that they do not distort the average"
      ],
      why: "The average hides a total failure in a small category. The breakdown makes it visible and the auto-fail stops a launch despite it. A higher overall threshold is still an average."
    }
  },
  {
    id: "d4-04",
    chapter: 19,
    correct: 1,
    es: {
      stem: "Antes de confiar en un LLM-as-judge para bloquear despliegues, ¿qué hay que hacer para saber si sus puntuaciones son válidas?",
      options: [
        "Calibrarlo contra un conjunto de casos etiquetados por personas",
        "Pedirle que añada a cada nota su propio nivel de confianza",
        "Comprobar que repite la misma nota al evaluar el mismo caso",
        "Usar como juez el mismo modelo que genera las respuestas"
      ],
      why: "La validez se mide contra una referencia externa: las etiquetas humanas. Un juez puede ser consistente y estar equivocado, y su confianza declarada falla donde falla la propia nota."
    },
    en: {
      stem: "Before trusting an LLM-as-judge to block deployments, what must be done to know whether its scores are valid?",
      options: [
        "Calibrate it against a set of cases labelled by people",
        "Ask it to add its own confidence level to each score",
        "Check that it repeats the same score for the same case",
        "Use the same model that generates the answers as the judge"
      ],
      why: "Validity is measured against an external reference: human labels. A judge can be consistent and wrong, and its self-reported confidence fails where the score itself fails."
    }
  },
  {
    id: "d4-05",
    chapter: 19,
    correct: 1,
    es: {
      stem: "Un asistente tiene acceso a `get_order_status`, pero a menudo contesta «no puedo consultar pedidos» sin llamar a la herramienta. No hay errores y `stop_reason` es `end_turn`. ¿Qué modo de fallo es?",
      options: ["Under-acting", "Refusal", "Hallucination", "Format drift"],
      why: "Under-acting es no usar una herramienta necesaria y disponible. No es un refusal, porque stop_reason sería refusal, ni una alucinación, porque no inventa datos del pedido."
    },
    en: {
      stem: "An assistant has access to `get_order_status` but often answers \"I can't look up orders\" without calling the tool. There are no errors and `stop_reason` is `end_turn`. Which failure mode is this?",
      options: ["Under-acting", "Refusal", "Hallucination", "Format drift"],
      why: "Under-acting means not using a needed, available tool. It is not a refusal, because stop_reason would be refusal, nor a hallucination, because it does not invent order data."
    }
  },
  {
    id: "d4-06",
    chapter: 19,
    correct: 1,
    es: {
      stem: "Con el mismo presupuesto, un equipo puede montar una suite de 500 casos con corrección automática o una de 20 casos puntuados a mano con mucho detalle. El objetivo es detectar regresiones entre versiones del prompt. ¿Cuál conviene?",
      options: [
        "La de 500 casos, porque el volumen permite ver regresiones reales",
        "La de 20 casos, porque la puntuación humana elimina el ruido",
        "La de 20 casos, repetida varias veces para ganar volumen",
        "Ninguna, porque las regresiones solo se ven en producción"
      ],
      why: "Para detectar regresiones pesa más la cobertura amplia que el detalle por caso. Repetir los mismos 20 casos no añade cobertura. La corrección humana sigue siendo útil para calibrar, no como única suite."
    },
    en: {
      stem: "For the same budget, a team can build a suite of 500 automatically graded cases or one of 20 cases hand-scored in great detail. The goal is to detect regressions between prompt versions. Which is preferable?",
      options: [
        "The 500-case suite, because volume reveals real regressions",
        "The 20-case suite, because human scoring removes the noise",
        "The 20-case suite, repeated several times to gain volume",
        "Neither, because regressions are only visible in production"
      ],
      why: "For regression detection, broad coverage matters more than per-case detail. Repeating the same 20 cases adds no coverage. Human grading is still useful for calibration, not as the only suite."
    }
  },
  {
    id: "d4-07",
    chapter: 19,
    correct: 2,
    es: {
      stem: "Un equipo define el criterio de éxito de un resumidor como «los resúmenes deben ser buenos». ¿Qué dos reformulaciones cumplen el enfoque SMART?",
      options: [
        "Al menos el 95 % de 400 resúmenes incluye todos los importes del original",
        "Como máximo el 2 % de 400 resúmenes supera las 120 palabras",
        "Los resúmenes deben resultar claros y profesionales para cualquier lector",
        "El modelo debe esforzarse al máximo por no omitir información relevante",
        "La calidad debe mejorar de forma continua a lo largo del trimestre"
      ],
      why: "Las dos primeras fijan una propiedad observable, un umbral y una muestra. El resto no define qué observación demostraría que se ha fallado."
    },
    en: {
      stem: "A team defines the success criterion for a summarizer as \"summaries must be good\". Which two rewrites follow the SMART approach?",
      options: [
        "At least 95% of 400 summaries include every amount in the original",
        "At most 2% of 400 summaries exceed 120 words",
        "Summaries must feel clear and professional to any reader",
        "The model must try as hard as possible not to omit relevant information",
        "Quality must improve continuously over the quarter"
      ],
      why: "The first two set an observable property, a threshold, and a sample. The rest do not define what observation would show failure."
    }
  }
];

// D5 · Model Selection and Optimization (12%) — 8 questions
export const DOMAIN_5: ExamQuestion[] = [
  {
    id: "d5-01",
    chapter: 1,
    correct: 1,
    es: {
      stem: "Un tester abre un bug: dos peticiones idénticas con `temperature = 0` devolvieron textos con distinta redacción. ¿Cuál es la respuesta adecuada?",
      options: [
        "Es propio del muestreo; la aplicación debe validar y reintentar si falla el contrato",
        "Es un bug del cliente; con temperature 0 la salida debe ser idéntica byte a byte",
        "Es un problema del balanceador, que envía las peticiones a modelos distintos",
        "Es falta de contexto; ampliar la ventana hará que las respuestas coincidan"
      ],
      why: "La generación es no determinista incluso con temperature 0. No es un defecto que se arregle en la petición: la aplicación lo absorbe validando el contrato, no la redacción exacta."
    },
    en: {
      stem: "A tester files a bug: two identical requests with `temperature = 0` returned differently worded text. What is the appropriate response?",
      options: [
        "It is inherent to sampling; the application should validate and retry if the contract fails",
        "It is a client bug; at temperature 0 the output must be identical byte for byte",
        "It is a load balancer problem that sends the requests to different models",
        "It is a lack of context; a larger window will make the responses match"
      ],
      why: "Generation is non-deterministic even at temperature 0. It is not a defect to fix in the request: the application absorbs it by validating the contract, not the exact wording."
    }
  },
  {
    id: "d5-02",
    chapter: 1,
    correct: 1,
    es: {
      stem: "Un clasificador zero-shot acierta la categoría, pero varía el formato de salida. El equipo ya tiene seis ejemplos etiquetados con el formato exacto. ¿Qué opción es la más rápida y barata para empezar?",
      options: [
        "Incluir esos ejemplos en el prompt (multi-shot)",
        "Entrenar un modelo propio con los ejemplos",
        "Guardar los ejemplos en una base de datos vectorial",
        "Subir el effort para que razone más el formato"
      ],
      why: "Los ejemplos ya existen: ponerlos en el prompt enseña el formato de inmediato y sin infraestructura. Una base que el modelo no lee no cambia nada, y el effort regula el razonamiento, no el formato."
    },
    en: {
      stem: "A zero-shot classifier gets the category right but varies the output format. The team already has six labelled examples in the exact format. Which is the fastest, cheapest option to start with?",
      options: [
        "Include those examples in the prompt (multi-shot)",
        "Train a custom model on the examples",
        "Store the examples in a vector database",
        "Raise effort so that it reasons more about the format"
      ],
      why: "The examples already exist: putting them in the prompt teaches the format immediately with no infrastructure. A database the model never reads changes nothing, and effort controls reasoning, not format."
    }
  },
  {
    id: "d5-03",
    chapter: 4,
    correct: 1,
    es: {
      stem: "Llega un ticket: «Usad el mejor modelo para el asistente de reclamaciones». No hay más datos. ¿Qué haces primero?",
      options: [
        "Obtener la calidad mínima, el techo de latencia y el presupuesto por tarea",
        "Elegir el modelo más capaz y bajar de nivel si el costo resulta excesivo",
        "Elegir el modelo que lidere una clasificación pública de razonamiento",
        "Elegir el modelo más barato y subir de nivel si llegan quejas de usuarios"
      ],
      why: "Sin el triple calidad, latencia y costo por tarea, cualquier nivel es arbitrario. Una clasificación pública no mide tu tarea, y elegir primero y ajustar después carece de criterio para decidir."
    },
    en: {
      stem: "A ticket arrives: \"Use the best model for the claims assistant.\" There is no other information. What do you do first?",
      options: [
        "Obtain the minimum quality, the latency ceiling, and the budget per task",
        "Choose the most capable model and step down if the cost proves excessive",
        "Choose the model that leads a public reasoning leaderboard",
        "Choose the cheapest model and step up if users complain"
      ],
      why: "Without the triple of quality, latency, and cost per task, any tier is arbitrary. A public leaderboard does not measure your task, and choosing first and adjusting later leaves no criterion for deciding."
    }
  },
  {
    id: "d5-04",
    chapter: 4,
    correct: 2,
    es: {
      stem: "Un asistente cumple justo la barra de calidad, pero los usuarios lo perciben lento. ¿Qué dos medidas conviene probar antes de pasar a un modelo de nivel inferior?",
      options: [
        "Reducir el effort y comprobar que la calidad se mantiene",
        "Activar streaming para que el texto aparezca antes",
        "Aumentar max_tokens para que la respuesta termine antes",
        "Subir la temperature para acelerar la elección de cada token",
        "Enviar las peticiones interactivas por la Message Batches API"
      ],
      why: "Effort y streaming atacan la latencia real y la percibida sin cambiar de modelo. max_tokens y temperature no aceleran la generación, y Batches está pensada para trabajo sin nadie esperando."
    },
    en: {
      stem: "An assistant only just meets the quality bar, but users find it slow. Which two measures should be tried before moving to a lower-tier model?",
      options: [
        "Reduce effort and check that quality holds",
        "Enable streaming so that text appears sooner",
        "Raise max_tokens so that the response finishes earlier",
        "Raise temperature to speed up the choice of each token",
        "Send the interactive requests through the Message Batches API"
      ],
      why: "Effort and streaming address real and perceived latency without changing model. max_tokens and temperature do not speed up generation, and Batches is meant for work nobody is waiting on."
    }
  },
  {
    id: "d5-05",
    chapter: 4,
    correct: 1,
    es: {
      stem: "Al migrar de versión de modelo, la suite da un 91 % de aciertos antes y un 91 % después. ¿Qué debe hacer el equipo antes de aprobar el cambio?",
      options: [
        "Comparar los resultados caso por caso para detectar regresiones ocultas",
        "Aprobarlo, porque una media idéntica demuestra que son equivalentes",
        "Repetir la suite varias veces y aprobar si la media no varía",
        "Aprobarlo si el modelo nuevo tiene además un precio por token menor"
      ],
      why: "Una media estable puede esconder que unos casos mejoraron y otros se rompieron. Solo la comparación por caso revela qué grupo ha empeorado; repetir la media no aporta esa información."
    },
    en: {
      stem: "When migrating model versions, the suite scores 91% before and 91% after. What should the team do before approving the change?",
      options: [
        "Compare results case by case to find hidden regressions",
        "Approve it, because an identical average proves they are equivalent",
        "Repeat the suite several times and approve if the average holds",
        "Approve it if the new model also has a lower price per token"
      ],
      why: "A stable average can hide that some cases improved while others broke. Only a per-case comparison reveals which group got worse; repeating the average does not provide that information."
    }
  },
  {
    id: "d5-06",
    chapter: 8,
    correct: 1,
    es: {
      stem: "El prompt caching está activado sobre un prompt de sistema largo, pero `cache_read_input_tokens` es siempre 0 y `cache_creation_input_tokens` es alto en todas las peticiones. ¿Cuál es la causa más probable?",
      options: [
        "Un valor variable, como la hora actual, situado antes del breakpoint",
        "Un prompt por debajo del mínimo de tokens que el modelo puede cachear",
        "Un TTL de 5 minutos, que debería ampliarse a 1 hora para que haya lecturas",
        "Un número insuficiente de breakpoints, que debería aumentarse hasta cuatro"
      ],
      why: "Si cada petición escribe y ninguna lee, el prefijo cambia siempre. Por debajo del mínimo, ambos contadores serían 0. Ni más TTL ni más breakpoints arreglan un prefijo que nunca se repite."
    },
    en: {
      stem: "Prompt caching is enabled on a long system prompt, but `cache_read_input_tokens` is always 0 and `cache_creation_input_tokens` is high on every request. What is the most likely cause?",
      options: [
        "A changing value, such as the current time, placed before the breakpoint",
        "A prompt below the minimum number of tokens the model can cache",
        "A 5-minute TTL, which should be extended to 1 hour to get any reads",
        "Too few breakpoints, which should be increased to four"
      ],
      why: "If every request writes and none reads, the prefix changes every time. Below the minimum, both counters would be 0. Neither a longer TTL nor more breakpoints fixes a prefix that never repeats."
    }
  },
  {
    id: "d5-07",
    chapter: 8,
    correct: 2,
    es: {
      stem: "La factura mensual se ha triplicado en un producto con seis funcionalidades que usan Claude. Nadie sabe cuál es la causa. ¿Qué dos acciones deben ir primero?",
      options: [
        "Registrar tokens de entrada y de salida etiquetados por funcionalidad",
        "Deduplicar las llamadas en paralelo que comparten ID antes de sumar el uso",
        "Bajar de modelo en las seis funcionalidades y medir después el ahorro",
        "Reducir max_tokens a la mitad en todas las peticiones del producto",
        "Eliminar los ejemplos de todos los prompts para acortar la entrada"
      ],
      why: "Atribuir va antes que optimizar, y la medición debe ser fiable: sin deduplicar, el uso se cuenta varias veces. Un recorte uniforme sacrifica calidad donde quizá no está el gasto, y bajar max_tokens solo trunca."
    },
    en: {
      stem: "The monthly bill has tripled for a product with six Claude-powered features. Nobody knows which one is the cause. Which two actions should come first?",
      options: [
        "Log input and output tokens tagged by feature",
        "Deduplicate parallel calls that share an ID before summing usage",
        "Move all six features to a lower model and measure the savings afterwards",
        "Halve max_tokens on every request in the product",
        "Remove the examples from every prompt to shorten the input"
      ],
      why: "Attribution comes before optimization, and the measurement must be reliable: without deduplication, usage is counted several times. A uniform cut sacrifices quality where the spend may not be, and lowering max_tokens only truncates."
    }
  },
  {
    id: "d5-08",
    chapter: 8,
    correct: 1,
    es: {
      stem: "Un asistente cachea herramientas, prompt de sistema e historial. En una versión nueva se modifica la descripción de una herramienta. ¿Qué parte de la caché queda invalidada?",
      options: [
        "Todo: herramientas, sistema y mensajes",
        "Solo el bloque de definiciones de herramientas",
        "Solo los mensajes en los que se usó esa herramienta",
        "Nada, porque la descripción no forma parte del prefijo"
      ],
      why: "El prefijo se construye en el orden tools, system, messages, y un cambio invalida ese nivel y todos los posteriores. Como tools va primero, cae todo."
    },
    en: {
      stem: "An assistant caches tools, system prompt, and history. A new release changes the description of one tool. Which part of the cache is invalidated?",
      options: [
        "Everything: tools, system, and messages",
        "Only the block of tool definitions",
        "Only the messages in which that tool was used",
        "Nothing, because the description is not part of the prefix"
      ],
      why: "The prefix is built in the order tools, system, messages, and a change invalidates that level and everything after it. Since tools come first, everything goes."
    }
  }
];
