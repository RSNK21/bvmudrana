/* BV Mudrana: PageMaker text blocks kept as they were.
   A PageMaker publication says exactly which text sits in which text block. When the text comes
   out a little longer here (a stand-in font, Nudi converted to Unicode), it must not push into the
   next block, or every later page drifts. Layout keeps each block's text in its block
   (doc.setup.keepBlocks, see layout.js) and App.fitStories tightens only the blocks that overflow. */
(function () {
  const BV = window.BV, App = window.App, UI = BV.UI;
  const doc = () => App.doc;

  // paragraph groups between PageMaker block anchors: [{p0, p1, f0, f1}]
  function groupsOf(st) {
    const anchors = [{ q: 0, f: 0 }];
    if (doc().setup.keepBlocks) st.paras.forEach((pa, q) => { if (q > 0 && pa.ov && pa.ov.frameStart != null) anchors.push({ q, f: pa.ov.frameStart }); });
    return anchors.map((a, i) => ({ p0: a.q, p1: i + 1 < anchors.length ? anchors[i + 1].q : st.paras.length, f0: a.f, f1: i + 1 < anchors.length ? anchors[i + 1].f - 1 : st.frames.length - 1 }));
  }
  function badGroups(st, L, groups) {
    const over = new Set(Object.keys(L.localOver || {}).map((id) => st.frames.indexOf(id)));
    return groups.filter((g, i) => (i === groups.length - 1 && L.overflow) || [...over].some((f) => f >= g.f0 && f <= g.f1));
  }
  const refresh = (st, g) => { for (let q = g.p0; q < g.p1; q++) st.paras[q].runs = st.paras[q].runs.slice(); };
  const setWidth = (st, g, w) => {
    for (let q = g.p0; q < g.p1; q++) for (const r of st.paras[q].runs) {
      if (r._w0 === undefined) r._w0 = r.width || 100;
      const v = Math.round(r._w0 * w / 100);
      if (v === 100) delete r.width; else r.width = v;
    }
    refresh(st, g);
  };
  const clean = (st) => { for (const pa of st.paras) for (const r of pa.runs) delete r._w0; };

  App.fitStories = function (stories, minW = 85) {
    let fitted = 0, still = 0;
    for (const st of stories) {
      if (!st.frames.length || App.isMasterStory(st)) continue;
      let L = App.layoutFor(st);
      if (!L.overflow && !L.hasLocalOver) continue;
      const groups = groupsOf(st);
      let bad = badGroups(st, L, groups);
      const w = new Map(bad.map((g) => [g, 100]));
      const steps = [98, 96, 94, 92, 90, 88, 86, minW];
      for (const step of steps) {
        if (!bad.length) break;
        for (const g of bad) { w.set(g, step); setWidth(st, g, step); }
        App.markStory(st.id);
        L = App.layoutFor(st);
        bad = badGroups(st, L, groups);
      }
      // a block that would need more than that is left as it was (red mark), not squashed
      for (const g of bad) setWidth(st, g, 100);
      clean(st);
      App.markStory(st.id);
      if (bad.length) still++; else if (w.size) fitted++;
    }
    App.markAll();
    return { fitted, still };
  };

  // a red mark on every block whose own text does not fit (also when it is not selected)
  App.overlayHooks = App.overlayHooks || [];
  App.overlayHooks.push((p, s, px) => {
    const d = doc();
    if (!d || !d.setup.keepBlocks || document.body.classList.contains('preview-mode')) return '';
    let out = '';
    for (const it of BV.itemsOnPage(d, p.ref)) {
      if (it.type !== 'text') continue;
      const st = d.stories[it.storyId];
      if (!st || st.frames.length < 2) continue;
      const L = App.layoutFor(st);
      if (!L.localOver || !L.localOver[it.id]) continue;
      const cx = it.x + it.w / 2, y = it.y + it.h;
      out += `<path d="M${cx - 6 * px} ${y + 3 * px} h${12 * px} l${-6 * px} ${8 * px}z" fill="#e01b1b"><title>Text left over in this block (as kept from PageMaker). Tighten or shorten it, or turn off Layout > Keep PageMaker Text Blocks.</title></path>`;
    }
    return out;
  });

  App.whenReady.then(() => {
    const sync = () => { try { native.menuState({ keepBlocks: !!(doc() && doc().setup.keepBlocks) }); } catch (_) {} };
    const cmd = App.command;
    App.command = function (c, arg) {
      if (c === 'toggleKeepBlocks' && doc()) {
        App.checkpoint();
        doc().setup.keepBlocks = !doc().setup.keepBlocks;
        App.changed();
        sync();
        return UI.status(doc().setup.keepBlocks ? 'Each text block keeps the text PageMaker gave it; extra text waits under a red mark.' : 'Text now flows freely from block to block.', 3500);
      }
      if (c === 'fitBlocks' && doc()) {
        App.checkpoint();
        const r = App.fitStories(Object.values(doc().stories));
        App.changed();
        return UI.status(r.fitted || r.still ? `${r.fitted} ${r.fitted === 1 ? 'story' : 'stories'} tightened to fit their blocks${r.still ? `; ${r.still} still too long (red marks)` : ''}.` : 'Every text block already holds its text.', 5000);
      }
      return cmd.call(this, c, arg);
    };
    for (const fn of ['setDoc', 'switchTab']) { const f0 = App[fn]; if (f0) App[fn] = function (...a) { const r = f0.apply(this, a); sync(); return r; }; }
    sync();
  });
})();
