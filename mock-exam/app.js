{
  const MINUTES = 120, TARGET = 75, KEY = "ccdvf-mock-v1";
  const DOMAINS = ["", "Agents and Workflows", "Applications and Integration", "Claude Code", "Eval, Testing, and Debugging", "Model Selection and Optimization", "Prompt and Context Engineering", "Security and Safety", "Tools and MCPs"];
  const BY_ID = new Map(QUESTIONS.map(q => [q.id, q]));
  const $ = id => document.getElementById(id);
  const esc = s => String(s).replace(/[&<>"']/g, c => `&#${c.charCodeAt(0)};`);
  const main = $("main");

  // ---------- State ----------
  // attempt: { mode, order, current, answers: {id: "AC"}, checked: [ids], flagged: [ids], startedAt, endsAt, submittedAt }
  // latest:  { id: "r" | "w" } the last graded result per question, across attempts
  // history: finished attempts, oldest first
  const blank = () => ({ savedAt: 0, attempt: null, latest: {}, history: [] });

  /** Accepts only known ids and well-formed values, so stale or damaged data can't break the page. */
  function clean(raw) {
    const s = blank();
    if (!raw || typeof raw !== "object") return s;
    const ids = list => [...new Set(Array.isArray(list) ? list : [])].filter(id => BY_ID.has(id));
    const num = v => (Number.isFinite(v) ? v : null);
    s.savedAt = num(raw.savedAt) || 0;
    for (const [id, r] of Object.entries(raw.latest || {})) if (BY_ID.has(id) && (r === "r" || r === "w")) s.latest[id] = r;
    s.history = (Array.isArray(raw.history) ? raw.history : [])
      .filter(h => h && num(h.at) && num(h.total) && num(h.correct) !== null)
      .map(h => ({ at: h.at, mode: h.mode === "exam" ? "exam" : "study", total: h.total, correct: h.correct })).slice(-30);
    const a = raw.attempt, order = ids(a?.order);
    if (order.length) {
      const answers = {};
      for (const id of order) if (/^[A-E]{1,2}$/.test(a.answers?.[id] || "")) answers[id] = a.answers[id];
      s.attempt = {
        mode: a.mode === "exam" ? "exam" : "study", order, answers,
        current: Math.min(Math.max(num(a.current) || 0, 0), order.length - 1),
        checked: ids(a.checked).filter(id => answers[id]), flagged: ids(a.flagged),
        startedAt: num(a.startedAt) || Date.now(), endsAt: num(a.endsAt), submittedAt: num(a.submittedAt)
      };
      if (s.attempt.mode === "exam" && !s.attempt.endsAt) s.attempt.endsAt = s.attempt.startedAt + MINUTES * 60000;
    }
    return s;
  }

  let state = blank();
  try { state = clean(JSON.parse(localStorage.getItem(KEY))); } catch { /* storage unavailable */ }
  let view = "exam", onlyMissed = false, confirming = false;

  // ---------- Saving: this browser at once, then the viewer's private document ----------
  let doc = null, ready = false, writing = false, dirty = false, timer = 0, remote = null;
  let waiting = !state.savedAt; // nothing local: give the stored copy a moment before starting anew
  const baseline = state.savedAt;

  function save() {
    state.savedAt = Math.max(Date.now(), state.savedAt + 1);
    dirty = true;
    store();
    clearTimeout(timer);
    timer = setTimeout(push, 800);
  }
  function store() {
    try { localStorage.setItem(KEY, JSON.stringify(state)); } catch { /* storage unavailable */ }
  }
  async function push() {
    if (!doc || !ready || writing || !dirty || remote) return;
    writing = true;
    dirty = false;
    try {
      await doc.set(JSON.parse(JSON.stringify(state)));
      $("saved").textContent = "Progress saved to your account.";
    } catch {
      dirty = true;
      $("saved").textContent = "Progress is saved in this browser only.";
    }
    writing = false;
    if (dirty && ready) timer = setTimeout(push, 5000);
  }
  function adopt(next) {
    state = next;
    dirty = false;
    confirming = false;
    store();
    render();
  }
  function stopWaiting() {
    if (!waiting) return;
    waiting = false;
    if (!state.attempt) render();
  }
  function onRemote(snap) {
    const next = snap.exists ? clean(snap.data()) : null;
    const first = !ready;
    if (!snap.metadata?.fromCache) ready = true;
    if (next && next.savedAt > state.savedAt && !dirty) adopt(next);
    else if (next && first && ready && dirty && next.savedAt > baseline) {
      remote = next; // both sides changed: let the person choose
      $("conflict").hidden = false;
    } else if (ready && state.savedAt > (next?.savedAt || 0)) {
      dirty = true;
      push();
    }
    if (ready) stopWaiting();
  }
  async function connect() {
    if (waiting) setTimeout(stopWaiting, 8000);
    try {
      const [db, user] = await Promise.all([window.claude?.use("db"), window.claude?.use("user")]);
      const id = db && user && await user.id();
      if (!id) throw new Error("no account storage");
      doc = db.doc(`data/users/${id}/progress`);
      doc.onSnapshot(onRemote, () => { ready = false; stopWaiting(); });
    } catch {
      $("saved").textContent = "Progress is saved in this browser only.";
      stopWaiting();
    }
  }
  $("use-remote").onclick = () => { const next = remote; remote = null; $("conflict").hidden = true; adopt(next); };
  $("keep-local").onclick = () => { remote = null; $("conflict").hidden = true; save(); };

  // ---------- Grading ----------
  const complete = (a, id) => (a.answers[id] || "").length === BY_ID.get(id).pick;
  const right = (a, id) => a.answers[id] === NOTES[id].answer;
  /** May the result of this question be shown yet? */
  const revealed = (a, id) => Boolean(a.submittedAt) || (a.mode === "study" && a.checked.includes(id));
  const running = () => state.attempt && !state.attempt.submittedAt;
  const examRunning = () => running() && state.attempt.mode === "exam";
  const missedIds = () => QUESTIONS.map(q => q.id).filter(id => state.latest[id] === "w");
  const percent = (n, total) => (total ? Math.round((100 * n) / total) : 0);

  function start(mode, order = QUESTIONS.map(q => q.id)) {
    const now = Date.now();
    state.attempt = { mode, order, current: 0, answers: {}, checked: [], flagged: [], startedAt: now, endsAt: mode === "exam" ? now + MINUTES * 60000 : null, submittedAt: null };
    confirming = false;
    save();
    go("exam");
  }
  function finish(at = Date.now()) {
    const a = state.attempt;
    a.submittedAt = at;
    if (a.mode === "exam") for (const id of a.order) state.latest[id] = right(a, id) ? "r" : "w";
    state.history = [...state.history, { at, mode: a.mode, total: a.order.length, correct: a.order.filter(id => right(a, id)).length }].slice(-30);
    save();
    go("progress");
  }
  function check(id) {
    const a = state.attempt;
    a.checked.push(id);
    state.latest[id] = right(a, id) ? "r" : "w";
    if (a.checked.length === a.order.length) {
      const now = Date.now();
      a.submittedAt = now;
      state.history = [...state.history, { at: now, mode: a.mode, total: a.order.length, correct: a.order.filter(i => right(a, i)).length }].slice(-30);
    }
    save();
    render();
    $("verdict")?.focus({ preventScroll: true });
    $("verdict")?.scrollIntoView({ block: "center" });
  }

  // ---------- Views ----------
  function go(next, index) {
    view = next;
    confirming = false;
    if (index !== undefined && state.attempt) { state.attempt.current = index; save(); }
    render();
    window.scrollTo(0, 0);
    if (next === "exam" && state.attempt) $("stem")?.focus({ preventScroll: true });
  }

  function intro() {
    const missed = missedIds().length, off = waiting ? "disabled" : "";
    return `<div class="intro">
      <div>
        <h1>53 questions, one answer sheet</h1>
        <p class="lead">Practice for Claude Certified Developer – Foundations, in the original question order.</p>
        <div class="modes">
          <section class="mode"><h3>Study</h3><p>Check each answer as you go. You see the result, why every option is right or wrong, and the key concepts. No clock.</p><button type="button" class="primary" data-start="study" ${off}>Start studying</button></section>
          <section class="mode"><h3>Exam</h3><p>${MINUTES} minutes, no feedback until you submit. The clock keeps running if you leave the page.</p><button type="button" data-start="exam" ${off}>Start the timed exam</button></section>
          ${missed ? `<section class="mode"><h3>Second round</h3><p>Study only the questions you missed last time.</p><button type="button" data-start="missed">Retry ${missed} missed</button></section>` : ""}
        </div>
        ${waiting ? `<p class="muted" role="status">Looking for saved progress…</p>` : ""}
      </div>
      <ul class="rows">${DOMAINS.slice(1).map((name, i) => {
        const n = QUESTIONS.filter(q => q.domain === i + 1).length;
        return `<li><span>${name}</span><b>${n}</b><span class="dots" aria-hidden="true">${"<i></i>".repeat(n)}</span></li>`;
      }).join("")}</ul>
    </div>`;
  }

  function sheet(a) {
    const groups = DOMAINS.map((name, d) => {
      const items = a.order.map((id, i) => ({ id, i })).filter(x => BY_ID.get(x.id).domain === d);
      if (!items.length) return "";
      return `<h3>${d}. ${name}</h3><div class="ovals">${items.map(({ id, i }) => {
        const shown = revealed(a, id), done = complete(a, id), flagged = a.flagged.includes(id), here = i === a.current;
        const kind = shown ? (right(a, id) ? "right" : "miss") : done ? "marked" : "";
        const label = { right: "correct", miss: "missed", marked: "answered", "": "not answered" }[kind];
        return `<button type="button" class="bubble ${kind} ${here ? "here" : ""} ${flagged ? "flagged" : ""}" data-go="${i}" ${here ? 'aria-current="true"' : ""} aria-label="Question ${id}: ${label}${flagged ? ", flagged" : ""}">${id.split(".")[1]}</button>`;
      }).join("")}</div>`;
    }).join("");
    const legend = a.mode === "exam" && !a.submittedAt ? [["marked", "Answered"], ["", "Open"]] : [["right", "Correct"], ["miss", "Missed"], ["", "Open"]];
    return `<aside class="sheet" id="sheet" aria-label="Answer sheet">${groups}<p class="legend">${legend.map(([c, t]) => `<span><i class="bubble ${c}"></i>${t}</span>`).join("")}<span>Red underline: flagged</span></p></aside>`;
  }

  function question(a) {
    const id = a.order[a.current], q = BY_ID.get(id), n = NOTES[id];
    const mine = a.answers[id] || "", shown = revealed(a, id), last = a.current === a.order.length - 1;
    const options = q.options.map((text, i) => {
      const L = "ABCDE"[i], chosen = mine.includes(L), ok = n.answer.includes(L);
      if (!shown) {
        const full = q.pick > 1 && mine.length === q.pick && !chosen;
        return `<label class="option"><input type="${q.pick > 1 ? "checkbox" : "radio"}" name="option" id="option-${L}" value="${L}" ${chosen ? "checked" : ""} ${full ? "disabled" : ""}><span class="bubble">${L}</span><span>${esc(text)}</span></label>`;
      }
      const tag = [ok && "Correct answer", chosen && "Your answer"].filter(Boolean).join(", ");
      return `<div class="option ${ok ? "is-right" : chosen ? "is-wrong" : ""}"><span class="bubble ${ok ? "right" : chosen ? "miss" : ""}">${L}</span><span>${esc(text)}${tag ? `<b>${tag}</b>` : ""}${ok ? "" : `<span class="because">${esc(n.wrong[L])}</span>`}</span></div>`;
    }).join("");
    const half = shown && q.pick > 1 && !right(a, id) && [...mine].some(L => n.answer.includes(L));
    const feedback = shown ? `
      <h2 class="verdict ${right(a, id) ? "good" : "bad"}" id="verdict" tabindex="-1">${right(a, id) ? "Correct" : mine ? "Incorrect" : "Not answered"}</h2>
      ${half ? `<p>One of your two choices was right. Two-answer questions only count when both are.</p>` : ""}
      <p>${esc(n.why)}</p>
      <section class="keys"><h3>Key concepts to remember</h3><ul>${n.keys.map(k => `<li>${esc(k)}</li>`).join("")}</ul></section>
      ${n.today ? `<section class="today"><h3>In today's documentation</h3><p>${esc(n.today)}</p></section>` : ""}` : "";
    const study = a.mode === "study", ended = Boolean(a.submittedAt);
    const next = last ? "" : `<button type="button" id="next" class="${shown || !study ? "primary" : ""}" data-go="${a.current + 1}">Next question</button>`;
    return `<div class="desk"><article>
      <div class="qhead"><span>Question ${id}, ${esc(shown ? n.topic : DOMAINS[q.domain])}</span>
        <label class="flag"><input type="checkbox" id="flag" ${a.flagged.includes(id) ? "checked" : ""}> Flag for review</label></div>
      <h1 class="stem" id="stem" tabindex="-1">${esc(q.stem)}</h1>
      <p class="pick" id="pick">${q.pick > 1 ? "Select TWO answers" : "Select ONE answer"}</p>
      <div role="${shown ? "list" : q.pick > 1 ? "group" : "radiogroup"}" aria-labelledby="stem" aria-describedby="pick" id="options">${options.replaceAll('<div class="option', '<div role="listitem" class="option')}</div>
      ${feedback}
      <div class="actions">
        ${study && !shown ? `<button type="button" class="primary" id="check" ${complete(a, id) ? "" : "disabled"}>Check answer</button>` : ""}
        ${a.current ? `<button type="button" data-go="${a.current - 1}">Previous</button>` : ""}
        ${next}
        ${ended || !study ? `<button type="button" class="end ${last ? "primary" : ""}" data-view="progress">${ended ? "See results" : "Review and submit"}</button>` : ""}
      </div>
    </article>${sheet(a)}</div>`;
  }

  function progress() {
    const a = state.attempt;
    if (!a) return `<h1>No attempt yet</h1><p class="lead">Your results by domain appear here once you start.</p><button type="button" class="primary" data-view="exam">Choose a mode</button>${history()}`;
    if (examRunning()) {
      const done = a.order.filter(id => complete(a, id)).length, left = a.order.length - done;
      return `<h1>${left ? `${left} ${left === 1 ? "question" : "questions"} still open` : "Every question is answered"}</h1>
        <p>${done} of ${a.order.length} answered, ${a.flagged.length} flagged. Results appear after you submit.</p>
        <div class="actions"><button type="button" data-view="exam">Back to the exam</button>
        ${confirming ? `<button type="button" class="primary" id="submit">Yes, submit now</button><button type="button" id="cancel">Keep working</button>` : `<button type="button" class="primary" id="ask">Submit exam</button>`}</div>
        <h2>Answer sheet</h2>${sheet(a)}`;
    }
    const graded = a.order.filter(id => revealed(a, id)), ok = graded.filter(id => right(a, id)).length;
    const missed = graded.filter(id => !right(a, id));
    const ended = Boolean(a.submittedAt), pct = percent(ok, graded.length);
    const title = ended ? (pct >= TARGET ? `Above the ${TARGET}% target` : `Below the ${TARGET}% target`) : "Progress so far";
    const rows = DOMAINS.map((name, d) => {
      const all = a.order.filter(id => BY_ID.get(id).domain === d);
      if (!all.length) return "";
      const seen = all.filter(id => graded.includes(id)), good = seen.filter(id => right(a, id)).length, p = percent(good, seen.length);
      return `<div class="domain"><span>${name}</span><span class="bar" aria-hidden="true"><i class="${p < TARGET ? "low" : ""}" style="width:${p}%"></i><u></u></span><span>${seen.length ? `<b>${good}/${seen.length}</b> ${p}%` : `<span class="muted">0 of ${all.length}</span>`}</span></div>`;
    }).join("");
    const all = missedIds();
    return `<h1>${title}</h1>
      <div class="score"><div><b>${graded.length ? pct + "%" : "–"}</b>accuracy</div><div><b class="good">${ok}</b>correct</div><div><b class="bad">${missed.length}</b>missed</div><div><b>${a.order.length - graded.length}</b>to go</div></div>
      <div class="actions">
        ${ended ? "" : `<button type="button" class="primary" data-view="exam">Continue studying</button>`}
        ${ended && all.length ? `<button type="button" class="primary" data-start="missed">Retry ${all.length} missed</button>` : ""}
        ${ended ? `<button type="button" id="reset">New attempt</button>` : confirming ? `<button type="button" id="reset">Yes, discard this attempt</button><button type="button" id="cancel">Keep it</button>` : `<button type="button" id="ask">Start over</button>`}
      </div>
      <h2>By domain</h2>${rows}
      <p class="muted">The line marks ${TARGET}%, the level the question author suggests for every domain. The real exam reports a scaled score from 100 to 1000 with a pass mark of 720, and this percentage does not convert to it.</p>
      <h2>To review</h2>
      ${missed.length ? `<ul class="missed">${missed.map(id => `<li><button type="button" data-go="${a.order.indexOf(id)}"><b>${id}</b><span>${esc(NOTES[id].topic)}<br><span class="muted">You: ${[...(a.answers[id] || "none")].join(a.answers[id] ? ", " : "")}. Correct: ${[...NOTES[id].answer].join(", ")}.</span></span></button></li>`).join("")}</ul>` : `<p class="muted">Nothing missed so far.</p>`}
      ${history()}`;
  }
  function history() {
    if (!state.history.length) return "";
    return `<h2>Finished attempts</h2><table class="history"><thead><tr><th>Date</th><th>Mode</th><th>Correct</th><th></th></tr></thead><tbody>${[...state.history].reverse().map(h => `<tr><td>${esc(new Date(h.at).toLocaleDateString("en-GB", { day: "numeric", month: "short", year: "numeric" }))}</td><td>${h.mode === "exam" ? "Exam" : "Study"}</td><td>${h.correct}/${h.total}</td><td>${percent(h.correct, h.total)}%</td></tr>`).join("")}</tbody></table>`;
  }

  function concepts() {
    if (examRunning()) return `<h1>Key concepts</h1><p class="lead">Closed until you submit the exam, so they don't give answers away.</p><button type="button" class="primary" data-view="exam">Back to the exam</button>`;
    // In a study attempt, hide notes for questions that are still open in it.
    const a = state.attempt, open = id => a && !a.submittedAt && a.order.includes(id) && !revealed(a, id);
    const seen = QUESTIONS.filter(q => state.latest[q.id] && !open(q.id));
    const list = seen.filter(q => !onlyMissed || state.latest[q.id] === "w");
    if (!seen.length) return `<h1>Key concepts</h1><p class="lead">Each question you check adds its key concepts here, so this becomes your revision sheet.</p><button type="button" class="primary" data-view="exam">Go to the questions</button>`;
    return `<h1>Key concepts</h1><p class="lead">Your revision sheet: ${seen.length} of ${QUESTIONS.length} questions covered.</p>
      <div class="filters" role="group" aria-label="Filter"><button type="button" id="filter-all" aria-pressed="${!onlyMissed}">All (${seen.length})</button><button type="button" id="filter-missed" aria-pressed="${onlyMissed}">Missed (${seen.filter(q => state.latest[q.id] === "w").length})</button></div>
      ${list.length ? "" : `<p class="muted" style="margin-top:24px">Nothing missed so far.</p>`}
      ${DOMAINS.map((name, d) => {
        const items = list.filter(q => q.domain === d);
        return items.length ? `<h2>${name}</h2><div class="cards">${items.map(q => {
          const i = a ? a.order.indexOf(q.id) : -1;
          return `<section><h3>${q.id} ${esc(NOTES[q.id].topic)}</h3><ul>${NOTES[q.id].keys.map(k => `<li>${esc(k)}</li>`).join("")}</ul>${i >= 0 ? `<button type="button" data-go="${i}">Open question ${q.id}</button>` : ""}</section>`;
        }).join("")}</div>` : "";
      }).join("")}`;
  }

  function render() {
    const a = state.attempt;
    main.innerHTML = view === "progress" ? progress() : view === "concepts" ? concepts() : a ? question(a) : intro();
    for (const b of $("tabs").children) b.dataset.view === view ? b.setAttribute("aria-current", "page") : b.removeAttribute("aria-current");
    if (!a) $("tally").textContent = "";
    else if (examRunning()) $("tally").textContent = `${a.order.filter(id => complete(a, id)).length} of ${a.order.length} answered`;
    else {
      const graded = a.order.filter(id => revealed(a, id)), ok = graded.filter(id => right(a, id)).length;
      $("tally").innerHTML = `<span class="good">${ok} correct</span>, <span class="bad">${graded.length - ok} missed</span>, ${a.order.length - graded.length} to go`;
    }
    tick();
  }

  function tick() {
    const clock = $("clock");
    clock.hidden = !examRunning();
    if (clock.hidden) return;
    const left = state.attempt.endsAt - Date.now();
    if (left <= 0) return finish(state.attempt.endsAt);
    const s = Math.ceil(left / 1000), two = n => String(n).padStart(2, "0");
    clock.textContent = `${Math.floor(s / 3600)}:${two(Math.floor(s / 60) % 60)}:${two(s % 60)}`;
    clock.classList.toggle("low", left < 5 * 60000);
  }

  // ---------- Events ----------
  document.addEventListener("click", e => {
    const b = e.target.closest("button");
    if (!b || b.disabled) return;
    if (b.dataset.go !== undefined) go("exam", Number(b.dataset.go));
    else if (b.dataset.view) go(b.dataset.view);
    else if (b.dataset.start) b.dataset.start === "missed" ? start("study", missedIds()) : start(b.dataset.start);
    else if (b.id === "check") check(state.attempt.order[state.attempt.current]);
    else if (b.id === "ask" || b.id === "cancel") { confirming = b.id === "ask"; render(); ($("submit") || $("reset") || $("ask"))?.focus(); }
    else if (b.id === "submit") finish();
    else if (b.id === "reset") { state.attempt = null; save(); go("exam"); }
    else if (b.id === "filter-all" || b.id === "filter-missed") { onlyMissed = b.id === "filter-missed"; render(); $(b.id).focus(); }
  });
  main.addEventListener("change", e => {
    const a = state.attempt;
    if (!a) return;
    const id = a.order[a.current];
    if (e.target.id === "flag") {
      a.flagged = e.target.checked ? [...a.flagged, id] : a.flagged.filter(x => x !== id);
    } else if (e.target.name === "option") {
      const boxes = [...main.querySelectorAll("[name=option]")], picked = boxes.filter(x => x.checked);
      if (picked.length) a.answers[id] = picked.map(x => x.value).join("");
      else delete a.answers[id];
      if (BY_ID.get(id).pick > 1) for (const x of boxes) x.disabled = !x.checked && picked.length === 2;
      if ($("check")) $("check").disabled = !complete(a, id);
      if (examRunning()) $("tally").textContent = `${a.order.filter(i => complete(a, i)).length} of ${a.order.length} answered`;
    } else return;
    save();
    $("sheet").outerHTML = sheet(a); // refresh the sheet only, so the option keeps focus
  });

  render();
  setInterval(tick, 500);
  connect();
}
