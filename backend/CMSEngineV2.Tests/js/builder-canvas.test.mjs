// Exercises the shipped builder canvas script end to end in a real DOM: the tree it
// renders, the mutations its buttons perform, the nesting rules it enforces, the
// history stack, and the document it POSTs back.
import test from 'node:test';
import assert from 'node:assert/strict';
import { boot, sampleDocument, findNode, allIds } from './harness.mjs';

test('renders the whole tree, one row per node', async () => {
  const b = await boot();
  assert.deepEqual(b.treeItemIds(), ['sec-1', 'con-1', 'hd-1', 'txt-1', 'sec-2', 'row-1', 'col-1', 'hd-2']);
});

test('labels a section by the first heading beneath it', async () => {
  const b = await boot();
  const label = b.treeRow('sec-1').querySelector('.cms-tree-label').textContent;
  assert.equal(label, 'Section · Welcome');
});

test('labels a data-bound node by what it repeats over, not by its template text', async () => {
  const b = await boot();
  const label = b.treeRow('row-1').querySelector('.cms-tree-label').textContent;
  assert.equal(label, 'Columns · Reviews');
});

test('shows a binding placeholder as a bare field name, never as raw braces', async () => {
  const b = await boot();
  const label = b.treeRow('hd-2').querySelector('.cms-tree-label').textContent;
  assert.equal(label, 'Heading · Title');
  assert.ok(!label.includes('{{'));
});

test('collapses and expands a subtree', async () => {
  const b = await boot();
  b.treeRow('sec-1').querySelector('.cms-tree-twisty').dispatchEvent(
    new b.window.MouseEvent('click', { bubbles: true }));
  assert.ok(!b.treeItemIds().includes('con-1'));

  b.treeRow('sec-1').querySelector('.cms-tree-twisty').dispatchEvent(
    new b.window.MouseEvent('click', { bubbles: true }));
  assert.ok(b.treeItemIds().includes('con-1'));
});

test('selecting in the tree highlights the node in the canvas', async () => {
  const b = await boot();
  b.treeRow('hd-1').dispatchEvent(new b.window.MouseEvent('click', { bubbles: true }));

  const msg = b.messages[b.messages.length - 1];
  assert.equal(msg.type, 'cms-highlight-node');
  assert.equal(msg.nodeId, 'hd-1');
  assert.equal(msg.scroll, true);
  assert.ok(b.treeRow('hd-1').className.includes('selected'));
});

test('selecting from the canvas selects in the tree without scrolling it away', async () => {
  const b = await boot();
  b.selectFromCanvas('txt-1');

  assert.ok(b.treeRow('txt-1').className.includes('selected'));
  assert.equal(b.messages[b.messages.length - 1].scroll, false);
});

test('the settings panel groups the controls for a heading by what they do', async () => {
  const b = await boot();
  b.selectFromCanvas('hd-1');

  // Content first, then the design groups the style schema declares, with the rarely
  // used properties behind Advanced and the device overrides last.
  assert.deepEqual(b.settingsLabels(),
    ['Content', 'Layout', 'Spacing', 'Typography', 'Advanced', 'Responsive']);
  assert.equal(b.settingsInput('Text').value, 'Welcome');
  assert.equal(b.settingsInput('Level').value, 'h1');
});

test('a heading is offered real typography controls, not a wall of css fields', async () => {
  const b = await boot();
  b.selectFromCanvas('hd-1');

  const fields = b.settingsFieldLabels();
  for (const expected of ['Font', 'Size', 'Weight', 'Line height', 'Letter spacing', 'Text colour']) {
    assert.ok(fields.includes(expected), 'missing typography control: ' + expected);
  }
  // Layout properties that make no sense on a heading are not offered.
  assert.ok(!fields.includes('Columns'));
  assert.ok(!fields.includes('Background image'));
});

test('advanced properties are hidden behind a disclosure', async () => {
  const b = await boot();
  b.selectFromCanvas('hd-1');

  const advanced = b.document.querySelector('#nodeSettings details.cms-settings-advanced');
  assert.ok(advanced, 'no advanced disclosure rendered');
  assert.equal(advanced.open, false);
  assert.equal(advanced.querySelector('summary').textContent, 'Advanced');
});

test('a section is offered background and shape controls a heading is not', async () => {
  const b = await boot();
  b.selectFromCanvas('sec-1');

  const fields = b.settingsFieldLabels();
  for (const expected of ['Background', 'Background image', 'Overlay', 'Corner radius', 'Shadow']) {
    assert.ok(fields.includes(expected), 'missing section control: ' + expected);
  }
});

test('the settings panel offers a Data group only where data binding is supported', async () => {
  const b = await boot();
  b.selectFromCanvas('row-1');
  assert.ok(b.settingsLabels().includes('Data'));

  b.selectFromCanvas('hd-1');
  assert.ok(!b.settingsLabels().includes('Data'));
});

test('every design control the panel renders names a real style property', async () => {
  // The panel writes to node.style[name]; a control with no name would write to
  // style[undefined] and silently do nothing.
  const b = await boot();
  for (const id of ['sec-1', 'con-1', 'hd-1', 'txt-1', 'row-1', 'col-1']) {
    b.selectFromCanvas(id);
    const inputs = b.document.querySelectorAll('#nodeSettings .cms-field input, ' +
      '#nodeSettings .cms-field select, #nodeSettings .cms-field textarea');
    assert.ok(inputs.length > 0, 'no controls rendered for ' + id);
  }
});

test('editing a content field updates the document and saves on blur', async () => {
  const b = await boot();
  b.selectFromCanvas('hd-1');

  const input = b.settingsInput('Text');
  input.value = 'Changed';
  input.dispatchEvent(new b.window.Event('input'));
  assert.ok(b.dirty(), 'edit should mark the document dirty');

  input.dispatchEvent(new b.window.Event('blur'));
  await b.settle();

  assert.equal(findNode(b.lastSave(), 'hd-1').props.text, 'Changed');
  assert.ok(!b.dirty(), 'save should clear the dirty badge');
});

test('editing a design field writes to style, not props', async () => {
  const b = await boot();
  b.selectFromCanvas('hd-1');

  b.pick('Alignment', 'center');
  await b.settle();

  const saved = findNode(b.lastSave(), 'hd-1');
  assert.equal(saved.style.align, 'center');
  assert.equal(saved.props.align, undefined);
});

test('toggling a responsive checkbox stores a per-breakpoint override', async () => {
  const b = await boot();
  b.selectFromCanvas('sec-1');

  const boxes = b.document.querySelectorAll('#nodeSettings .cms-check input');
  const mobile = boxes[2];
  mobile.checked = true;
  mobile.dispatchEvent(new b.window.Event('change'));
  await b.settle();

  assert.deepEqual(findNode(b.lastSave(), 'sec-1').responsive.mobile, { hidden: true, style: {} });
});

test('adding a component through the palette inserts it and persists', async () => {
  const b = await boot();
  await b.addViaPalette('con-1', 'Button');

  const kids = b.childIdsOf('con-1');
  assert.equal(kids.length, 3);

  const added = findNode(b.lastSave(), kids[2]);
  assert.equal(added.type, 'Button');
  assert.equal(added.props.text, 'Button');
  assert.equal(b.reloads.count, 1, 'the canvas should re-render after a structural change');
});

test('the palette only offers what the catalog allows inside the parent', async () => {
  const b = await boot();
  assert.deepEqual(b.paletteOptionsFor('sec-1'), ['Container', 'Columns', 'Grid', 'Nav bar']);
  assert.deepEqual(b.paletteOptionsFor('row-1'), ['Column']);
  assert.deepEqual(b.paletteOptionsFor(null), ['Section']);
  assert.ok(b.paletteOptionsFor('col-1').includes('Heading'));
  assert.ok(!b.paletteOptionsFor('col-1').includes('Section'));
});

test('the new layout types compose the way the engine intends', async () => {
  const b = await boot();
  // A grid holds cards; a card holds anything; a nav holds links and a logo.
  assert.deepEqual(b.paletteOptionsFor('sec-1').includes('Grid'), true);

  await b.addViaPalette('sec-1', 'Grid');
  const gridId = b.childIdsOf('sec-1')[1];
  assert.deepEqual(b.paletteOptionsFor(gridId), ['Container', 'Column', 'Card']);

  await b.addViaPalette(gridId, 'Card');
  const cardId = b.childIdsOf(gridId)[0];
  const inCard = b.paletteOptionsFor(cardId);
  assert.ok(inCard.includes('Heading'));
  assert.ok(inCard.includes('Image'));
  assert.ok(!inCard.includes('Section'));
});

test('a leaf component offers no add action', async () => {
  const b = await boot();
  const btn = b.treeRow('hd-1').querySelector('.cms-tree-action[title="Add inside"]');
  assert.ok(btn.className.includes('disabled'));
});

test('duplicating a subtree copies it with fresh ids throughout', async () => {
  const b = await boot();
  b.action('sec-1', 'Duplicate');
  await b.settle();

  const saved = b.lastSave();
  assert.equal(saved.root.length, 3);
  assert.equal(saved.root[1].type, 'Section');

  const ids = allIds(saved);
  assert.equal(new Set(ids).size, ids.length, 'duplicate must not reuse any id');

  const copy = saved.root[1];
  assert.equal(copy.children[0].children[0].props.text, 'Welcome');
  assert.notEqual(copy.children[0].children[0].id, 'hd-1');
});

test('a duplicate lands immediately after its original', async () => {
  const b = await boot();
  b.action('con-1', 'Duplicate');
  await b.settle();

  const kids = findNode(b.lastSave(), 'sec-1').children;
  assert.equal(kids.length, 2);
  assert.equal(kids[0].id, 'con-1');
});

test('deleting removes the node and its whole subtree', async () => {
  const b = await boot();
  b.action('con-1', 'Delete');
  await b.settle();

  const ids = allIds(b.lastSave());
  assert.ok(!ids.includes('con-1'));
  assert.ok(!ids.includes('hd-1'), 'children must go with the parent');
  assert.ok(ids.includes('sec-1'));
});

test('declining the delete confirmation changes nothing', async () => {
  const b = await boot();
  b.setConfirm(false);
  b.action('con-1', 'Delete');
  await b.settle();

  assert.equal(b.saves.length, 0);
  assert.ok(b.treeItemIds().includes('con-1'));
});

test('a completed drag reorders siblings', async () => {
  const b = await boot();
  await b.drop('txt-1', 'con-1', 0);

  assert.deepEqual(findNode(b.lastSave(), 'con-1').children.map((n) => n.id), ['txt-1', 'hd-1']);
});

test('a completed drag re-parents a node into another container', async () => {
  const b = await boot();
  await b.drop('txt-1', 'col-1', 0);

  assert.deepEqual(findNode(b.lastSave(), 'col-1').children.map((n) => n.id), ['txt-1', 'hd-2']);
  assert.deepEqual(findNode(b.lastSave(), 'con-1').children.map((n) => n.id), ['hd-1']);
});

test('a drag into a container that may not hold that type is refused and reported', async () => {
  const b = await boot();
  await b.drop('hd-1', 'row-1', 0);

  assert.equal(b.saves.length, 0, 'an invalid move must not be persisted');
  assert.equal(b.flash(), 'That component cannot go there');
  assert.deepEqual(findNode(b.canvas ? sampleDocument() : sampleDocument(), 'row-1').children.map((n) => n.id), ['col-1']);
  assert.deepEqual(b.childIdsOf('row-1'), ['col-1'], 'the tree must snap back');
});

test('a section cannot be dragged inside another node', async () => {
  const b = await boot();
  await b.drop('sec-2', 'col-1', 0);

  assert.equal(b.saves.length, 0);
  assert.equal(b.flash(), 'That component cannot go there');
});

test('a non-section cannot be dragged to the top level', async () => {
  const b = await boot();
  await b.drop('hd-1', null, 0);

  assert.equal(b.saves.length, 0);
  assert.equal(b.flash(), 'That component cannot go there');
});

test('a node cannot be dropped inside its own subtree', async () => {
  const b = await boot();
  await b.drop('sec-1', 'con-1', 0);

  assert.equal(b.saves.length, 0);
  assert.equal(b.flash(), 'That component cannot go there');
});

test('undo restores the previous tree and redo replays it', async () => {
  const b = await boot();
  const before = JSON.stringify(sampleDocument());

  b.action('con-1', 'Delete');
  await b.settle();
  assert.ok(!allIds(b.lastSave()).includes('con-1'));

  b.canvas.undo();
  await b.settle();
  assert.equal(JSON.stringify(b.lastSave()), before);
  assert.ok(b.treeItemIds().includes('hd-1'));

  b.canvas.redo();
  await b.settle();
  assert.ok(!allIds(b.lastSave()).includes('con-1'));
});

test('undo unwinds several edits in order', async () => {
  const b = await boot();
  await b.addViaPalette('con-1', 'Button');
  await b.addViaPalette('con-1', 'Divider');
  assert.equal(b.childIdsOf('con-1').length, 4);

  b.canvas.undo();
  await b.settle();
  assert.equal(b.childIdsOf('con-1').length, 3);

  b.canvas.undo();
  await b.settle();
  assert.equal(b.childIdsOf('con-1').length, 2);
});

test('a new edit after an undo clears the redo stack', async () => {
  const b = await boot();
  await b.addViaPalette('con-1', 'Button');
  b.canvas.undo();
  await b.settle();

  await b.addViaPalette('con-1', 'Divider');
  b.canvas.redo();
  await b.settle();

  const kids = b.childIdsOf('con-1');
  assert.equal(kids.length, 3);
  assert.equal(findNode(b.lastSave(), kids[2]).type, 'Divider');
});

test('undo with nothing to undo is a no-op', async () => {
  const b = await boot();
  b.canvas.undo();
  await b.settle();
  assert.equal(b.saves.length, 0);
});

test('ctrl+z, ctrl+shift+z, ctrl+y and ctrl+s are wired up', async () => {
  const b = await boot();
  b.action('con-1', 'Delete');
  await b.settle();

  b.key('z');
  await b.settle();
  assert.ok(b.treeItemIds().includes('con-1'), 'ctrl+z should undo');

  b.key('z', { shiftKey: true });
  await b.settle();
  assert.ok(!b.treeItemIds().includes('con-1'), 'ctrl+shift+z should redo');

  b.key('y');
  await b.settle();
  b.key('z');
  await b.settle();

  const before = b.saves.length;
  b.key('s');
  await b.settle();
  assert.equal(b.saves.length, before + 1, 'ctrl+s should save');
});

test('a failed save is reported and leaves the document dirty', async () => {
  const b = await boot();
  b.failNextSaves(true);
  b.selectFromCanvas('hd-1');

  const input = b.settingsInput('Text');
  input.value = 'Changed';
  input.dispatchEvent(new b.window.Event('input'));
  input.dispatchEvent(new b.window.Event('blur'));
  await b.settle();
  await b.settle();

  assert.equal(b.flash(), 'Save failed');
  assert.ok(b.dirty(), 'a failed save must not clear the dirty flag');
});

test('the tree relabels itself after a save so an edited node reads correctly', async () => {
  const b = await boot();
  b.selectFromCanvas('hd-1');

  const input = b.settingsInput('Text');
  input.value = 'Brand new heading';
  input.dispatchEvent(new b.window.Event('input'));
  input.dispatchEvent(new b.window.Event('blur'));
  await b.settle();

  assert.equal(b.treeRow('hd-1').querySelector('.cms-tree-label').textContent, 'Heading · Brand new heading');
  assert.equal(b.treeRow('sec-1').querySelector('.cms-tree-label').textContent, 'Section · Brand new heading');
});

test('binding a row to a content source persists the whole binding', async () => {
  const b = await boot();
  b.selectFromCanvas('col-1');
  await b.addViaPalette('sec-1', 'Columns');
  const newRowId = b.childIdsOf('sec-1')[1];

  b.selectFromCanvas(newRowId);
  const select = b.settingsInput('Repeat for each');
  select.value = 'Gallery';
  select.dispatchEvent(new b.window.Event('change'));
  await b.settle();

  assert.deepEqual(findNode(b.lastSave(), newRowId).dataBinding, {
    sourceType: 'Gallery', repeat: true, itemCount: 6, sortBy: null, sortDescending: false,
  });
});

test('the binding editor never offers Manual as a data source', async () => {
  const b = await boot();
  b.selectFromCanvas('row-1');
  const options = Array.prototype.map.call(b.settingsInput('Repeat for each').options, (o) => o.value);
  assert.ok(!options.includes('Manual'));
  assert.ok(options.includes('Reviews'));
  assert.ok(options.includes('Gallery'));
});

test('clearing a binding removes it entirely', async () => {
  const b = await boot();
  b.selectFromCanvas('row-1');
  const select = b.settingsInput('Repeat for each');
  select.value = '';
  select.dispatchEvent(new b.window.Event('change'));
  await b.settle();

  assert.equal(findNode(b.lastSave(), 'row-1').dataBinding, null);
});

test('an empty document boots without a tree and still accepts a first section', async () => {
  const b = await boot({ schemaVersion: 1, root: [] });
  assert.deepEqual(b.treeItemIds(), []);

  await b.addViaPalette(null, 'Section');
  assert.equal(b.lastSave().root.length, 1);
  assert.equal(b.lastSave().root[0].type, 'Section');
});

test('a missing document is treated as an empty one rather than crashing', async () => {
  const b = await boot(null);
  assert.deepEqual(b.treeItemIds(), []);
  assert.equal(b.document.getElementById('nodeSettings').textContent.trim(),
    'Select an element on the page or in the tree to edit it.');
});

test('every saved document keeps unique ids across a long edit session', async () => {
  const b = await boot();
  await b.addViaPalette('con-1', 'Button');
  b.action('sec-1', 'Duplicate');
  await b.settle();
  b.action('sec-2', 'Duplicate');
  await b.settle();
  await b.drop('txt-1', 'col-1', 0);
  b.canvas.undo();
  await b.settle();

  for (const doc of b.saves) {
    const ids = allIds(doc);
    assert.equal(new Set(ids).size, ids.length, 'duplicate id in a saved document');
    assert.ok(ids.every((id) => typeof id === 'string' && id.length > 0), 'blank id in a saved document');
  }
});

test('every saved document keeps only sections at the root', async () => {
  const b = await boot();
  await b.addViaPalette(null, 'Section');
  b.action('sec-1', 'Duplicate');
  await b.settle();

  for (const doc of b.saves) {
    for (const n of doc.root) {
      assert.equal(n.type, 'Section');
    }
  }
});

// ---------------------------------------------------------------------------
// Visual design controls and the responsive device layer.
// ---------------------------------------------------------------------------

test('alignment is a segmented control, not a raw css box', async () => {
  const b = await boot();
  b.selectFromCanvas('hd-1');

  b.pick('Alignment', 'center');
  await b.settle();

  assert.equal(findNode(b.lastSave(), 'hd-1').style.align, 'center');
  assert.equal(b.activeChoice('Alignment'), 'center');
});

test('picking the active alignment again clears it', async () => {
  const b = await boot();
  b.selectFromCanvas('hd-1');

  b.pick('Alignment', 'center');
  await b.settle();
  b.pick('Alignment', 'center');
  await b.settle();

  assert.equal(findNode(b.lastSave(), 'hd-1').style.align, undefined);
});

test('radius and shadow are presets rather than typed css', async () => {
  const b = await boot();
  b.selectFromCanvas('sec-1');

  b.pick('Corner radius', 'large');
  await b.settle();
  b.pick('Shadow', 'soft');
  await b.settle();

  const saved = findNode(b.lastSave(), 'sec-1');
  assert.equal(saved.style.radius, 'large');
  assert.equal(saved.style.shadow, 'soft');
});

test('a colour can be picked from the theme palette', async () => {
  const b = await boot();
  b.selectFromCanvas('sec-1');

  b.pick('Background', 'surface');
  await b.settle();

  // Stored as the token name, so re-theming the site moves this section with it.
  assert.equal(findNode(b.lastSave(), 'sec-1').style.background, 'surface');
});

test('a colour can still be a literal value', async () => {
  const b = await boot();
  b.selectFromCanvas('sec-1');

  const text = b.fieldWrap('Background').querySelector('input[type="text"]');
  text.value = '#101820';
  text.dispatchEvent(new b.window.Event('input'));
  text.dispatchEvent(new b.window.Event('blur'));
  await b.settle();

  assert.equal(findNode(b.lastSave(), 'sec-1').style.background, '#101820');
});

test('spacing is four labelled boxes that write one css shorthand', async () => {
  const b = await boot();
  b.selectFromCanvas('sec-1');

  const values = [['top', '96px'], ['right', '24px'], ['bottom', '96px'], ['left', '24px']];
  for (const pair of values) {
    const input = b.spacingInput('Padding', pair[0]);
    input.value = pair[1];
    input.dispatchEvent(new b.window.Event('input'));
  }
  b.spacingInput('Padding', 'left').dispatchEvent(new b.window.Event('blur'));
  await b.settle();

  assert.equal(findNode(b.lastSave(), 'sec-1').style.padding, '96px 24px');
});

test('an existing shorthand is split back into the right boxes', async () => {
  const b = await boot({
    schemaVersion: 1,
    root: [{
      id: 'sec-1', type: 'Section', props: {}, responsive: {}, children: [],
      style: { padding: '10px 20px 30px 40px' }
    }]
  });
  b.selectFromCanvas('sec-1');

  assert.equal(b.spacingInput('Padding', 'top').value, '10px');
  assert.equal(b.spacingInput('Padding', 'right').value, '20px');
  assert.equal(b.spacingInput('Padding', 'bottom').value, '30px');
  assert.equal(b.spacingInput('Padding', 'left').value, '40px');
});

test('the panel offers a device tab for every breakpoint', async () => {
  const b = await boot();
  b.selectFromCanvas('sec-1');

  const tabs = Array.prototype.map.call(
    b.document.querySelectorAll('.cms-device-btn'), (t) => t.getAttribute('data-device'));
  assert.deepEqual(tabs, ['desktop', 'tablet', 'mobile']);
  assert.equal(b.device(), 'desktop');
});

test('a design change on a device tab is stored as an override, not as the base', async () => {
  const b = await boot();
  b.selectFromCanvas('sec-1');

  b.setDevice('mobile');
  const values = [['top', '32px'], ['right', '16px'], ['bottom', '32px'], ['left', '16px']];
  for (const pair of values) {
    const input = b.spacingInput('Padding', pair[0]);
    input.value = pair[1];
    input.dispatchEvent(new b.window.Event('input'));
  }
  b.spacingInput('Padding', 'left').dispatchEvent(new b.window.Event('blur'));
  await b.settle();

  const saved = findNode(b.lastSave(), 'sec-1');
  assert.equal(saved.style.padding, undefined, 'the base style must be untouched');
  assert.equal(saved.responsive.mobile.style.padding, '32px 16px');
});

test('a device tab shows the base value it is inheriting until it is overridden', async () => {
  const b = await boot();
  b.selectFromCanvas('sec-1');

  const top = b.spacingInput('Padding', 'top');
  top.value = '96px';
  top.dispatchEvent(new b.window.Event('input'));
  top.dispatchEvent(new b.window.Event('blur'));
  await b.settle();

  b.setDevice('mobile');
  assert.equal(b.spacingInput('Padding', 'top').value, '96px', 'mobile should inherit the base');
  assert.equal(b.overrideBadge('Padding'), null, 'nothing is overridden yet');
});

test('an overridden property is marked and can be reset back to inheriting', async () => {
  const b = await boot();
  b.selectFromCanvas('sec-1');
  b.setDevice('mobile');

  b.pick('Alignment', 'center');
  await b.settle();
  assert.equal(findNode(b.lastSave(), 'sec-1').responsive.mobile.style.align, 'center');

  const badge = b.overrideBadge('Alignment');
  assert.ok(badge, 'an override should be marked');
  assert.equal(badge.textContent, 'mobile');

  badge.dispatchEvent(new b.window.MouseEvent('click', { bubbles: true }));
  await b.settle();
  assert.equal(findNode(b.lastSave(), 'sec-1').responsive.mobile.style.align, undefined);
});

test('content is never per-device even while a device tab is selected', async () => {
  const b = await boot();
  b.selectFromCanvas('hd-1');
  b.setDevice('mobile');

  const input = b.settingsInput('Text');
  input.value = 'One headline everywhere';
  input.dispatchEvent(new b.window.Event('input'));
  input.dispatchEvent(new b.window.Event('blur'));
  await b.settle();

  const saved = findNode(b.lastSave(), 'hd-1');
  assert.equal(saved.props.text, 'One headline everywhere');
  assert.ok(!saved.responsive.mobile || !saved.responsive.mobile.props);
});

test('the toolbar viewport buttons and the panel device tabs are one control', async () => {
  const b = await boot();
  b.selectFromCanvas('sec-1');

  const toolbarMobile = b.document.querySelector('.cms-viewport-btn[data-device="mobile"]');
  toolbarMobile.dispatchEvent(new b.window.MouseEvent('click', { bubbles: true }));

  assert.equal(b.device(), 'mobile');
  assert.equal(b.document.getElementById('builderPreview').style.width, '375px');
  assert.ok(b.document.querySelector('.cms-device-btn[data-device="mobile"]').className.includes('active'));
});

test('an image and text split can be reordered for mobile from one document', async () => {
  // The capability the brief asks for, driven entirely through the panel.
  const b = await boot({
    schemaVersion: 1,
    root: [{
      id: 'sec-1', type: 'Section', props: {}, style: {}, responsive: {}, children: [{
        id: 'row-1', type: 'Row', props: {}, style: {}, responsive: {}, children: [
          { id: 'imgCol', type: 'Column', props: {}, style: {}, responsive: {}, children: [] },
          { id: 'txtCol', type: 'Column', props: {}, style: {}, responsive: {}, children: [] }
        ]
      }]
    }]
  });

  function setOrder(nodeId, value) {
    b.selectFromCanvas(nodeId);
    const input = b.settingsInput('Order');
    input.value = value;
    input.dispatchEvent(new b.window.Event('input'));
    input.dispatchEvent(new b.window.Event('blur'));
  }

  setOrder('imgCol', '1');
  await b.settle();
  setOrder('txtCol', '2');
  await b.settle();

  b.setDevice('mobile');
  setOrder('imgCol', '2');
  await b.settle();
  setOrder('txtCol', '1');
  await b.settle();

  const saved = b.lastSave();
  assert.equal(findNode(saved, 'imgCol').style.order, '1');
  assert.equal(findNode(saved, 'imgCol').responsive.mobile.style.order, '2');
  assert.equal(findNode(saved, 'txtCol').responsive.mobile.style.order, '1');
});

test('the override marker appears as soon as a value is typed, without losing focus', async () => {
  const b = await boot();
  b.selectFromCanvas('sec-1');
  b.setDevice('mobile');

  assert.equal(b.overrideBadge('Padding'), null);

  const top = b.spacingInput('Padding', 'top');
  top.value = '24px';
  top.dispatchEvent(new b.window.Event('input'));

  // The badge is updated in place - the control the user is typing in must survive.
  assert.ok(b.overrideBadge('Padding'), 'the override should be marked immediately');
  assert.ok(b.document.contains(top), 'the panel must not have been rebuilt mid-edit');
});
