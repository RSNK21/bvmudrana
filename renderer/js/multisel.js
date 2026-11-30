/* BV Mudrana: several separate pieces of text selected at once, as in Word.
   Select some text, hold Ctrl and drag across more (or Ctrl+double-click a word, or Ctrl+click a sentence).
   The pieces may be in different text blocks and stories.
   App.sel.extra holds the earlier pieces as {sid, a, f}; App.sel.sid / a / f is the newest one. */
(function () {
  const BV = window.BV, App = window.App, T = BV.Text, UI = BV.UI;
  const doc = () => App.doc;
  // every piece, in reading order within each story: [{sid, a, f}]
  const ranges = () => {
    const s = App.sel;
    if (!s || s.kind !== 'text') return [];
    const all = [...(s.extra || []), { sid: s.sid, a: s.a, f: s.f }]
      .map((r) => { const sid = r.sid || s.sid; const [a, f] = T.order(r.a, r.f); return { sid, a, f }; })
      .filter((r) => doc().stories[r.sid] && T.cmp(r.a, r.f) !== 0);
    return all.sort((x, y) => (x.sid === y.sid ? T.cmp(x.a, y.a) : x.sid < y.sid ? -1 : 1));
  };
  const multi = () => App.sel && App.sel.kind === 'text' && App.sel.extra && App.sel.extra.length > 0;
  const storiesOf = (rs) => [...new Set(rs.map((r) => r.sid))];
  App.textRanges = ranges;

  // the sentence around a position (for Ctrl+click)
  App.sentenceAt = function (sid, pos) {
    const st = doc().stories[sid];
    if (!st) return null;
    const text = T.paraText(st.paras[pos.p]);
    if (!text.length) return null;
    const re = /[.!?।॥]["'’”)\]]*\s+/g;
    let a = 0, m;
    let b = text.length;
    while ((m = re.exec(text))) { const end = m.index + m[0].length; if (end <= pos.o) a = end; else { b = end; break; } }
    return { a: { p: pos.p, o: a }, f: { p: pos.p, o: b } };
  };

  // called by the text tool on Ctrl+mouse down: keep what is selected now as one more piece
  App.keepSelectionPiece = function () {
    const s = App.sel;
    if (!s || s.kind !== 'text') return [];
    const extra = (s.extra || []).map((r) => ({ sid: r.sid || s.sid, a: { ...r.a }, f: { ...r.f } }));
    if (T.cmp(s.a, s.f) !== 0) extra.push({ sid: s.sid, a: { ...s.a }, f: { ...s.f } });
    return extra;
  };

  // draw every piece
  const draw = App.textSelectionSVG;
  App.textSelectionSVG = function (px) {
    let s = draw.call(this, px);
    if (!multi()) return s;
    const keep = App.sel;
    try {
      for (const r of keep.extra) { App.sel = { kind: 'text', sid: r.sid || keep.sid, a: r.a, f: r.f }; s += draw.call(this, px); }
    } finally { App.sel = keep; }
    return s;
  };

  // character and paragraph formatting go to every piece
  const applyChar = App.applyChar;
  App.applyChar = function (attrs) {
    if (!multi()) return applyChar.call(this, attrs);
    if (attrs.font && App.ensureFonts) App.ensureFonts([attrs.font]);
    const rs = ranges();
    App.checkpoint();
    for (const r of rs) T.applyChar(doc().stories[r.sid], r.a, r.f, attrs);
    for (const sid of storiesOf(rs)) App.markStory(sid);
    App.changed();
    App.focusIME();
  };
  const applyPara = App.applyPara;
  App.applyPara = function (key, value) {
    if (!multi()) return applyPara.call(this, key, value);
    const rs = ranges();
    App.checkpoint();
    for (const r of rs) T.setParaOv(doc().stories[r.sid], r.a.p, r.f.p, key, value);
    for (const sid of storiesOf(rs)) App.markStory(sid);
    App.changed();
    App.focusIME();
  };
  const applyStyle = App.applyStyle;
  if (applyStyle) App.applyStyle = function (name) {
    if (!multi()) return applyStyle.call(this, name);
    const rs = ranges();
    App.checkpoint();
    for (const r of rs) { const st = doc().stories[r.sid]; for (let p = r.a.p; p <= r.f.p; p++) st.paras[p].style = name; }
    for (const sid of storiesOf(rs)) App.markStory(sid);
    App.changed();
    App.focusIME();
  };

  const plainOf = (r) => T.plain(T.extract(doc().stories[r.sid], r.a, r.f)).replace(/\u2028/g, '\n').replace(/\uE000/g, '#');
  function deleteAll() {
    const rs = ranges();
    App.checkpoint();
    // from the end of each story backwards, so earlier positions stay valid
    for (let i = rs.length - 1; i >= 0; i--) T.deleteRange(doc().stories[rs[i].sid], rs[i].a, rs[i].f);
    const last = rs[rs.length - 1] || { sid: App.sel.sid, a: App.sel.f };
    App.sel = { kind: 'text', sid: last.sid, a: { ...last.a }, f: { ...last.a } };
    for (const sid of storiesOf(rs)) App.markStory(sid);
    App.changed();
  }
  App.multiSelection = multi;
  // copy / cut all pieces, one per line
  const onClip = (e, cut) => {
    if (!multi() || (App.isFormField && App.isFormField(document.activeElement))) return;
    e.clipboardData.setData('text/plain', ranges().map(plainOf).join('\n'));
    e.preventDefault();
    e.stopImmediatePropagation();
    if (cut) deleteAll();
    UI.status(cut ? 'Cut the selected pieces.' : 'Copied the selected pieces, one per line.', 2000);
  };
  document.addEventListener('copy', (e) => onClip(e, false), true);
  document.addEventListener('cut', (e) => onClip(e, true), true);
  // Delete / Backspace remove every piece; typing replaces the newest piece only (as Word does);
  // arrows and Escape go back to one cursor
  document.addEventListener('keydown', (e) => {
    if (!multi() || e.isComposing || document.querySelector('#modal-root .dlg')) return;
    if ((e.key === 'Delete' || e.key === 'Backspace') && !e.ctrlKey && !e.altKey) { e.preventDefault(); e.stopImmediatePropagation(); deleteAll(); return; }
    if (e.key === 'Escape' || /^Arrow|^Home$|^End$|^Page/.test(e.key) || (e.key.length === 1 && !e.ctrlKey && !e.metaKey && !e.altKey)) { App.sel.extra = []; }
  }, true);
})();
