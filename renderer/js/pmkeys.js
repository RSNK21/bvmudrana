/* BV Mudrana: the PageMaker 7 keyboard, key for key.
   Keys that mean one thing while typing and another while laying out are decided here, before the menu
   accelerators see them (menubar.js calls App.preAccel first). Also: Shift + menu-choice variants,
   Ctrl+click in the Styles, Colors and Master Pages palettes. */
(function () {
  const BV = window.BV, App = window.App, T = BV.Text;
  const UI = BV.UI;
  const $ = (id) => document.getElementById(id);
  const doc = () => App.doc;

  const modalOpen = () => !!document.querySelector('#modal-root .dlg') || ($('modal-root') && $('modal-root').children.length > 0);
  const ime = () => $('ime');
  const inText = () => App.sel && App.sel.kind === 'text' && document.activeElement === ime() && !modalOpen() && (!$('story-editor') || $('story-editor').hidden);
  const fieldEl = () => {
    const el = document.activeElement;
    if (!el || el === ime()) return null;
    if (el.tagName === 'TEXTAREA' || el.isContentEditable) return el;
    if (el.tagName === 'INPUT' && /^(text|search|)$/i.test(el.type || '')) return el;
    return null;
  };
  const inLayout = () => App.doc && !modalOpen() && !inText() && !fieldEl() && !(App.isFormField && App.isFormField(document.activeElement)) && (!$('welcome') || $('welcome').hidden);

  // ---------------------------------------------------------------- special characters (PageMaker 7 card)
  // [code, alt, ctrl, shift, character, name]
  const CHARS = [
    ['Digit8', 1, 0, 0, '•', 'bullet'],
    ['KeyR', 1, 0, 0, '®', 'registered'],
    ['KeyG', 1, 0, 0, '©', 'copyright'],
    ['Digit7', 1, 0, 0, '¶', 'paragraph mark'],
    ['Digit6', 1, 0, 0, '§', 'section mark'],
    ['BracketLeft', 1, 0, 0, '‘', 'opening single quote'],
    ['BracketRight', 1, 0, 0, '’', 'closing single quote'],
    ['BracketLeft', 1, 0, 1, '“', 'opening double quote'],
    ['BracketRight', 1, 0, 1, '”', 'closing double quote'],
    ['Minus', 1, 0, 0, '–', 'en dash'],
    ['Minus', 1, 0, 1, '—', 'em dash'],
    ['KeyN', 0, 1, 1, ' ', 'en space'],
    ['KeyM', 0, 1, 1, ' ', 'em space'],
    ['KeyT', 0, 1, 1, ' ', 'thin space'],
    ['Space', 1, 1, 0, ' ', 'fixed (nonbreaking) space'],
    ['Minus', 1, 1, 0, '‑', 'nonbreaking hyphen'],
    ['Slash', 1, 1, 0, '⁄', 'nonbreaking slash'],
    ['Quote', 1, 1, 0, "'", 'straight foot mark'],
    ['Quote', 1, 1, 1, '"', 'straight inch mark'],
  ];
  const charFor = (e) => {
    const c = CHARS.find(([code, a, c2, s]) => code === e.code && !!e.altKey === !!a && !!(e.ctrlKey || e.metaKey) === !!c2 && !!e.shiftKey === !!s);
    return c ? c[4] : null;
  };
  App.PM_CHARS = CHARS;

  // ---------------------------------------------------------------- caret moves by sentence and story
  const SENT_END = /[.!?।॥]["'’”)\]]*\s+/g;
  function sentenceBounds(text) {
    const b = [0];
    let m;
    SENT_END.lastIndex = 0;
    while ((m = SENT_END.exec(text))) b.push(m.index + m[0].length);
    if (b[b.length - 1] !== text.length) b.push(text.length);
    return b;
  }
  function setCaret(f, extend) {
    App.sel = { kind: 'text', sid: App.sel.sid, a: extend ? App.sel.a : { ...f }, f };
    App.typingAttrs = null;
    App.render();
    App.ensureCaretVisible && App.ensureCaretVisible();
  }
  function moveSentence(dir, extend) {
    const st = doc().stories[App.sel.sid];
    let { p, o } = App.sel.f;
    const text = T.paraText(st.paras[p]);
    const b = sentenceBounds(text);
    if (dir < 0) {
      const prev = [...b].reverse().find((x) => x < o);
      if (prev !== undefined) return setCaret({ p, o: prev }, extend);
      if (p > 0) { const t2 = T.paraText(st.paras[p - 1]); const b2 = sentenceBounds(t2); return setCaret({ p: p - 1, o: b2[Math.max(0, b2.length - 2)] }, extend); }
      return setCaret({ p, o: 0 }, extend);
    }
    let next = b.find((x) => x > o);
    if (next !== undefined) {
      // stop before the spaces that follow the full stop
      while (next > o + 1 && /\s/.test(text[next - 1])) next--;
      if (next > o) return setCaret({ p, o: next }, extend);
    }
    if (p < st.paras.length - 1) return setCaret({ p: p + 1, o: 0 }, extend);
    return setCaret({ p, o: text.length }, extend);
  }
  const moveStory = (dir, extend) => { const st = doc().stories[App.sel.sid]; setCaret(dir < 0 ? { p: 0, o: 0 } : T.storyEnd(st), extend); };

  // ---------------------------------------------------------------- type sizes
  const STD_SIZES = [6, 7, 8, 9, 10, 11, 12, 14, 18, 24, 30, 36, 48, 60, 72];
  function stepStdSize(dir) {
    const c = App.currentParaProps && App.currentParaProps();
    if (!c) return UI.status('Click into text first.');
    const cur = c.cp.size || 12;
    const nx = dir > 0 ? STD_SIZES.find((s) => s > cur + 0.01) : [...STD_SIZES].reverse().find((s) => s < cur - 0.01);
    if (!nx) return UI.status(`${cur} pt is already the ${dir > 0 ? 'largest' : 'smallest'} standard size.`);
    App.applyChar({ size: nx });
    UI.status(`Type size ${nx} pt`, 1500);
  }

  // ---------------------------------------------------------------- tools
  const TOOLS = { F1: ['pointer', 'text'], F2: ['rotate', 'crop'], F3: ['line', 'cline'], F4: ['rect', 'rframe'], F5: ['ellipse', 'eframe'], F6: ['polygon', 'pframe'], F7: ['hand', 'zoom'] };
  App.PM_TOOL_KEYS = TOOLS;

  // ---------------------------------------------------------------- palettes (Tab / Shift+Tab)
  let hiddenPalettes = null;
  function togglePalettes(keepTools) {
    if (hiddenPalettes) {
      for (const id of hiddenPalettes) if ($(id)) App.showPanel(id, true);
      hiddenPalettes = null;
      return UI.status('Palettes shown.', 1200);
    }
    hiddenPalettes = [...document.querySelectorAll('.fpanel')].filter((el) => !el.hidden && el.id && !(keepTools && el.id === 'pal-tools')).map((el) => el.id);
    for (const id of hiddenPalettes) App.showPanel(id, false);
    UI.status(keepTools ? 'Palettes hidden (except the toolbox). Shift+Tab brings them back.' : 'Palettes hidden. Tab brings them back.', 2500);
  }

  // ---------------------------------------------------------------- power paste and layer select
  function powerPaste() {
    if (!App.clipItems) return native.menuRole('paste');
    const base = App.clipItems;
    App.clipItems = JSON.parse(JSON.stringify(base));
    // pasteItems nudges copies on the same page by 9 pt; power paste puts them exactly where they were
    for (const it of App.clipItems.items) if (App.placementOf(it.page)) { it.x -= 9; it.y -= 9; }
    try { App.pasteItems(); } finally { App.clipItems = base; }
    UI.status('Power paste: placed at the original position.', 1500);
  }
  function selectLayer() {
    const d = doc();
    App.setTool('pointer');
    const L = d.activeLayer || (d.layers[0] && d.layers[0].id);
    const ids = App.visibleItems().filter((v) => (v.it.layer || 'L1') === L && !BV.layerOf(d, v.it).locked).map((v) => v.it.id);
    App.sel = ids.length ? { kind: 'items', ids } : { kind: 'none' };
    App.render();
    const ly = d.layers.find((l) => l.id === L);
    UI.status(`${ids.length} object${ids.length === 1 ? '' : 's'} selected on layer “${ly ? ly.name : L}”.`, 2000);
  }
  async function insertPageAfter() {
    const cur = BV.spreads(doc())[App.view.spread] || [0];
    App.checkpoint();
    const at = cur[cur.length - 1] + 1;
    doc().pages.splice(at, 0, BV.newPage(doc()));
    App.changed();
    App.gotoPage(at);
    UI.status('Page inserted after the current page.', 1500);
  }
  function cycleUnits() {
    const keys = Object.keys(BV.UNITS);
    const S = doc().setup;
    const nu = keys[(keys.indexOf(S.units) + 1) % keys.length];
    App.checkpoint();
    S.units = nu;
    App.changed();
    UI.status('Measurements in ' + BV.UNIT_LABEL[nu], 1500);
  }
  function focusControl(toggleMode) {
    if ($('pal-control') && $('pal-control').hidden) App.showPanel('pal-control', true);
    if (toggleMode) {
      App.controlMode = App.controlMode === 'para' ? 'char' : 'para';
      try { App.store.set('controlMode', App.controlMode); } catch (_) {}
      App.syncControls && App.syncControls();
      return UI.status(App.controlMode === 'para' ? 'Control palette: paragraph view' : 'Control palette: character view', 1200);
    }
    const f = $('pal-control') && [...$('pal-control').querySelectorAll('input,select')].find((x) => x.offsetParent);
    if (f) { f.focus(); if (f.select) f.select(); }
  }

  // ---------------------------------------------------------------- the key handler
  App.preAccel = function (e) {
    if (e.isComposing || e.key === 'Process') return false;
    const ctrl = e.ctrlKey || e.metaKey, alt = e.altKey, shift = e.shiftKey, code = e.code, k = e.key;

    // special characters: in text, and in any text box (Find/Change, story editor ...)
    const ch = charFor(e);
    if (ch) {
      if (inText()) { App.insertText(ch); return true; }
      const f = fieldEl();
      if (f) { document.execCommand('insertText', false, ch); return true; }
    }
    // tools: Shift+F1..F7, Shift+Alt+F1..F7 (PageMaker 7), anywhere except text boxes and dialogs
    if (shift && !ctrl && TOOLS[k] && !modalOpen() && !fieldEl()) {
      if (App.sel.kind === 'text' && App.leaveText) App.leaveText();
      App.setTool(TOOLS[k][alt ? 1 : 0]);
      return true;
    }
    if (modalOpen()) return false;

    // anywhere in a publication
    if (App.doc && !fieldEl()) {
      if (ctrl && alt && shift && code === 'KeyG') { insertPageAfter(); return true; }
      if (ctrl && alt && shift && code === 'KeyK') { App.toggleKeyboard && App.toggleKeyboard(); return true; }
      if (ctrl && shift && !alt && k === 'F12') { App.render(); UI.status('Screen redrawn.', 1000); return true; }
      if (alt && !ctrl && !shift && k === 'Backspace') { App.command('undo'); return true; }
      if (ctrl && !alt && code === 'Backquote') { focusControl(shift); return true; }
      if (ctrl && alt && !shift && code === 'KeyM') { cycleUnits(); return true; }
      if (!ctrl && !alt && !shift && k === 'F10') { App.command('preview'); return true; }
    }

    if (inText()) {
      // kerning: Alt+Left/Right 1/100 em, Ctrl+Alt+Left/Right 1/25 em
      if (alt && !shift && (k === 'ArrowLeft' || k === 'ArrowRight')) { App.kern((k === 'ArrowRight' ? 1 : -1) * (ctrl ? 0.04 : 0.01)); return true; }
      if (ctrl && alt && !shift && code === 'KeyK') {
        if (!T.cmp(App.sel.a, App.sel.f)) { UI.status('Select the text whose manual kerning should be cleared.'); return true; }
        App.command('clearKern'); UI.status('Manual kerning cleared.', 1200); return true;
      }
      if (ctrl && alt && shift && (code === 'Period' || code === 'Comma')) { stepStdSize(code === 'Period' ? 1 : -1); return true; }
      if (ctrl && !alt && (k === 'Home' || k === 'End')) { moveSentence(k === 'Home' ? -1 : 1, shift); return true; }
      if (ctrl && alt && (k === 'Home' || k === 'End')) { moveStory(k === 'Home' ? -1 : 1, shift); return true; }
      if (ctrl && !alt && (code === 'Numpad9' || code === 'Numpad3')) { moveStory(code === 'Numpad9' ? -1 : 1, shift); return true; }
      if (ctrl && shift && !alt && code === 'KeyY') { App.command('indexEntry', 'quick'); return true; }
      return false;
    }

    if (inLayout()) {
      if (k === 'Tab' && !ctrl && !alt && (document.activeElement === document.body || !document.activeElement || ($('board') && $('board').contains(document.activeElement)))) { togglePalettes(shift); return true; }
      if (shift && !ctrl && !alt && k === 'Delete') { native.menuRole('cut'); return true; }
      if (ctrl && !shift && !alt && k === 'Insert') { native.menuRole('copy'); return true; }
      if (shift && !ctrl && !alt && k === 'Insert') { native.menuRole('paste'); return true; }
      if (ctrl && alt && !shift && code === 'KeyV') { powerPaste(); return true; }
      if (ctrl && alt && !shift && code === 'KeyA') { selectLayer(); return true; }
    }
    return false;
  };

  // ---------------------------------------------------------------- Shift (and Ctrl+Shift) + menu choice
  async function saveAll() {
    if (!App.tabCount || !App.curTab) return App.command('save');
    const here = App.curTab();
    let n = 0;
    for (let i = 0; i < App.tabCount(); i++) {
      App.switchTab(i);
      if (App.dirty) { await App.command('save'); n++; }
    }
    App.switchTab(here);
    UI.status(n ? `Saved ${n} publication${n === 1 ? '' : 's'}.` : 'Everything was already saved.', 2000);
  }
  async function closeAll() {
    if (!App.closeTab) return App.command('close');
    for (let n = App.tabCount(); n > 0; n--) if (!(await App.closeTab(App.tabCount() - 1))) return;
  }
  async function revertMiniSave() {
    if (!window.native || !native.autosaveRead) return;
    const content = await native.autosaveRead(App.autosaveId).catch(() => null);
    if (!content) return UI.alert('There is no automatic copy of this publication yet. BV Mudrana keeps one every few minutes while you work.');
    if (!(await UI.confirm('Go back to the last automatic copy (mini-save)? Changes since then will be lost.', 'Revert'))) return;
    const fp = App.filePath, name = App.docName;
    App.setDoc(BV.deserialize(content), fp);
    App.docName = name;
    App.setDirty(true);
    UI.status('Reverted to the last mini-save.', 2000);
  }
  async function openCopy(p) {
    const d = await native.openPath(p);
    await App.openContent(d);
    App.filePath = null;
    App.docName = (App.docName || 'Publication') + ' copy';
    App.setDirty(true);
    UI.status('Opened a copy. Save it under a new name.', 2500);
  }
  let pageShow = 0;
  function viewAllPages() {
    const n = doc().pages.length;
    let i = 0;
    const stop = () => { clearInterval(pageShow); pageShow = 0; window.removeEventListener('keydown', stop, true); window.removeEventListener('mousedown', stop, true); UI.status('', 0); };
    if (pageShow) return stop();
    window.addEventListener('keydown', stop, true);
    window.addEventListener('mousedown', stop, true);
    App.gotoPage(0);
    UI.status('Showing every page in turn. Press any key or click to stop.');
    pageShow = setInterval(() => { i++; if (i >= n) return stop(); App.gotoPage(i); }, 1400);
  }
  const SHIFT_MENU = {
    save: saveAll,
    close: closeAll,
    revert: revertMiniSave,
    recent: (arg) => openCopy(arg),
    gotoPage: viewAllPages,
    mask: async () => { await App.command('mask'); return App.command('group'); },
    unmask: async () => { await App.command('ungroup'); return App.command('unmask'); },
    pasteMultiple: () => App.command('pasteMultiple', 'quick'),
  };
  App.whenReady && App.whenReady.then(() => {
    const syncOpt = () => { try { native.menuState({ optical: !!(App.doc && App.doc.setup.optical) }); } catch (_) {} };
    for (const fn of ['setDoc', 'switchTab']) {
      const f0 = App[fn];
      if (f0) App[fn] = function (...a) { const r = f0.apply(this, a); syncOpt(); return r; };
    }
    syncOpt();
    const cmd = App.command;
    App.command = function (c, arg) {
      const m = App.menuMods;
      if (m && Date.now() - m.at < 1500) {
        App.menuMods = null;
        if (m.ctrl && m.shift && c === 'hyphenation' && App.f8 && App.f8.reflowAll) { App.f8.reflowAll(); App.render(); return UI.status('All stories recomposed.', 2000); }
        if (m.shift && SHIFT_MENU[c]) return SHIFT_MENU[c](arg);
      }
      if (c === 'toggleOptical' && App.doc) {
        App.checkpoint();
        App.doc.setup.optical = !App.doc.setup.optical;
        App.changed();
        native.menuState({ optical: !!App.doc.setup.optical });
        return UI.status(App.doc.setup.optical ? 'Optical margin alignment on: quotes, stops and hyphens hang into the margin so the edge looks straight.' : 'Optical margin alignment off.', 3000);
      }
      if (c === 'openLogFolder') return native.openLogFolder && native.openLogFolder();
      if (c === 'reportProblem') return reportProblem();
      return cmd.call(this, c, arg);
    };
  });

  async function reportProblem() {
    const tail = (native.logTail && (await native.logTail().catch(() => ''))) || '';
    const esc = (t) => String(t).replace(/[&<>]/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;' }[c]));
    const r = await UI.dialog({
      title: 'Report a Problem',
      width: 600,
      html: `<p class="note" style="color:var(--ink)">Tell us what you were doing and what went wrong. If a file would not open, attach the file too. The last lines of BV Mudrana's log are below; copy them into the report.</p>
        <pre style="white-space:pre-wrap;font-size:11px;max-height:220px;overflow:auto;background:var(--panel2,#0002);padding:6px">${esc(tail.slice(-6000) || '(the log is empty)')}</pre>`,
      buttons: [{ label: 'Open the Issues Page', value: 'web', primary: true }, { label: 'Open Log Folder', value: 'log' }, { label: 'Close', value: null }],
    });
    if (!r) return;
    if (r.value === 'log') return native.openLogFolder();
    if (r.value === 'web' && native.openUrl) return native.openUrl('https://github.com/RSNK21/bvmudrana/issues/new');
  }

  // ---------------------------------------------------------------- Ctrl+click in the palettes
  document.addEventListener('click', (e) => {
    if (!(e.ctrlKey || e.metaKey) || !e.target.closest) return;
    const li = e.target.closest('#style-list li, #color-list li, #master-list li');
    if (!li) return;
    e.preventDefault(); e.stopImmediatePropagation();
    const list = li.parentElement.id;
    if (list === 'style-list') return App.editStyle(li.dataset.name, false);
    if (list === 'color-list') { const n = li.dataset.name; return App.editColor(!n || /^\[?(None|Black|Registration|Paper)\]?$/.test(n) ? null : n); }
    if (list === 'master-list') {
      const m = li.dataset.m;
      if (m === 'none') return App.command('newMaster');
      return App.gotoSpread(0, m === '' ? true : m);
    }
  }, true);
})();
