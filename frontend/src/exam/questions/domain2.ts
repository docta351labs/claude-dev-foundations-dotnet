import type { ExamQuestion } from "./types";

// D2 · Applications and Integration (20%) — 14 questions
export const DOMAIN_2: ExamQuestion[] = [
  {
    id: "d2-01",
    chapter: 2,
    correct: 1,
    es: {
      stem: "Un desarrollador va a envolver el cliente del SDK oficial de Anthropic en su propio bucle de reintentos con backoff para los errores 429 y 500. ¿Qué le recomiendas?",
      options: [
        "Usar los reintentos que el SDK ya incluye y ajustarlos con MaxRetries",
        "Mantener su bucle, porque el SDK solo reintenta los errores de conexión",
        "Mantener ambos, porque dos capas de reintentos aumentan la resiliencia",
        "Sustituir el SDK por HttpClient para controlar los reintentos por completo"
      ],
      why: "El SDK reintenta 2 veces por defecto ante errores de conexión, 408, 409, 429 y 5xx, y MaxRetries lo configura. Anidar otro bucle sin desactivar el interno multiplica las peticiones."
    },
    en: {
      stem: "A developer is about to wrap the official Anthropic SDK client in a custom retry loop with backoff for 429 and 500 errors. What do you recommend?",
      options: [
        "Use the retries already built into the SDK and tune them with MaxRetries",
        "Keep the custom loop, because the SDK only retries connection errors",
        "Keep both, because two retry layers increase resilience",
        "Replace the SDK with HttpClient to control retries completely"
      ],
      why: "The SDK retries twice by default on connection errors, 408, 409, 429, and 5xx, and MaxRetries configures it. Nesting another loop without disabling the inner one multiplies requests."
    }
  },
  {
    id: "d2-02",
    chapter: 2,
    correct: 1,
    es: {
      stem: "Una integración recibe de forma constante HTTP 429 sin la cabecera `Retry-After`. La investigación indica que la organización ha alcanzado su límite de gasto mensual. ¿Qué debe hacer el código?",
      options: [
        "Detener los reintentos y avisar al responsable de cuota o facturación",
        "Reintentar con backoff exponencial, ya que todo 429 es transitorio",
        "Reintentar a intervalos fijos de un minuto hasta recibir la cabecera",
        "Reducir el tamaño de las peticiones para consumir menos cuota por minuto"
      ],
      why: "Pregunta clave: ¿cambiar el reloj cambia el resultado? Un 429 por límite de gasto no se resuelve esperando unos segundos, así que reintentar solo añade ruido. La falta de Retry-After es la señal."
    },
    en: {
      stem: "An integration constantly receives HTTP 429 without a `Retry-After` header. Investigation shows the organization has hit its monthly spend limit. What should the code do?",
      options: [
        "Stop retrying and alert whoever owns quota or billing",
        "Retry with exponential backoff, since every 429 is transient",
        "Retry at fixed one-minute intervals until the header appears",
        "Shrink the requests so that they use less quota per minute"
      ],
      why: "The key question: does changing the clock change the outcome? A spend-cap 429 is not resolved by waiting a few seconds, so retrying only adds noise. The missing Retry-After is the signal."
    }
  },
  {
    id: "d2-03",
    chapter: 2,
    correct: 2,
    es: {
      stem: "Un pipeline falla en la fase de parseo aunque todas las llamadas a la API devolvieron HTTP 200. ¿Qué dos acciones atacan la costura correcta?",
      options: [
        "Comprobar `stop_reason` (por ejemplo, refusal o max_tokens) antes de usar el contenido",
        "Validar el cuerpo contra el contrato esperado y dar un destino explícito a los fallos",
        "Añadir backoff exponencial a las llamadas que terminaron con HTTP 200",
        "Rotar la API key, porque un 200 con contenido inválido indica credenciales caducadas",
        "Aumentar el timeout del cliente HTTP para que las respuestas lleguen completas"
      ],
      why: "Es la costura Output: la petición tuvo éxito a nivel de transporte, pero el contenido no es utilizable. HTTP 200 no garantiza un resultado válido. Backoff y timeouts son remedios de transporte, y una credencial inválida daría 401."
    },
    en: {
      stem: "A pipeline fails at the parsing stage even though every API call returned HTTP 200. Which two actions address the correct seam?",
      options: [
        "Check `stop_reason` (for example, refusal or max_tokens) before using the content",
        "Validate the body against the expected contract and give failures an explicit destination",
        "Add exponential backoff to the calls that finished with HTTP 200",
        "Rotate the API key, because a 200 with invalid content means expired credentials",
        "Raise the HTTP client timeout so that responses arrive in full"
      ],
      why: "This is the Output seam: the request succeeded at transport level but the content is not usable. HTTP 200 does not guarantee a valid result. Backoff and timeouts are transport remedies, and a bad credential would return 401."
    }
  },
  {
    id: "d2-04",
    chapter: 3,
    correct: 1,
    es: {
      stem: "Cada noche hay que resumir 30 000 documentos. Nadie espera un resultado concreto y basta con que todo esté listo por la mañana. ¿Qué opción es la más adecuada?",
      options: [
        "Message Batches API, uniendo los resultados por custom_id",
        "Llamadas síncronas a Messages con concurrencia muy alta",
        "Streaming SSE para reducir el tiempo total de cada resumen",
        "Fast mode en Messages para completar el trabajo antes"
      ],
      why: "Sin una persona ni un servicio esperando cada ítem, Batches da un 50 % de descuento con expiración a las 24 horas. El streaming no reduce el tiempo total y fast mode encarece un trabajo que no tiene prisa."
    },
    en: {
      stem: "Every night, 30,000 documents must be summarized. Nobody is waiting for any individual result; everything just has to be ready by morning. Which option is most suitable?",
      options: [
        "Message Batches API, joining results by custom_id",
        "Synchronous Messages calls with very high concurrency",
        "SSE streaming to reduce the total time of each summary",
        "Fast mode on Messages to finish the job sooner"
      ],
      why: "With no person or service waiting on each item, Batches gives a 50% discount with 24-hour expiry. Streaming does not reduce total time, and fast mode adds cost to a job that is in no hurry."
    }
  },
  {
    id: "d2-05",
    chapter: 3,
    correct: 1,
    es: {
      stem: "Un cliente de streaming registra `stop_reason` al recibir `message_start` y siempre obtiene null. ¿En qué evento debe leerlo?",
      options: ["message_delta", "content_block_start", "content_block_stop", "ping"],
      why: "En streaming, stop_reason llega como null en message_start y se rellena en message_delta, junto con el usage. Los eventos content_block_* describen bloques individuales de contenido."
    },
    en: {
      stem: "A streaming client records `stop_reason` when it receives `message_start` and always gets null. In which event should it read it?",
      options: ["message_delta", "content_block_start", "content_block_stop", "ping"],
      why: "When streaming, stop_reason is null in message_start and is filled in by message_delta, along with usage. The content_block_* events describe individual content blocks."
    }
  },
  {
    id: "d2-06",
    chapter: 3,
    correct: 1,
    es: {
      stem: "Claude responde con `stop_reason: tool_use` y dos bloques `tool_use` en paralelo. Tu código ejecuta ambas herramientas. ¿Cómo debe devolver los resultados?",
      options: [
        "En un turno user con los dos bloques tool_result, emparejados por tool_use_id",
        "En un turno assistant que resuma en prosa lo que devolvieron las herramientas",
        "En dos turnos user separados, con una llamada a la API después de cada uno",
        "En el prompt de sistema, para que el modelo los trate como datos fiables"
      ],
      why: "El contrato exige que el siguiente turno user contenga los tool_result de todas las llamadas pendientes, cada uno con su tool_use_id. La prosa pierde la correlación y el prompt de sistema elevaría datos externos al rango de instrucciones."
    },
    en: {
      stem: "Claude responds with `stop_reason: tool_use` and two parallel `tool_use` blocks. Your code runs both tools. How should it return the results?",
      options: [
        "In one user turn with both tool_result blocks, paired by tool_use_id",
        "In an assistant turn that summarizes in prose what the tools returned",
        "In two separate user turns, with one API call after each of them",
        "In the system prompt, so that the model treats them as trusted data"
      ],
      why: "The contract requires the next user turn to contain the tool_result for every pending call, each with its tool_use_id. Prose loses the correlation, and the system prompt would promote external data to the rank of instructions."
    }
  },
  {
    id: "d2-07",
    chapter: 3,
    correct: 2,
    es: {
      stem: "Un chat web genera respuestas muy largas. Los usuarios se quejan de mirar una pantalla vacía y a veces la conexión se corta por timeout. El equipo plantea usar streaming. ¿Qué dos beneficios puede esperar?",
      options: [
        "El primer texto visible aparece antes",
        "Se evitan los timeouts HTTP en respuestas largas",
        "Baja el tiempo total que tarda en generarse la respuesta",
        "Se reduce el número de tokens de salida facturados",
        "El HTTP 200 inicial garantiza que el flujo acabará sin errores"
      ],
      why: "El streaming mejora la percepción y evita timeouts, pero no cambia ni el tiempo total ni los tokens. Además, pueden llegar errores como overloaded_error dentro del stream después del HTTP 200."
    },
    en: {
      stem: "A web chat generates very long answers. Users complain about staring at an empty screen, and connections sometimes time out. The team is considering streaming. Which two benefits can it expect?",
      options: [
        "The first visible text appears sooner",
        "HTTP timeouts on long responses are avoided",
        "The total time to generate the response goes down",
        "Fewer output tokens are billed",
        "The initial HTTP 200 guarantees the stream will finish without errors"
      ],
      why: "Streaming improves perception and avoids timeouts, but it changes neither total time nor tokens. Errors such as overloaded_error can also arrive inside the stream after the HTTP 200."
    }
  },
  {
    id: "d2-08",
    chapter: 16,
    correct: 1,
    es: {
      stem: "Una aplicación sanitaria con BAA firmado usa salida estructurada. El diseño incluye un `enum` del JSON Schema con los diagnósticos concretos del paciente. ¿Cuál es el problema?",
      options: [
        "Los esquemas se compilan y cachean aparte, sin la cobertura PHI del mensaje",
        "Los enum no se admiten en JSON Schema cuando la organización tiene un BAA",
        "El modelo ignora los valores de un enum si contienen terminología médica",
        "Los esquemas viajan sin cifrar, a diferencia del contenido de los mensajes"
      ],
      why: "La PHI nunca debe aparecer en nombres de propiedades, enums ni patrones del esquema, porque ese artefacto se cachea por separado. Los valores del paciente van solo en el cuerpo del mensaje, con claves genéricas en el esquema."
    },
    en: {
      stem: "A healthcare application with a signed BAA uses structured output. The design includes a JSON Schema `enum` listing the patient's specific diagnoses. What is the problem?",
      options: [
        "Schemas are compiled and cached separately, without the message's PHI coverage",
        "Enums are not supported in JSON Schema when the organization has a BAA",
        "The model ignores enum values if they contain medical terminology",
        "Schemas travel unencrypted, unlike the content of the messages"
      ],
      why: "PHI must never appear in schema property names, enums, or patterns, because that artifact is cached separately. Patient values belong only in the message body, with generic keys in the schema."
    }
  },
  {
    id: "d2-09",
    chapter: 16,
    correct: 1,
    es: {
      stem: "Un desarrollador trabajaba en modo plan, cerró el proceso y volvió con `claude --resume <id>`. Supone que sigue en modo plan. ¿Qué ocurre realmente?",
      options: [
        "Se recupera la conversación, pero el modo de permisos debe indicarse de nuevo",
        "Se recuperan la conversación y el modo de permisos que tenía la sesión original",
        "Se recupera el modo de permisos, pero la conversación empieza desde cero",
        "Se crea una rama nueva de la sesión y la original queda sin modificar"
      ],
      why: "Reanudar restaura el contenido, no la postura: plan o bypassPermissions deben volver a pasarse explícitamente. Ramificar sin tocar la original es lo que hace el fork."
    },
    en: {
      stem: "A developer was working in plan mode, closed the process, and came back with `claude --resume <id>`. They assume they are still in plan mode. What actually happens?",
      options: [
        "The conversation is restored, but the permission mode must be specified again",
        "Both the conversation and the original session's permission mode are restored",
        "The permission mode is restored, but the conversation starts from scratch",
        "A new branch of the session is created and the original stays unchanged"
      ],
      why: "Resuming restores content, not posture: plan or bypassPermissions must be passed explicitly again. Branching without touching the original is what a fork does."
    }
  },
  {
    id: "d2-10",
    chapter: 17,
    correct: 1,
    es: {
      stem: "Tras una actualización de la API, un servicio empieza a lanzar `SwitchExpressionException` porque ha llegado un valor de `stop_reason` desconocido. ¿Qué práctica lo habría evitado?",
      options: [
        "Tratar el enum como abierto, con una rama por defecto segura y registrada",
        "Enumerar todos los valores actuales y lanzar una excepción ante cualquier otro",
        "Convertir todo valor desconocido en end_turn para no interrumpir el flujo",
        "Buscar palabras clave en el texto de la respuesta en vez de leer stop_reason"
      ],
      why: "Los enums de una API externa pueden crecer. El switch abierto trata los valores conocidos y tiene un brazo por defecto seguro. Asimilar lo desconocido a end_turn oculta truncamientos o rechazos."
    },
    en: {
      stem: "After an API update, a service starts throwing `SwitchExpressionException` because an unknown `stop_reason` value arrived. Which practice would have prevented it?",
      options: [
        "Treat the enum as open, with a safe default branch that is logged",
        "List every current value and throw an exception for any other",
        "Convert any unknown value to end_turn so the flow is not interrupted",
        "Search the response text for keywords instead of reading stop_reason"
      ],
      why: "Enums from an external API can grow. An open switch handles known values and has a safe default arm. Mapping the unknown to end_turn hides truncation or refusals."
    }
  },
  {
    id: "d2-11",
    chapter: 17,
    correct: 2,
    es: {
      stem: "El pipeline de CI compara la respuesta de Claude con un texto esperado mediante igualdad exacta y falla casi a diario, aunque las respuestas son correctas. ¿Qué dos comprobaciones deberían sustituirla?",
      options: [
        "Evaluaciones puntuadas con rúbrica y un umbral mínimo de aprobación",
        "Pruebas de contrato que validan la salida contra el esquema",
        "La misma igualdad exacta, pero con temperature a 0 para que sea determinista",
        "Reejecutar el test hasta que el texto coincida y marcar entonces el build como válido",
        "Un paso que reescriba el prompt automáticamente cada vez que falle la comparación"
      ],
      why: "Un LLM no es determinista ni con temperature 0, así que CI debe evaluar calidad por puntuación y forma por contrato. Reejecutar hasta acertar oculta fallos y la auto-remediación introduce cambios sin revisar."
    },
    en: {
      stem: "The CI pipeline compares Claude's response with an expected text using exact equality and fails almost daily, even though the answers are correct. Which two checks should replace it?",
      options: [
        "Rubric-scored evaluations with a minimum passing threshold",
        "Contract tests that validate the output against the schema",
        "The same exact equality, but with temperature at 0 to make it deterministic",
        "Rerunning the test until the text matches, then marking the build as valid",
        "A step that automatically rewrites the prompt whenever the comparison fails"
      ],
      why: "An LLM is not deterministic even at temperature 0, so CI should judge quality by score and form by contract. Rerunning until it passes hides failures, and auto-remediation introduces unreviewed changes."
    }
  },
  {
    id: "d2-12",
    chapter: 18,
    correct: 2,
    es: {
      stem: "La calidad de un asistente cayó y nadie sabe si fue por un cambio de prompt, hecho a mano en producción, o por el modelo, referenciado con un alias móvil. ¿Qué dos medidas eliminan esa ventana sin atribución?",
      options: [
        "Versionar el prompt en Git junto con el modelo, el esquema y sus evaluaciones",
        "Fijar un ID canónico de modelo y conservar el anterior listo para rollback",
        "Mantener el alias móvil, pero anotar en un canal del equipo cada cambio de prompt",
        "Migrar al modelo más reciente para descartar que el modelo sea la causa",
        "Limitar la edición de prompts en producción a una única persona de confianza"
      ],
      why: "Atribuir un cambio exige que prompt y modelo estén pineados y versionados juntos, con una ruta de vuelta. Migrar antes de poder medir añade otra variable, y los avisos o permisos informales no dejan un registro reproducible."
    },
    en: {
      stem: "An assistant's quality dropped, and nobody knows whether the cause was a prompt change, made by hand in production, or the model, referenced through a moving alias. Which two measures close that unattributable window?",
      options: [
        "Version the prompt in Git together with the model, the schema, and its evaluations",
        "Pin a canonical model ID and keep the previous one ready for rollback",
        "Keep the moving alias, but post every prompt change in a team channel",
        "Migrate to the newest model to rule out the model as the cause",
        "Restrict editing prompts in production to a single trusted person"
      ],
      why: "Attributing a change requires prompt and model to be pinned and versioned together, with a way back. Migrating before you can measure adds another variable, and informal notices or permissions leave no reproducible record."
    }
  },
  {
    id: "d2-13",
    chapter: 18,
    correct: 1,
    es: {
      stem: "Un prompt compartido, `support-triage`, lo usan el portal web, un worker de correo y un proceso nocturno. El equipo del portal quiere cambiarle el formato de salida. ¿Qué debe ocurrir primero?",
      options: [
        "Identificar a todos los consumidores y evaluar el cambio con los casos de cada uno",
        "Aplicar el cambio y revisar los registros del portal web durante las primeras 24 horas",
        "Comprobar el cambio con los casos del portal, que es el equipo que lo ha solicitado",
        "Aplicarlo un viernes por la noche, cuando el volumen de tráfico del portal es menor"
      ],
      why: "Un prompt compartido es un contrato con varios consumidores. Validar solo al solicitante deja que el worker de correo o el proceso nocturno se rompan sin que nadie lo vea."
    },
    en: {
      stem: "A shared prompt, `support-triage`, is used by the web portal, an email worker, and a nightly job. The portal team wants to change its output format. What must happen first?",
      options: [
        "Identify every consumer and evaluate the change against each one's cases",
        "Apply the change and watch the web portal logs for the first 24 hours",
        "Test the change with the portal's cases, since that team requested it",
        "Apply it on a Friday night, when portal traffic is at its lowest"
      ],
      why: "A shared prompt is a contract with several consumers. Validating only the requester lets the email worker or the nightly job break without anyone noticing."
    }
  },
  {
    id: "d2-14",
    chapter: 23,
    correct: 1,
    es: {
      stem: "El panel de producción muestra un 99,9 % de éxito, pero muchos usuarios se quejan de que el asistente se niega a responder. El panel solo mide códigos HTTP. ¿Qué falta?",
      options: [
        "Una métrica propia para las respuestas con stop_reason refusal",
        "Una alerta más sensible sobre los errores HTTP 429 y 500",
        "Un reintento automático de todas las respuestas con HTTP 200",
        "Un muestreo más frecuente de la latencia en el percentil 99"
      ],
      why: "Un refusal viaja sobre HTTP 200, por lo que es invisible para un panel basado en códigos de estado. Debe contarse aparte de los errores 4xx y 5xx."
    },
    en: {
      stem: "The production dashboard shows 99.9% success, but many users complain that the assistant refuses to answer. The dashboard only measures HTTP codes. What is missing?",
      options: [
        "A dedicated metric for responses with stop_reason refusal",
        "A more sensitive alert on HTTP 429 and 500 errors",
        "An automatic retry of every response with HTTP 200",
        "More frequent sampling of 99th-percentile latency"
      ],
      why: "A refusal travels over HTTP 200, so it is invisible to a dashboard based on status codes. It must be counted separately from 4xx and 5xx errors."
    }
  }
];
