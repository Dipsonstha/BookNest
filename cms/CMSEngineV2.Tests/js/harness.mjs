// Boots the real wwwroot/AdminSide/js/cms-builder-canvas.js inside jsdom, with the
// same DOM shell Views/CmsBuilder/Builder.cshtml provides. Everything the script
// reaches for outside that shell - fetch, Sortable, confirm, the preview iframe - is
// stubbed here and recorded, so a test can assert on what the builder actually sent
// to the server rather than on a re-implementation of its logic.
import { JSDOM } from 'jsdom';
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { dirname, join } from 'node:path';

const here = dirname(fileURLToPath(import.meta.url));
const scriptPath = join(here, '..', '..', 'CMSEngineV2', 'wwwroot', 'AdminSide', 'js', 'cms-builder-canvas.js');

// The catalog the builder is handed by the server. Generated from the real
// LogicLayes.NodeCatalog.NodeTypeCatalog by BuilderFixtureTests and committed, so these
// tests always drive the catalog the application actually ships. Do not hand-edit: the
// C# test rewrites it and fails when the two diverge.
export const NODE_TYPES = JSON.parse(
  readFileSync(join(here, 'node-types.generated.json'), 'utf8'));

export const CONTENT_SOURCES = [
  { sourceType: 'Manual', displayName: 'Manual Content' },
  { sourceType: 'Reviews', displayName: 'Reviews' },
  { sourceType: 'Gallery', displayName: 'Gallery' },
];

const SHELL = `<!doctype html><html><body>
  <span id="builderFlash"></span>
  <span id="dirtyBadge"></span>
  <a id="btnUndo"></a><a id="btnRedo"></a><a id="btnSave"></a>
  <button type="button" class="cms-viewport-btn active" data-device="desktop"></button>
  <button type="button" class="cms-viewport-btn" data-device="tablet"></button>
  <button type="button" class="cms-viewport-btn" data-device="mobile"></button>
  <div id="nodeTree"></div>
  <div id="builderPreview"></div>
  <div id="nodeSettings"></div>
  <div id="nodePalette" style="display:none"><div id="nodePaletteBody"></div></div>
</body></html>`;

export function sampleDocument() {
  return {
    schemaVersion: 1,
    root: [
      {
        id: 'sec-1', type: 'Section', props: {}, style: { variant: 'hero' }, responsive: {}, children: [
          {
            id: 'con-1', type: 'Container', props: {}, style: {}, responsive: {}, children: [
              { id: 'hd-1', type: 'Heading', props: { text: 'Welcome', level: 'h1' }, style: {}, responsive: {}, children: [] },
              { id: 'txt-1', type: 'Text', props: { text: 'Body copy' }, style: {}, responsive: {}, children: [] },
            ]
          }
        ]
      },
      {
        id: 'sec-2', type: 'Section', props: {}, style: {}, responsive: {}, children: [
          {
            id: 'row-1', type: 'Row', props: {}, style: { columns: '3' }, responsive: {},
            dataBinding: { sourceType: 'Reviews', repeat: true, itemCount: 3, sortBy: null, sortDescending: false },
            children: [
              {
                id: 'col-1', type: 'Column', props: {}, style: {}, responsive: {}, children: [
                  { id: 'hd-2', type: 'Heading', props: { text: '{{Title}}', level: 'h5' }, style: {}, responsive: {}, children: [] },
                ]
              }
            ]
          }
        ]
      },
    ],
  };
}

// Starts the builder over the given document and returns the handles a test needs.
export async function boot(doc = sampleDocument()) {
  const dom = new JSDOM(SHELL, { url: 'https://localhost/cmsbuilder/builder', runScripts: 'outside-only' });
  const { window } = dom;

  const saves = [];          // every document POSTed to /cmsbuilder/savedocument
  const reloads = { count: 0 };
  const messages = [];       // every postMessage sent to the canvas
  const sortables = [];      // every Sortable.create(...) the tree wired up
  let confirmAnswer = true;
  let saveShouldFail = false;

  window.fetch = (url, init) => {
    if (String(url).indexOf('/cmsbuilder/savedocument') === 0) {
      if (saveShouldFail) {
        return Promise.resolve({ ok: false, status: 500 });
      }
      saves.push(JSON.parse(init.body));
      return Promise.resolve({ ok: true, status: 200 });
    }
    if (String(url).indexOf('/cmsbuilder/contentsourcefields') === 0) {
      return Promise.resolve({ ok: true, json: () => Promise.resolve([{ fieldName: 'Title' }, { fieldName: 'Description' }]) });
    }
    return Promise.resolve({ ok: true, status: 200, json: () => Promise.resolve([]) });
  };

  window.confirm = () => confirmAnswer;
  window.alert = () => {};

  // The preview iframe: record reloads and the highlight messages sent into it.
  const frame = window.document.getElementById('builderPreview');
  frame.contentWindow = {
    location: { reload: () => { reloads.count++; } },
    postMessage: (m) => { messages.push(m); },
  };

  // A drag is a physical gesture jsdom cannot perform; capturing Sortable's options
  // lets a test fire the exact onEnd payload a completed drag would produce.
  window.Sortable = {
    create: (el, opts) => {
      const inst = { el, opts };
      sortables.push(inst);
      return inst;
    },
  };

  if (!window.crypto) { window.crypto = {}; }
  let counter = 0;
  window.crypto.randomUUID = () => 'gen-' + (++counter);

  window.eval(readFileSync(scriptPath, 'utf8'));
  window.CmsBuilderCanvas.init({
    pageId: '11111111-1111-1111-1111-111111111111',
    document: doc,
    nodeTypes: NODE_TYPES,
    contentSources: CONTENT_SOURCES,
  });

  const api = {
    window,
    document: window.document,
    canvas: window.CmsBuilderCanvas,
    saves,
    reloads,
    messages,
    sortables,
    setConfirm: (v) => { confirmAnswer = v; },
    failNextSaves: (v) => { saveShouldFail = v; },

    // Lets the async save()/reload chain that follows a mutation settle.
    settle: () => new Promise((resolve) => window.setTimeout(resolve, 0)),

    lastSave: () => saves[saves.length - 1],

    treeRow: (nodeId) =>
      window.document.querySelector('#nodeTree li[data-node-id="' + nodeId + '"] > .cms-tree-row'),

    treeItemIds: () =>
      Array.prototype.map.call(
        window.document.querySelectorAll('#nodeTree li[data-node-id]'),
        (li) => li.getAttribute('data-node-id')),

    childIdsOf: (parentId) => {
      const sel = parentId
        ? '#nodeTree ul[data-parent-id="' + parentId + '"]'
        : '#nodeTree > ul[data-parent-id=""]';
      const ul = window.document.querySelector(sel);
      if (!ul) { return null; }
      return Array.prototype.map.call(ul.children, (li) => li.getAttribute('data-node-id'));
    },

    // Clicks a tree row's action button: 'Add inside' | 'Duplicate' | 'Delete'.
    action: (nodeId, title) => {
      const row = api.treeRow(nodeId);
      const btn = row.querySelector('.cms-tree-action[title="' + title + '"]');
      if (!btn) { throw new Error('no "' + title + '" action on ' + nodeId); }
      btn.dispatchEvent(new window.MouseEvent('click', { bubbles: true }));
      return btn;
    },

    // Adds a component through the real palette overlay.
    addViaPalette: async (parentId, label) => {
      api.canvas.openPalette(parentId);
      const cards = window.document.querySelectorAll('#nodePaletteBody .cms-palette-card');
      const card = Array.prototype.find.call(cards, (c) => c.textContent.trim() === label);
      if (!card) {
        throw new Error('"' + label + '" is not offered inside ' + parentId + '; offered: ' +
          Array.prototype.map.call(cards, (c) => c.textContent.trim()).join(', '));
      }
      card.dispatchEvent(new window.MouseEvent('click', { bubbles: true }));
      await api.settle();
    },

    paletteOptionsFor: (parentId) => {
      api.canvas.openPalette(parentId);
      const cards = window.document.querySelectorAll('#nodePaletteBody .cms-palette-card');
      const labels = Array.prototype.map.call(cards, (c) => c.textContent.trim());
      api.canvas.closePalette();
      return labels;
    },

    // Fires the callback Sortable invokes when a drag finishes over a list.
    drop: async (nodeId, toParentId, newIndex) => {
      const target = sortables.find((s) => (s.el.getAttribute('data-parent-id') || '') === (toParentId || ''));
      if (!target) { throw new Error('no sortable list for parent ' + toParentId); }
      const item = window.document.querySelector('#nodeTree li[data-node-id="' + nodeId + '"]');
      target.opts.onEnd({ item, to: target.el, newIndex });
      await api.settle();
    },

    settingsLabels: () =>
      Array.prototype.map.call(
        window.document.querySelectorAll('#nodeSettings .cms-settings-group-title'),
        (e) => e.textContent),

    settingsFieldLabels: () =>
      Array.prototype.map.call(
        window.document.querySelectorAll('#nodeSettings .cms-field label'),
        (e) => e.textContent),

    // Clicks a segmented / swatch choice by its stored value.
    pick: (labelText, value) => {
      const wrap = api.fieldWrap(labelText);
      const btn = wrap.querySelector('[data-value="' + value + '"]');
      if (!btn) {
        throw new Error('no choice "' + value + '" under "' + labelText + '"');
      }
      btn.dispatchEvent(new window.MouseEvent('click', { bubbles: true }));
    },

    // One of the four spacing boxes: 'top' | 'right' | 'bottom' | 'left'.
    spacingInput: (labelText, side) =>
      api.fieldWrap(labelText).querySelector('.cms-spacing-input[data-side="' + side + '"]'),

    activeChoice: (labelText) => {
      const active = api.fieldWrap(labelText).querySelector('.active[data-value]');
      return active ? active.getAttribute('data-value') : null;
    },

    fieldWrap: (labelText) => {
      const wraps = window.document.querySelectorAll('#nodeSettings .cms-field');
      const wrap = Array.prototype.find.call(wraps, (w) => {
        const l = w.querySelector('label');
        return l && l.textContent === labelText;
      });
      if (!wrap) { throw new Error('no field "' + labelText + '"'); }
      return wrap;
    },

    device: () => api.canvas.device(),

    setDevice: (key) => {
      const btn = window.document.querySelector('.cms-device-btn[data-device="' + key + '"]');
      if (!btn) { throw new Error('no device tab ' + key); }
      btn.dispatchEvent(new window.MouseEvent('click', { bubbles: true }));
    },

    overrideBadge: (labelText) =>
      api.fieldWrap(labelText).querySelector('.cms-override-badge'),

    settingsInput: (labelText) => {
      const wraps = window.document.querySelectorAll('#nodeSettings .cms-field');
      const wrap = Array.prototype.find.call(wraps, (w) => {
        const l = w.querySelector('label');
        return l && l.textContent === labelText;
      });
      return wrap ? wrap.querySelector('input, textarea, select') : null;
    },

    // Simulates the canvas iframe reporting a click on a rendered node.
    selectFromCanvas: (nodeId) => {
      const ev = new window.MessageEvent('message', { data: { type: 'cms-node-selected', nodeId } });
      window.dispatchEvent(ev);
    },

    key: (k, opts = {}) => {
      const ev = new window.KeyboardEvent('keydown', Object.assign({ key: k, ctrlKey: true, bubbles: true }, opts));
      window.document.dispatchEvent(ev);
    },

    flash: () => window.document.getElementById('builderFlash').textContent,
    dirty: () => window.document.getElementById('dirtyBadge').style.display !== 'none',
  };

  return api;
}

// Structural helpers shared by the assertions.
export function findNode(doc, id) {
  let hit = null;
  (function walk(nodes) {
    for (const n of nodes) {
      if (n.id === id) { hit = n; return true; }
      if (n.children && walk(n.children)) { return true; }
    }
    return false;
  })(doc.root);
  return hit;
}

export function allIds(doc) {
  const ids = [];
  (function walk(nodes) {
    for (const n of nodes) { ids.push(n.id); walk(n.children || []); }
  })(doc.root);
  return ids;
}
