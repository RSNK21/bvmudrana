/* BV Mudrana: safety net for opening and placing files.
   - every publication is checked and repaired before it is shown (no NaN positions, no negative boxes,
     no text blocks without a story, no stories pointing at missing blocks)
   - errors go to the log file (Help > Open Log Folder) and the person sees a plain message */
(function () {
  const BV = window.BV, App = window.App;
  const UI = BV.UI;
  const esc = (s) => String(s).replace(/[&<>"]/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));

  // events can come from text nodes or the document itself, which have no .closest()
  if (!Text.prototype.closest) Text.prototype.closest = function (s) { return this.parentElement ? this.parentElement.closest(s) : null; };
  if (!Document.prototype.closest) Document.prototype.closest = function () { return null; };

  const log = (level, msg) => { try { if (window.native && native.log) native.log(level, String(msg).slice(0, 4000)); } catch (_) {} };
  App.log = log;
  window.addEventListener('error', (e) => log('ERROR', `${e.message} @${(e.filename || '').split('/').pop()}:${e.lineno}:${e.colno}${e.error && e.error.stack ? '\n' + e.error.stack : ''}`));
  window.addEventListener('unhandledrejection', (e) => log('ERROR', 'promise: ' + ((e.reason && (e.reason.stack || e.reason.message)) || e.reason)));

  // ------------------------------------------------------------------ repair a publication
  const num = (v, d = 0) => (typeof v === 'number' && isFinite(v) ? v : d);
  BV.repairDoc = function (doc) {
    const fixes = [];
    if (!doc || typeof doc !== 'object') return fixes;
    doc.items = doc.items || {};
    doc.stories = doc.stories || {};
    doc.pages = Array.isArray(doc.pages) && doc.pages.length ? doc.pages : [BV.newPage(doc)];
    doc.styles = doc.styles && Object.keys(doc.styles).length ? doc.styles : BV.defaultStyles();
    if (!Array.isArray(doc.colors) || !doc.colors.length) doc.colors = BV.defaultColors();
    if (!Array.isArray(doc.layers) || !doc.layers.length) doc.layers = [{ id: 'L1', name: 'Default', visible: true, locked: false, color: '#4a6cf7' }];
    const S = doc.setup || (doc.setup = {});
    if (!(S.w > 0) || !(S.h > 0)) { S.w = num(S.w) > 0 ? S.w : 595.3; S.h = num(S.h) > 0 ? S.h : 841.9; fixes.push('page size'); }
    S.margins = S.margins || {};
    for (const k of ['top', 'bottom', 'inside', 'outside']) {
      const v = num(S.margins[k], 36);
      S.margins[k] = Math.max(0, Math.min(v, (k === 'top' || k === 'bottom' ? S.h : S.w) * 0.45));
    }
    if (!(S.startPage >= 0)) S.startPage = 1;
    const pageIds = new Set(doc.pages.map((p) => p.id));
    const masterRefs = new Set(['ML', 'MR']);
    for (const m of doc.masters || []) { if (m && m.id) { masterRefs.add(m.id); masterRefs.add(m.id + 'L'); masterRefs.add(m.id + 'R'); } }
    const layerIds = new Set(doc.layers.map((l) => l.id));
    for (const [id, it] of Object.entries(doc.items)) {
      if (!it || typeof it !== 'object') { delete doc.items[id]; fixes.push('empty item'); continue; }
      it.id = id;
      for (const k of ['x', 'y', 'w', 'h']) if (!isFinite(it[k])) { it[k] = 0; fixes.push('position'); }
      if (it.type !== 'line') {
        if (it.w < 0) { it.x += it.w; it.w = -it.w; }
        if (it.h < 0) { it.y += it.h; it.h = -it.h; }
        if (it.type === 'text' && it.w < 2) it.w = 2;
        if (it.type === 'text' && it.h < 2) it.h = 2;
      }
      if (!pageIds.has(it.page) && !masterRefs.has(it.page) && !/^M/.test(String(it.page))) { delete doc.items[id]; fixes.push('item on a missing page'); continue; }
      if (it.layer && !layerIds.has(it.layer)) it.layer = doc.layers[0].id;
      if (it.type === 'text') {
        const st = doc.stories[it.storyId];
        if (!st) {
          const ns = BV.newStory(doc);
          ns.frames.push(id);
          it.storyId = ns.id;
          fixes.push('text block without text');
        } else if (!st.frames.includes(id)) st.frames.push(id);
      }
      if (it.type === 'image' && it.src != null && typeof it.src !== 'string') { it.src = null; fixes.push('picture data'); }
    }
    for (const [id, st] of Object.entries(doc.stories)) {
      if (!st || typeof st !== 'object') { delete doc.stories[id]; continue; }
      st.id = id;
      st.frames = (st.frames || []).filter((f, i, a) => doc.items[f] && doc.items[f].type === 'text' && a.indexOf(f) === i);
      for (const f of st.frames) doc.items[f].storyId = id;
      if (!Array.isArray(st.paras) || !st.paras.length) st.paras = [{ style: Object.keys(doc.styles)[0], runs: [{ t: '' }] }];
      for (const p of st.paras) {
        if (!Array.isArray(p.runs) || !p.runs.length) p.runs = [{ t: '' }];
        for (const r of p.runs) if (typeof r.t !== 'string') r.t = r.t == null ? '' : String(r.t);
        if (p.style && !doc.styles[p.style]) p.style = Object.keys(doc.styles)[0];
      }
    }
    if (fixes.length) log('INFO', 'repaired publication: ' + [...new Set(fixes)].join(', '));
    return fixes;
  };
  const setDoc = App.setDoc;
  App.setDoc = function (doc, ...rest) {
    try { BV.repairDoc(doc); } catch (e) { log('ERROR', 'repairDoc: ' + (e.stack || e)); }
    return setDoc.call(this, doc, ...rest);
  };

  // ------------------------------------------------------------------ plain error messages with details
  App.showError = function (title, err, hint) {
    const msg = String((err && err.message) || err || 'Unknown problem');
    log('ERROR', `${title}: ${(err && err.stack) || msg}`);
    return UI.dialog({
      title,
      width: 560,
      html: `<p class="note" style="color:var(--ink)">${esc(hint || 'Something went wrong.')}</p>
        <details style="margin-top:8px"><summary style="cursor:pointer">Details for a bug report</summary><pre style="white-space:pre-wrap;font-size:11px;max-height:180px;overflow:auto;margin:6px 0 0">${esc((err && err.stack) || msg)}</pre></details>
        <p class="note">The details are also kept in BV Mudrana's log file: Help > Open Log Folder.</p>`,
      buttons: [{ label: 'OK', value: 'ok', primary: true }, { label: 'Open Log Folder', value: 'log' }],
    }).then((r) => { if (r && r.value === 'log' && native.openLogFolder) native.openLogFolder(); });
  };
  const wrap = (name, title, hint) => {
    const fn = App[name];
    if (!fn) return;
    App[name] = async function (...a) {
      try { return await fn.apply(this, a); }
      catch (e) {
        UI.status('');
        const what = a[0] && (a[0].name || a[0].path) ? `“${a[0].name || a[0].path}”` : 'this file';
        return App.showError(title, e, hint.replace('$F', what));
      }
    };
  };
  wrap('importPageMaker', 'Could not open the PageMaker file', 'BV Mudrana read $F but could not build the pages from it. The original file has not been changed. Please send the details below (or the log file) with the file, so it can be fixed.');
  wrap('openContent', 'Could not open the file', 'BV Mudrana could not open $F. The original file has not been changed.');
  App.whenReady && App.whenReady.then(() => {
    // functions added after this file loaded
    const cmd = App.command;
    App.command = async function (c, arg) {
      try { return await cmd.call(this, c, arg); }
      catch (e) { return App.showError('Something went wrong', e, `The command “${c}” stopped with an error. Your publication is still open; save it under a new name to be safe.`); }
    };
  });
})();
