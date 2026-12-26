// Teaching notes per question. `answer` follows the PDF key.
// why: the reasoning. wrong: one line per distractor. keys: concepts to remember.
// today (optional): where current official docs differ from what the exam expects.
const NOTES = {
  "1.1": {
    topic: "Architectural patterns", answer: "C",
    why: "Every step is known before the email arrives, so your code should own the sequence. That is prompt chaining: each step feeds the next, and plain code checks (gates) can stop a bad intermediate result. Cost, latency and failures all stay predictable.",
    wrong: {
      A: "Planning per email spends tokens and adds variance when there is nothing to plan.",
      B: "Coordination overhead with no distinct specialisations to justify it.",
      D: "Same flaw as A in other words: it re-decides a settled order on every email."
    },
    keys: ["Steps known in advance: workflow. Steps discovered at runtime: agent.", "Choose the simplest architecture that meets the requirement.", "Steps that need no language understanding, such as a database lookup, should be plain code."]
  },
  "1.2": {
    topic: "Supervisor hierarchies", answer: "B",
    why: "A supervisor orchestrates. It splits the request into bounded sub-tasks, sends each to the right specialist, then merges the results into one coherent answer. Specialists keep narrow prompts and permissions, and independent sub-tasks can run in parallel.",
    wrong: {
      A: "If the supervisor does all the work, the specialists serve no purpose.",
      C: "Caching is an optimisation a system may add, not the supervisor's role.",
      D: "Agents don't retrain models at runtime. Fix accuracy with prompts, tools, model choice and evals."
    },
    keys: ["Supervisor = decompose, route, aggregate.", "A router only picks a path. A supervisor also combines results.", "Specialists see only what the delegation gives them, so pass context explicitly."]
  },
  "1.3": {
    topic: "Cross-session preferences", answer: "D",
    why: "The model keeps nothing between sessions; it only knows what is in the current context. Durable facts therefore live outside, in a database or file, and your application loads the relevant ones when a session starts.",
    wrong: {
      A: "max_tokens caps output length. It stores nothing.",
      B: "Training data knows nothing about this user, so the model would invent preferences.",
      C: "Works briefly, then cost grows with every session until the window overflows, with the useful facts buried in noise."
    },
    keys: ["Models are stateless between sessions.", "Memory = external store plus selective loading into context.", "Load the relevant facts, not the full history."]
  },
  "1.4": {
    topic: "Guaranteed checks", answer: "A",
    why: "\"Every time without exception\" is a requirement for code, not for a model's judgement. A hook runs on a defined event, such as after a file edit, whatever the model decides. Skipping 1 in 20 is exactly what probabilistic compliance looks like.",
    wrong: {
      B: "Emphasis raises the odds of compliance but can't make it certain.",
      C: "Examples also only improve the odds.",
      D: "A stronger model may skip it less often. Less often is not never."
    },
    keys: ["Must always happen: hook or code. Should usually happen: prompt.", "Watch for \"every time\", \"without exception\", \"guarantee\" in the question.", "Better prompts, examples and models all remain probabilistic."]
  },
  "1.5": {
    topic: "SDK retry behaviour", answer: "B",
    why: "Official SDKs already retry transient failures, including 429s, twice by default with a short backoff, and they respect retry-after. Tune max_retries first, then add queuing or extra backoff for sustained spikes instead of rewriting the logic.",
    wrong: {
      A: "The SDK does retry, and a tight loop makes rate limiting worse.",
      C: "A 429 is temporary throttling. The same conversation can be sent again.",
      D: "Retries are a client SDK feature. Batches is a different delivery model."
    },
    keys: ["SDK default: 2 retries, configurable with max_retries.", "retry-after tells the client how long to wait.", "Retries absorb spikes. Sustained overload needs queuing or higher limits."]
  },
  "1.6": {
    topic: "Deployment models", answer: "B",
    why: "The binding constraint is people: nobody can run servers, scaling or patching. An Anthropic-hosted deployment removes that work, and the price is less control over the runtime and environment.",
    wrong: {
      A: "The tradeoff is inverted. Self-hosting is slower to launch and gives more control.",
      C: "False. Managed offerings exist to run agents.",
      D: "Ignores the managed option, which was designed for this situation."
    },
    keys: ["Managed: speed and low overhead, less control.", "Self-hosted: full control, but you own the operations.", "Match the deployment to the team's capacity, not only to the technology."]
  },
  "1.7": {
    topic: "Bounding the agent loop", answer: "A",
    why: "max_turns and max_budget_usd are enforced by the harness, not by the model. When one is hit, the ResultMessage carries a specific subtype, so your application can branch on it reliably.",
    wrong: {
      B: "The model may never write DONE, or write it too early. Prose is not a control signal.",
      C: "There is no default turn limit. Unset means unbounded.",
      D: "max_tokens caps a single response. It truncates turns; it doesn't count them."
    },
    keys: ["max_turns bounds iterations, max_budget_usd bounds spend, max_tokens bounds one response.", "The Agent SDK sets no turn or budget limit by default.", "Detect limits through ResultMessage.subtype, never by scanning text."],
    today: "The budget is checked after each response arrives, so the final cost can slightly exceed max_budget_usd. Leave some headroom."
  },
  "1.8": {
    topic: "Agent frameworks", answer: "AC",
    why: "Frameworks supply the scaffolding: the tool-use loop, state handling and model calls (A), plus patterns such as graphs and handoffs for multi-step and multi-agent work (C). They save plumbing. They don't change what the model is.",
    wrong: {
      B: "Generation stays non-deterministic whatever wraps it.",
      D: "The maintainers never saw your task or your data, so you still need evals.",
      E: "Orchestration has nothing to do with fine-tuning."
    },
    keys: ["Frameworks provide loop, state and orchestration.", "They never provide determinism or validated quality.", "Words like \"guarantee\" and \"elimination\" usually mark a distractor."]
  },
  "2.1": {
    topic: "Requirement types", answer: "D",
    why: "Infrastructure requirements describe what the platform must sustain: capacity, scaling, availability. \"500 concurrent requests at peak within the latency target\" is measurable and derived from the business goal.",
    wrong: {
      A: "A tone preference, which feeds prompt design.",
      B: "A business goal, even broader than the one given.",
      C: "A functional requirement: what the system does."
    },
    keys: ["Business: why. Functional: what it does. Infrastructure: what it runs on.", "\"The system shall [action]\" usually signals a functional requirement.", "Good infrastructure requirements carry numbers."]
  },
  "2.2": {
    topic: "Non-functional requirements", answer: "AC",
    why: "Non-functional requirements constrain how the system behaves. A latency percentile (A) is performance and customer data isolation (C) is security. Both shape the architecture without adding a feature.",
    wrong: {
      B: "Functional: drafting a reply is a behaviour.",
      D: "Functional: creating a CRM task is a behaviour.",
      E: "A business objective the system serves, not a system requirement."
    },
    keys: ["Functional = what it does. Non-functional = how well, how safely, how fast.", "Security and privacy constraints are non-functional.", "Cost savings for the business are objectives, not requirements."]
  },
  "2.3": {
    topic: "Life cycle phases", answer: "B",
    why: "The system is live. Monitoring, triage, fixes and controlled upgrades all sustain it, which is the operations and maintenance phase. Planning a model migration belongs there too, because it keeps an existing system current.",
    wrong: {
      A: "Happens before the build, when needs are defined.",
      C: "Also before the build, when the architecture is chosen.",
      D: "This is the build itself, already finished."
    },
    keys: ["Live and being sustained = operations and maintenance.", "Prompt fixes and model migrations are maintenance work.", "LLM applications need ongoing monitoring of quality and cost."]
  },
  "2.4": {
    topic: "Perceived latency", answer: "C",
    why: "The complaint is about waiting for the first word, not about total time. Streaming sends tokens as they are generated, so users start reading almost at once. Total generation time stays the same.",
    wrong: {
      A: "Truncates answers whose length users are happy with.",
      B: "Trades away quality that nobody complained about.",
      D: "Batches are asynchronous and can take hours."
    },
    keys: ["Streaming improves perceived latency, not total latency.", "Time to first token and total time are different problems.", "Fix what the user reported, and keep what already works."]
  },
  "2.5": {
    topic: "High-volume offline work", answer: "B",
    why: "Huge volume, nobody waiting, cost first: the textbook batch workload. The Message Batches API costs 50% less per token, and a batch finishes or expires within 24 hours.",
    wrong: {
      A: "Pays full price for speed nobody needs, and fights rate limits.",
      C: "Temperature affects sampling, not price.",
      D: "Streaming affects delivery, not price."
    },
    keys: ["Batches: 50% discount, results within 24 hours.", "Use it when no user is waiting.", "Temperature and streaming never change the per-token price."]
  },
  "2.6": {
    topic: "Image input", answer: "A",
    why: "Claude reads images natively. Send each one as an image content block, by base64 or URL, in the same message as the text instruction. For receipts, pair it with structured output so the three fields come back typed.",
    wrong: {
      B: "Makes the user do the extraction the product promised.",
      C: "The API can't read your filesystem. A path is just text.",
      D: "No separate OCR step is needed. Vision is built in."
    },
    keys: ["Images travel as content blocks beside text.", "A local path in a prompt gives the model nothing to see.", "Statements that Claude can't process images are false."]
  },
  "2.7": {
    topic: "Prompt cache misses", answer: "D",
    why: "Caching matches an identical prefix, from the start of the prompt up to the breakpoint. Per-user data at the top makes every prefix unique, so the 40,000 shared tokens after it never match. Move the stable content first and the dynamic content last.",
    wrong: {
      A: "Backwards. Large prompts benefit most, and there is a minimum size, not a 10,000-token maximum.",
      B: "Sampling settings are unrelated to this problem.",
      C: "Contradicts the scenario: the knowledge base is shared across requests."
    },
    keys: ["Cache matching is by exact prefix.", "Order: tools, system, shared documents, breakpoint, then dynamic data.", "One changed token early in the prompt invalidates everything after it."]
  },
  "2.8": {
    topic: "Cloud platforms", answer: "B",
    why: "Claude is offered through the major clouds, so the company keeps its billing, governance and network controls. What changes is the access: authentication, endpoints and model IDs. Prompting and evaluation work stays.",
    wrong: {
      A: "False. The first-party API is not the only channel.",
      C: "The absolutes give it away: \"only ever\", \"permanent\". Availability varies by model and feature, not by such a rule.",
      D: "The platform changes where requests go, not how applications are engineered."
    },
    keys: ["Claude is available on Amazon Bedrock and Google Cloud, among others.", "Auth, endpoints and model IDs differ per platform.", "Check feature availability per platform before committing."],
    today: "Current docs also list Microsoft Foundry and Claude Platform on AWS, and call the Google offering \"Claude Models on Google Cloud\"."
  },
  "2.9": {
    topic: "Retry strategy", answer: "C",
    why: "429 and 529 are transient. Exponential backoff gives capacity time to recover, jitter stops clients retrying in lockstep, Retry-After gives the server's own timing, and a cap prevents endless loops.",
    wrong: {
      A: "Throws away work that would succeed moments later.",
      B: "Changes behaviour without solving the overload.",
      D: "Temperature affects sampling, not speed or capacity."
    },
    keys: ["429 = your limit. 529 = the service is overloaded.", "Backoff + jitter + Retry-After + capped attempts.", "Instant retries amplify an overload."]
  },
  "2.10": {
    topic: "Throughput", answer: "A",
    why: "The documents are independent and the time is spent waiting on the network, so run calls concurrently. At 10 in flight, 300 calls of 20 seconds take about 10 minutes instead of 100. The bound keeps you inside rate limits.",
    wrong: {
      B: "Risks the context window and mixes unrelated documents in one output.",
      C: "Changes the product to avoid an engineering fix.",
      D: "Its window is up to 24 hours, and results are needed within minutes."
    },
    keys: ["Independent + I/O-bound = async concurrency.", "Always bound it, for example with a semaphore.", "Needed in minutes: concurrency. Can wait a day: Batches."]
  },
  "2.11": {
    topic: "Prompt change control", answer: "D",
    why: "A prompt defines behaviour, so treat it as source code. Version control answers what changed, when and by whom, review catches problems, and pipeline deployment makes rollback a normal operation.",
    wrong: {
      A: "Fewer people can cause the problem, but there is still no history or rollback.",
      B: "Relies on memory and discipline to do what git does automatically.",
      C: "Prevents regressions by preventing improvement."
    },
    keys: ["Prompts are code: version, review, deploy, roll back.", "The production prompt should trace back to a commit.", "Limiting access is not the same as having traceability."]
  },
  "2.12": {
    topic: "Safe refactoring", answer: "BD",
    why: "Coverage is patchy, so first record what the code does today with characterization tests (B). Then move in small steps with a green suite (D), so any regression points to the last small change.",
    wrong: {
      A: "Atomic, but the blast radius is maximal and bisecting is useless.",
      C: "AI-generated changes need review as much as any others.",
      E: "Switches off the signal that would catch the regression."
    },
    keys: ["Characterization tests capture current behaviour, bugs included.", "Tests first, then small verified steps.", "AI assistance never removes review or CI."]
  },
  "2.13": {
    topic: "Content boundaries", answer: "C",
    why: "Raw interpolation makes instructions and data look alike. Delimiting tags plus an explicit rule that their content is data let the model tell them apart. This lowers the risk but isn't a security guarantee, so high-stakes actions still need enforced controls.",
    wrong: {
      A: "Temperature doesn't change how content is interpreted.",
      B: "Pushes a design flaw onto users and can't be enforced.",
      D: "Loses content, and an instruction can sit in the first 500 tokens."
    },
    keys: ["Separate instructions from data with tags and an explicit rule.", "Treat pasted, retrieved and tool content as untrusted.", "Delimiters reduce injection. They don't eliminate it."]
  },
  "2.14": {
    topic: "claude.ai versus the API", answer: "A",
    why: "claude.ai is a product: it adds its own system prompt, tools and features around the model. An API request contains only what you send, so to match the prototype you must write those instructions yourself.",
    wrong: {
      B: "The same models are available on both.",
      C: "There is no extra randomisation in the API.",
      D: "That per-user fine-tuning mechanism doesn't exist."
    },
    keys: ["Model ≠ product. claude.ai = model + system prompt + tools.", "The API starts with no system prompt.", "Prototype in the environment you will ship."]
  },
  "2.15": {
    topic: "Session hygiene", answer: "B",
    why: "Everything in the context can influence the next answer. The only clean way to keep the HR discussion out of the procurement task is for it not to be there: one session per independent task.",
    wrong: {
      A: "More room keeps the unrelated content. It doesn't remove it.",
      C: "The text is still in context and can still influence the output.",
      D: "Limits output length, not contamination."
    },
    keys: ["Independent task = fresh session.", "\"Ignore the above\" doesn't remove anything from context.", "A bigger window doesn't fix irrelevant content."]
  },
  "2.16": {
    topic: "Model version pinning", answer: "D",
    why: "A moving alias lets someone else's release change your production behaviour. Pinning a specific version turns the upgrade into your decision, taken after the eval suite passes on the new model.",
    wrong: {
      A: "Silently drops work and leaves the cause in place.",
      B: "A prompt can't bind a future model.",
      C: "Releases don't follow your business hours, and the change would still arrive."
    },
    keys: ["Pin in production, upgrade on purpose.", "Eval suite first, migration second.", "Structured output also protects downstream parsers."],
    today: "From the Claude 4.6 generation on, dateless IDs such as claude-opus-5-6 are already fixed snapshots. Only some older models have moving aliases. The exam principle still holds."
  },
  "2.17": {
    topic: "Configuration management", answer: "AC",
    why: "Whatever defines behaviour must be versioned, reviewed and explicit per environment. That covers prompts (A) and the pinned model version in dev, staging and production (C).",
    wrong: {
      B: "Never commit secrets. Load them from a secrets manager or the environment.",
      D: "Private copies drift, so what was tested isn't what ships.",
      E: "Prompt changes alter behaviour, so they need review as much as code."
    },
    keys: ["Prompts and model versions are configuration.", "Reproducible never means keys in the repository.", "Each environment states its model version explicitly."]
  },
  "3.1": {
    topic: "CLAUDE.md hierarchy", answer: "B",
    why: "A project CLAUDE.md is committed, so it arrives with the clone and applies to everyone. Each engineer's user-level file adds personal preferences on top without touching the shared one.",
    wrong: {
      A: "Manual, easily forgotten and never updated.",
      C: "Everyone's copy diverges, and new joiners start with nothing.",
      D: "settings.json holds configuration such as permissions and hooks, not project guidance."
    },
    keys: ["Project CLAUDE.md: shared, in the repo. User CLAUDE.md: personal, in your home folder.", "CLAUDE.md = guidance. settings.json = configuration.", "CLAUDE.md is context, not enforcement. Use hooks or permissions to enforce."],
    today: "Claude Code can also read an AGENTS.md file in place of CLAUDE.md."
  },
  "3.2": {
    topic: "Claude Code in CI", answer: "C",
    why: "claude -p runs one prompt without a terminal, prints the result and exits. In CI, declare permissions beforehand, since nobody can approve a prompt, and use --output-format so the pipeline can parse the output.",
    wrong: {
      A: "Changes how permissions are handled, not whether a session is interactive.",
      B: "Fragile imitation of a human when a supported mode exists.",
      D: "False. Non-interactive use is a core feature."
    },
    keys: ["claude -p = headless, non-interactive.", "Pair it with pre-set permissions and JSON output.", "Permission mode and interactivity are separate things."]
  },
  "4.1": {
    topic: "RAG diagnosis", answer: "A",
    why: "There are two suspects, so find out which one it is. A trace shows the retrieved documents, the assembled prompt and the output. Bad documents mean a retrieval fix; good documents misread mean a prompt or model fix.",
    wrong: {
      B: "No prompt can rescue an answer that was never retrieved.",
      C: "Spends money to hide an undiagnosed fault.",
      D: "Communicates the failure without finding it."
    },
    keys: ["Diagnose before changing anything.", "RAG fails in retrieval or in generation, and the fixes differ.", "Log retrieved documents, final prompt and output for every request."]
  },
  "5.1": {
    topic: "Determinism", answer: "C",
    why: "Temperature 0 makes output more stable, but identical bytes are not guaranteed. If the business needs repeatable results, validate outputs against rules, or store the first result and serve it again.",
    wrong: {
      A: "Overstates it. Lower randomness is not a guarantee.",
      B: "max_tokens limits length, not which tokens are chosen.",
      D: "Streaming changes delivery, not generation."
    },
    keys: ["Temperature 0 ≠ deterministic.", "Design for variation: validation, schemas, evals.", "Exact repetition comes from storing results, not from sampling settings."],
    today: "Claude 4.7 and later no longer accept custom temperature values, and API version 2026-10-21 removes temperature, top_p and top_k. Anthropic's glossary still states that temperature 0 isn't fully deterministic."
  },
  "5.2": {
    topic: "Context window budget", answer: "B",
    why: "Input and output share one window: 190,000 + 20,000 = 210,000, over the 200,000 limit. Shorten or split the input, or reserve less output.",
    wrong: {
      A: "No such rule exists.",
      C: "No such ratio exists.",
      D: "Inverted. The window covers input and output together."
    },
    keys: ["Input + max_tokens must fit in the window.", "Do the sum: these questions are arithmetic.", "Count tokens before sending large documents."],
    today: "Since Claude 4.5 the API accepts this request and, if generation reaches the limit, stops with model_context_window_exceeded. Rejection applies to older models, or when the input alone is too large. Current models also have a 1M-token window."
  },
  "5.3": {
    topic: "Consistent formatting", answer: "D",
    why: "The content is right and only the shape varies. Two or three input/output examples show the exact target, which the model follows more reliably than a description of it.",
    wrong: {
      A: "More randomness means more variation.",
      B: "Removes the only guidance there is.",
      C: "May help a little, but repeating a description is weaker than showing the result."
    },
    keys: ["Format problem: show examples.", "Keep examples in exactly the desired format, since inconsistencies get copied too.", "If code parses the output, use structured outputs."]
  },
  "5.4": {
    topic: "Adaptive thinking", answer: "B",
    why: "With adaptive thinking, Claude decides per request whether and how much to reason. The effort parameter is the lever: lower effort spends fewer tokens, higher effort allows deeper reasoning.",
    wrong: {
      A: "budget_tokens is the old manual control, deprecated and then removed on newer models.",
      C: "Fast mode raises output speed. It doesn't change reasoning.",
      D: "Temperature has nothing to do with whether thinking is on."
    },
    keys: ["Adaptive thinking + effort replaces budget_tokens.", "Effort is soft guidance, not a hard token cap.", "Speed (fast mode) and depth (effort) are independent."],
    today: "On Opus 5.6 and Sonnet 5.6 adaptive thinking is always on, so effort is the control you actually set."
  },
  "5.5": {
    topic: "Choosing a tier", answer: "C",
    why: "Six labels, short text, five million a day: simple, high-volume and cost-driven. Start with Haiku, prove with an eval that it meets the accuracy bar, and move up only if it doesn't.",
    wrong: {
      A: "\"Always\" is the warning sign. It pays for capability this task doesn't use.",
      B: "A default isn't an analysis of the task.",
      D: "Gives inconsistent quality and no rationale."
    },
    keys: ["Simple + high volume + cost-sensitive = Haiku.", "Start with the cheapest plausible tier and let evals decide.", "If nobody waits for results, the batch discount applies on top."]
  },
  "5.6": {
    topic: "Model migration", answer: "B",
    why: "Better benchmarks describe average behaviour on someone else's tasks. Your prompts were tuned to the old model, so formatting, instruction-following or tool use may shift. Your own eval suite is the gate.",
    wrong: {
      A: "Better on average doesn't mean identical or better on your cases.",
      C: "Behaviour is not standardised across releases.",
      D: "An arbitrary wait gives you no evidence about your application."
    },
    keys: ["A model upgrade is a behaviour change.", "Benchmarks don't replace your evals.", "Roll out gradually and keep a rollback path."]
  },
  "5.7": {
    topic: "What the SDK adds", answer: "D",
    why: "The SDK wraps the same REST API and handles the tedious parts: authentication, typed requests and responses, error classes, retries and streaming events. Everything else is a property of the platform.",
    wrong: {
      A: "Prices are the same for every client.",
      B: "Both reach the same models.",
      C: "Rate limits apply to your organisation, whichever client you use."
    },
    keys: ["SDK = convenience and correctness over the same API.", "Price, models and limits belong to the platform.", "Raw HTTP means writing your own retries and stream parsing."]
  },
  "5.8": {
    topic: "Prompt caching economics", answer: "BE",
    why: "Writing a prefix costs extra: 1.25x the input price for a 5-minute entry, 2x for 1 hour. Reading it costs 0.1x or less. With the 5-minute cache, one reuse already pays: 1.25 + 0.1 = 1.35, against 2.0 uncached.",
    wrong: {
      A: "Caching reuses processed input. Generation still varies.",
      C: "Entries expire after their time to live.",
      D: "Output tokens are always billed at the normal rate."
    },
    keys: ["Write: premium. Read: large discount. Output: unchanged.", "Default lifetime is 5 minutes, refreshed on each use.", "It pays only if the prefix is reused before it expires."],
    today: "Reads are even cheaper on recent models: 5% of the input price on Opus 5.6 and Sonnet 5.6, and 10% on most others."
  },
  "5.9": {
    topic: "Fast mode", answer: "C",
    why: "Users need speed, quality must hold and cost comes second. Fast mode serves the same Opus model with up to 2.5x the output tokens per second at a premium price, which matches all three.",
    wrong: {
      A: "Batches are asynchronous, the opposite of an interactive session.",
      B: "More reasoning before the answer means a longer wait.",
      D: "Tiers are not equivalent, and the team wants to keep Opus-level reasoning."
    },
    keys: ["Fast mode = same model, faster output, higher price.", "It speeds up output tokens, not time to first token.", "Speed, effort and model tier are three separate levers."],
    today: "The PDF key prints \"A, D\", but this is a single-choice question and the key's own explanation argues for C, so this simulator grades C. Fast mode availability depends on the model and platform, and only some models still need the beta header."
  },
  "6.1": {
    topic: "Where rules live", answer: "B",
    why: "The system prompt is the place for role, tone and rules that must hold for the whole conversation. A first user message is just an early turn, and its influence fades as the history grows.",
    wrong: {
      A: "Can work, but it spends tokens every turn to imitate the system prompt.",
      C: "Assistant messages are output, not a place for rules.",
      D: "The model can't follow a document it hasn't been shown."
    },
    keys: ["System prompt: persistent rules. User turn: the current request.", "A stable system prompt also caches well.", "Rules that must never fail still need checks in code."]
  },
  "6.2": {
    topic: "Context bloat", answer: "A",
    why: "The window is full of payloads that have already served their purpose. Prune or summarise tool results after use, and keep the decisions and facts later steps need. That cuts cost and latency and restores focus.",
    wrong: {
      B: "Longer answers don't remove input noise.",
      C: "Postpones the same failure at a higher price.",
      D: "Doesn't remove a single token."
    },
    keys: ["More context is not better context.", "Keep decisions and key facts; drop raw payloads.", "Best fix at the source: tools that return only what is needed."]
  },
  "6.3": {
    topic: "Context isolation", answer: "A",
    why: "A subagent explores in its own window, which may fill with files and dead ends, and returns only a short summary. The main agent gets the conclusions and keeps its context for the task.",
    wrong: {
      B: "The exploration still fills the main window.",
      C: "Replaces facts about this codebase with guesses.",
      D: "A model can't forget on request. The text stays in context."
    },
    keys: ["Subagent = separate window, condensed result.", "Ideal for reading a lot to learn a little.", "The summary is all the parent sees, so specify what it must contain."]
  },
  "6.4": {
    topic: "Iterative refinement", answer: "D",
    why: "Four changes at once give one result and no attribution, and a harmful change can hide inside a net gain. Change one thing, run the same eval set, then keep or discard it on evidence.",
    wrong: {
      A: "Repeats the mistake because it happened to work once.",
      B: "Throws away the changes that helped.",
      C: "The model has no access to how it would have behaved with each version."
    },
    keys: ["One variable at a time.", "The eval set must stay the same between versions.", "A net improvement can hide a regression."]
  },
  "6.5": {
    topic: "Long document placement", answer: "B",
    why: "Put the long document first and the question last. Anthropic's tests report up to 30% better responses with the query at the end, especially with complex, multi-document inputs.",
    wrong: {
      A: "Loses clauses that depend on other pages.",
      C: "Answers about contracts in general, not this one.",
      D: "Discards half the evidence blindly."
    },
    keys: ["Long documents on top, question at the bottom.", "Wrap each document in tags.", "This order also suits caching: stable first, variable last."]
  },
  "6.6": {
    topic: "Handling model output", answer: "CE",
    why: "Check the structure and doubt the substance. Validate against the schema before anything downstream uses it (C), and don't take confident wording as proof (E). Valid JSON can still contain a wrong fact.",
    wrong: {
      A: "Asking for JSON is not a guarantee of JSON.",
      B: "Hand-written regex is more fragile than a parser.",
      D: "More randomness makes structure less reliable."
    },
    keys: ["Validate structure with a schema and facts with separate checks.", "Schema-valid ≠ correct.", "Plan the failure path: retry, fall back or send to a human."]
  },
  "7.1": {
    topic: "Prompt injection", answer: "C",
    why: "Assume some injected text will get through, and limit what it can achieve. Mark email as untrusted data, give tools the least privilege, and require a guardrail or approval before forwarding outside.",
    wrong: {
      A: "Useful as one layer, but advisory. The attacker writes to the same model.",
      B: "Erratic behaviour isn't protection.",
      D: "Trivial to rephrase around, and it blocks legitimate mail."
    },
    keys: ["Untrusted input + powerful tools = the injection risk.", "Enforce at the action, not only in the prompt.", "Keyword filters are not a defence."]
  },
  "7.2": {
    topic: "Exposed API key", answer: "A",
    why: "Anything sent to a browser is public, so treat the key as stolen and rotate it now. Then fix the design: the browser calls your backend, which holds the key from a secrets manager.",
    wrong: {
      B: "Obfuscated code still delivers the key to every visitor.",
      C: "Renaming a variable hides nothing.",
      D: "Slows the abuse of a key that is still exposed."
    },
    keys: ["Exposed = compromised. Rotate first.", "Keys live on the server, never in client code or git.", "Hiding is not securing."]
  },
  "7.3": {
    topic: "Defence in depth", answer: "D",
    why: "One sentence is a single probabilistic layer. Production safety combines prompt guidance with input validation, output filtering, least privilege and monitoring, so each layer catches what another misses.",
    wrong: {
      A: "False. Prompt guidance can be circumvented.",
      B: "Position changes emphasis, not enforcement.",
      C: "Built-in training helps, but responsibility for the application stays with you."
    },
    keys: ["Safety is layered: prompt, input, output, privilege, monitoring.", "No single layer is sufficient.", "Monitoring tells you when the others failed."]
  },
  "7.4": {
    topic: "Destructive commands", answer: "BD",
    why: "Combine enforcement and judgement. A pre-execution hook blocks known destructive patterns every time (B), and human approval covers high-risk operations that no pattern anticipated (D).",
    wrong: {
      A: "A request to be careful is not a control.",
      C: "The opposite of least privilege: any mistake has maximum impact.",
      E: "Temperature adds randomness, not caution."
    },
    keys: ["Deterministic block + human approval.", "Check before execution. Afterwards is too late.", "Least privilege limits what remains possible."]
  },
  "8.1": {
    topic: "Tool descriptions", answer: "B",
    why: "The model chooses from names, descriptions and schemas. \"Searches orders\" doesn't say what comes back, when to use it, or how it differs from invoices. Clear boundaries fix the cause for the price of a few sentences.",
    wrong: {
      A: "Removes a capability the agent needs.",
      C: "Adds a step, and the router faces the same ambiguity.",
      D: "Adds randomness to a decision that needs clarity."
    },
    keys: ["Wrong tool chosen: improve the descriptions first.", "Say what it returns, when to use it and when not to.", "Mention the similar tool by name to separate them."]
  },
  "8.2": {
    topic: "Tool errors", answer: "D",
    why: "The tool result is all the model sees. An empty string looks like \"no data\", so it guesses or repeats. An error that says what failed, why, and what to try lets it adapt or tell the user honestly.",
    wrong: {
      A: "Turns every brief fault into a total failure.",
      B: "The same silence in different syntax.",
      C: "Presents stale data as current, which is worse than a visible failure."
    },
    keys: ["Return what failed, why, and what to do next.", "In the Messages API, set is_error: true on the tool_result.", "Cap retries in your loop as well."]
  },
  "8.3": {
    topic: "When to use MCP", answer: "A",
    why: "One capability, four consumers, one owner: that is what MCP is for. The platform team maintains and versions one server, and any MCP-capable client connects to it.",
    wrong: {
      B: "Four copies to keep in sync.",
      C: "Manual, stale and risky with customer data.",
      D: "Documentation alone gives the model no way to call anything."
    },
    keys: ["Shared by several clients: MCP server. Used by one app: a plain tool may be enough.", "One integration, one owner, one version.", "A shared server still needs authentication and per-user authorisation."]
  },
  "8.4": {
    topic: "MCP transports", answer: "C",
    why: "Transport follows topology. With stdio, the client starts the server as a local process and talks through its input and output. A shared service reached by many machines needs a network transport: streamable HTTP.",
    wrong: {
      A: "False. MCP supports remote servers.",
      B: "The pairing is reversed.",
      D: "MCP is a protocol between processes. Clients don't read server code."
    },
    keys: ["Same machine: stdio. Remote and shared: streamable HTTP.", "The older SSE transport is deprecated.", "Remote servers need authentication."]
  },
  "8.5": {
    topic: "Skills versus tools", answer: "B",
    why: "This is knowledge of how to do something, with no system to call. A Skill keeps only its short description in context and loads the full guide when the task needs it.",
    wrong: {
      A: "MCP connects to systems, and here there is nothing to connect to.",
      C: "The whole guide would sit in context on every request, inside a tool that does nothing.",
      D: "Expensive and slow to update for text that will change."
    },
    keys: ["Tools and MCP: doing. Skills: knowing how.", "Skills load on demand. CLAUDE.md is always loaded.", "The description decides whether the Skill gets used."]
  },
  "8.6": {
    topic: "Toolset design", answer: "AD",
    why: "A toolset is an interface designed for a model. A few distinct tools (A) make selection reliable, and concise outputs (D) protect the context the agent needs for later steps.",
    wrong: {
      B: "Mirroring every endpoint floods the model with choices and definitions.",
      C: "Names carry meaning the model relies on.",
      E: "Overlap creates exactly the ambiguity you want to avoid."
    },
    keys: ["Few tools, one clear job each.", "Return relevant fields, not raw payloads.", "Design around tasks, not around API endpoints."]
  }
};
