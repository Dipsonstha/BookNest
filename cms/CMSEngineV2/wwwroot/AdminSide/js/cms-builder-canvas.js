/*
    Website Builder canvas.

    Single source of truth: the page's composition document (the same one the preview
    iframe renders and CmsPage.DocumentJson stores). This script holds that document in
    memory, mutates it, and posts the whole tree back on save - which is what makes a
    save atomic and undo/redo a plain snapshot stack.

    It never builds a second node model or its own HTML renderer: the canvas is the real
    rendered website in an iframe, and structural edits are re-rendered by reloading it.
*/
var CmsBuilderCanvas = (function () {
    'use strict';

    var state = {
        pageId: null,
        doc: null,
        catalog: {},        // type -> definition
        catalogList: [],
        contentSources: [],
        selectedId: null,
        collapsed: {},      // nodeId -> true
        undo: [],
        redo: [],
        dirty: false,
        canvasReady: false,

        // Which layer the settings panel edits. 'desktop' is the base style; the others
        // write into responsive[breakpoint].style, so one document carries every device
        // rather than there being a separate mobile page.
        device: 'desktop'
    };

    var DEVICES = [
        { key: 'desktop', label: 'Desktop', icon: 'fa-desktop', width: '100%' },
        { key: 'tablet', label: 'Tablet', icon: 'fa-tablet', width: '768px' },
        { key: 'mobile', label: 'Mobile', icon: 'fa-mobile', width: '375px' }
    ];

    var MAX_HISTORY = 50;

    // ---------- helpers -------------------------------------------------

    function clone(o) { return JSON.parse(JSON.stringify(o)); }

    function uid() {
        if (window.crypto && window.crypto.randomUUID) { return window.crypto.randomUUID(); }
        return 'n-' + Date.now().toString(36) + '-' + Math.random().toString(36).slice(2, 10);
    }

    function def(type) { return state.catalog[type] || null; }

    function ownText(node) {
        var t = (node.props && (node.props.text || node.props.alt)) || '';
        return t.toString().replace(/\{\{\s*([A-Za-z0-9_]+)\s*\}\}/g, '$1').trim();
    }

    // Structural nodes carry no text of their own, so borrow the first heading beneath
    // them - otherwise every section reads as an identical "Section" in the tree.
    function inheritedText(node) {
        var found = '';
        walk(node.children || [], function (n) {
            if (n.type === 'Heading') {
                var t = ownText(n);
                if (t) { found = t; return false; }
            }
        });
        return found;
    }

    function label(node) {
        var d = def(node.type);
        var base = d ? d.label : (node.type || 'Node');

        var text = ownText(node);

        // A repeating node is best identified by what it repeats over, not by the
        // field name that happens to sit in its template.
        if (!text && node.dataBinding && node.dataBinding.sourceType) {
            return base + ' · ' + node.dataBinding.sourceType;
        }

        // Only top-level sections borrow a descendant's heading - they are otherwise
        // indistinguishable from each other. Inner wrappers stay plain so the tree
        // does not repeat the same heading at every level.
        if (!text && node.type === 'Section') { text = inheritedText(node); }

        if (text) {
            return base + ' · ' + (text.length > 24 ? text.slice(0, 24) + '…' : text);
        }
        return base;
    }

    function icon(node) {
        var d = def(node.type);
        return d && d.icon ? d.icon : 'fa-square-o';
    }

    // Walk helpers. The document root is an array of nodes.
    function walk(nodes, fn, parent) {
        for (var i = 0; i < nodes.length; i++) {
            if (fn(nodes[i], nodes, i, parent) === false) { return false; }
            if (nodes[i].children && walk(nodes[i].children, fn, nodes[i]) === false) { return false; }
        }
        return true;
    }

    function find(nodeId) {
        var hit = null;
        walk(state.doc.root, function (n, siblings, index, parent) {
            if (n.id === nodeId) { hit = { node: n, siblings: siblings, index: index, parent: parent || null }; return false; }
        });
        return hit;
    }

    // ---------- history -------------------------------------------------

    function snapshot() {
        state.undo.push(JSON.stringify(state.doc));
        if (state.undo.length > MAX_HISTORY) { state.undo.shift(); }
        state.redo.length = 0;
        state.dirty = true;
    }

    function undo() {
        if (!state.undo.length) { return; }
        state.redo.push(JSON.stringify(state.doc));
        state.doc = JSON.parse(state.undo.pop());
        state.dirty = true;
        afterStructuralChange();
    }

    function redo() {
        if (!state.redo.length) { return; }
        state.undo.push(JSON.stringify(state.doc));
        state.doc = JSON.parse(state.redo.pop());
        state.dirty = true;
        afterStructuralChange();
    }

    // ---------- persistence ---------------------------------------------

    function save() {
        return fetch('/cmsbuilder/savedocument?pageId=' + encodeURIComponent(state.pageId), {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(state.doc)
        }).then(function (r) {
            if (!r.ok) { throw new Error('save failed: ' + r.status); }
            state.dirty = false;
            // Tree labels derive from node props, so refresh them here rather than in
            // each caller - otherwise an edit saved from the toolbar leaves a stale label.
            renderTree();
            renderToolbar();
            flash('Saved');
        }).catch(function (err) {
            flash('Save failed', true);
            throw err;
        });
    }

    // save() rethrows so a caller can react to a failure, but every caller here has
    // already had it reported by flash(); swallowing it at this one seam keeps a
    // failed save from surfacing as an unhandled promise rejection.
    function saveAndReload() {
        return save().then(reloadCanvas).catch(function () { });
    }

    // Structural edits change what the server must render (bindings, repeats,
    // branding), so re-render by reloading the canvas rather than guessing in JS.
    function afterStructuralChange() {
        renderTree();
        renderSettings();
        renderToolbar();
        saveAndReload();
    }

    function reloadCanvas() {
        var frame = document.getElementById('builderPreview');
        if (frame) { frame.contentWindow.location.reload(); }
    }

    // ---------- mutations -----------------------------------------------

    function addNode(parentId, type) {
        var d = def(type);
        if (!d) { return; }
        var node = { id: uid(), type: type, props: {}, style: {}, responsive: {}, children: [] };
        (d.props || []).forEach(function (p) {
            if (p.name === 'text') { node.props.text = d.label; }
            if (p.name === 'level') { node.props.level = 'h2'; }
        });

        snapshot();
        if (!parentId) {
            state.doc.root.push(node);
        } else {
            var hit = find(parentId);
            if (!hit) { return; }
            if (!hit.node.children) { hit.node.children = []; }
            hit.node.children.push(node);
            delete state.collapsed[parentId];
        }
        state.selectedId = node.id;
        afterStructuralChange();
    }

    function duplicateNode(nodeId) {
        var hit = find(nodeId);
        if (!hit) { return; }
        var copy = clone(hit.node);
        // Fresh ids throughout, or the duplicate would collide with the original.
        (function reid(n) {
            n.id = uid();
            (n.children || []).forEach(reid);
        })(copy);
        snapshot();
        hit.siblings.splice(hit.index + 1, 0, copy);
        state.selectedId = copy.id;
        afterStructuralChange();
    }

    function deleteNode(nodeId) {
        var hit = find(nodeId);
        if (!hit) { return; }
        snapshot();
        hit.siblings.splice(hit.index, 1);
        if (state.selectedId === nodeId) { state.selectedId = null; }
        afterStructuralChange();
    }

    function moveNode(nodeId, newParentId, newIndex) {
        var hit = find(nodeId);
        if (!hit) { return false; }

        // Refuse to drop a node inside itself or its own subtree.
        var inSubtree = false;
        walk([hit.node], function (n) { if (n.id === newParentId) { inSubtree = true; return false; } });
        if (inSubtree) { return false; }

        var targetType = newParentId ? (find(newParentId) || {}).node : null;
        if (newParentId && !canContain(targetType ? targetType.type : null, hit.node.type)) { return false; }
        if (!newParentId && hit.node.type !== 'Section') { return false; }

        snapshot();
        hit.siblings.splice(hit.index, 1);
        var target = newParentId ? find(newParentId).node.children : state.doc.root;
        if (!target) { return false; }
        if (newIndex < 0 || newIndex > target.length) { newIndex = target.length; }
        target.splice(newIndex, 0, hit.node);
        afterStructuralChange();
        return true;
    }

    function canContain(parentType, childType) {
        // Root accepts sections only.
        if (!parentType) { return childType === 'Section'; }
        // ...and conversely a section may never be nested inside anything.
        if (childType === 'Section') { return false; }

        var d = def(parentType);
        if (!d || !d.isContainer) { return false; }
        // An open container (no explicit whitelist) accepts any non-section type.
        if (!d.allowedChildTypes || !d.allowedChildTypes.length) { return true; }
        return d.allowedChildTypes.indexOf(childType) >= 0;
    }

    function setProp(nodeId, bag, name, value) {
        var hit = find(nodeId);
        if (!hit) { return; }
        if (!hit.node[bag]) { hit.node[bag] = {}; }
        hit.node[bag][name] = value;
        state.dirty = true;
        renderToolbar();
    }

    // Style edits land on the base style or on the current device's override layer.
    // Content edits are never per-device: the same words on every screen.
    function styleTarget(node) {
        if (state.device === 'desktop') { return node.style || (node.style = {}); }
        if (!node.responsive) { node.responsive = {}; }
        if (!node.responsive[state.device]) { node.responsive[state.device] = { style: {} }; }
        if (!node.responsive[state.device].style) { node.responsive[state.device].style = {}; }
        return node.responsive[state.device].style;
    }

    // What the control should show: the override for this device if there is one,
    // otherwise the base value it is inheriting.
    function styleValue(node, name) {
        var target = state.device === 'desktop'
            ? (node.style || {})
            : ((node.responsive && node.responsive[state.device] && node.responsive[state.device].style) || {});
        if (target[name] != null && target[name] !== '') { return target[name]; }
        return state.device === 'desktop' ? '' : ((node.style || {})[name] || '');
    }

    function isOverridden(node, name) {
        if (state.device === 'desktop') { return false; }
        var over = node.responsive && node.responsive[state.device] && node.responsive[state.device].style;
        return !!(over && over[name] != null && over[name] !== '');
    }

    function setStyle(nodeId, name, value) {
        var hit = find(nodeId);
        if (!hit) { return; }
        var target = styleTarget(hit.node);
        if (value === '' || value == null) { delete target[name]; }
        else { target[name] = value; }
        state.dirty = true;
        renderToolbar();
    }

    function clearOverride(nodeId, name) {
        var hit = find(nodeId);
        if (!hit || state.device === 'desktop') { return; }
        var over = hit.node.responsive && hit.node.responsive[state.device]
            && hit.node.responsive[state.device].style;
        if (over) { delete over[name]; }
        state.dirty = true;
        renderSettings();
        saveAndReload();
    }

    function setDevice(key) {
        state.device = key;
        var frame = document.getElementById('builderPreview');
        var device = DEVICES.filter(function (d) { return d.key === key; })[0];
        if (frame && device) { frame.style.width = device.width; }
        document.querySelectorAll('.cms-viewport-btn').forEach(function (b) {
            b.classList.toggle('active', b.getAttribute('data-device') === key);
        });
        renderSettings();
    }

    // ---------- selection ------------------------------------------------

    function select(nodeId, fromCanvas) {
        state.selectedId = nodeId;
        renderTree();
        renderSettings();
        if (!fromCanvas) { highlightInCanvas(nodeId, true); }
        else { highlightInCanvas(nodeId, false); }
    }

    function highlightInCanvas(nodeId, scroll) {
        var frame = document.getElementById('builderPreview');
        if (!frame || !frame.contentWindow) { return; }
        var hit = nodeId ? find(nodeId) : null;
        frame.contentWindow.postMessage({
            type: 'cms-highlight-node',
            nodeId: nodeId,
            label: hit ? label(hit.node) : null,
            scroll: !!scroll
        }, '*');
    }

    // ---------- rendering: tree -----------------------------------------

    function renderTree() {
        var host = document.getElementById('nodeTree');
        if (!host) { return; }
        host.innerHTML = '';
        host.appendChild(buildList(state.doc.root, null));
        wireTreeDnd();
    }

    function buildList(nodes, parentId) {
        var ul = document.createElement('ul');
        ul.className = 'cms-tree-list';
        ul.setAttribute('data-parent-id', parentId || '');
        nodes.forEach(function (n) { ul.appendChild(buildItem(n)); });
        return ul;
    }

    function buildItem(node) {
        var li = document.createElement('li');
        li.className = 'cms-tree-item';
        li.setAttribute('data-node-id', node.id);
        li.setAttribute('data-node-type', node.type);

        var row = document.createElement('div');
        row.className = 'cms-tree-row' + (state.selectedId === node.id ? ' selected' : '');

        var hasKids = node.children && node.children.length;
        var isCollapsed = !!state.collapsed[node.id];

        var twisty = document.createElement('span');
        twisty.className = 'cms-tree-twisty';
        twisty.textContent = hasKids ? (isCollapsed ? '▸' : '▾') : '';
        twisty.onclick = function (e) {
            e.stopPropagation();
            if (!hasKids) { return; }
            if (isCollapsed) { delete state.collapsed[node.id]; } else { state.collapsed[node.id] = true; }
            renderTree();
        };
        row.appendChild(twisty);

        var handle = document.createElement('span');
        handle.className = 'cms-tree-handle';
        handle.title = 'Drag to move';
        handle.innerHTML = '&#9776;';
        row.appendChild(handle);

        var ico = document.createElement('i');
        ico.className = 'fa ' + icon(node) + ' cms-tree-icon';
        row.appendChild(ico);

        var name = document.createElement('span');
        name.className = 'cms-tree-label';
        name.textContent = label(node);
        row.appendChild(name);

        var actions = document.createElement('span');
        actions.className = 'cms-tree-actions';
        actions.appendChild(iconBtn('fa-plus', 'Add inside', function (e) {
            e.stopPropagation(); openPalette(node.id);
        }, !canHaveChildren(node)));
        actions.appendChild(iconBtn('fa-clone', 'Duplicate', function (e) {
            e.stopPropagation(); duplicateNode(node.id);
        }));
        actions.appendChild(iconBtn('fa-trash', 'Delete', function (e) {
            e.stopPropagation();
            if (confirm('Delete this ' + (def(node.type) ? def(node.type).label : 'node') + '?')) { deleteNode(node.id); }
        }));
        row.appendChild(actions);

        row.onclick = function () { select(node.id, false); };
        li.appendChild(row);

        if (hasKids && !isCollapsed) {
            li.appendChild(buildList(node.children, node.id));
        } else if (canHaveChildren(node) && !isCollapsed) {
            // Empty containers still need to be drop targets.
            li.appendChild(buildList([], node.id));
        }
        return li;
    }

    function canHaveChildren(node) {
        var d = def(node.type);
        return !!(d && d.isContainer);
    }

    function iconBtn(cls, title, onClick, disabled) {
        var b = document.createElement('a');
        b.href = 'javascript:void(0)';
        b.title = title;
        b.className = 'cms-tree-action' + (disabled ? ' disabled' : '');
        b.innerHTML = '<i class="fa ' + cls + '"></i>';
        if (!disabled) { b.onclick = onClick; }
        return b;
    }

    function wireTreeDnd() {
        if (!window.Sortable) { return; }
        var lists = document.querySelectorAll('#nodeTree .cms-tree-list');
        Array.prototype.forEach.call(lists, function (ul) {
            Sortable.create(ul, {
                group: 'cms-nodes',
                handle: '.cms-tree-handle',
                animation: 140,
                fallbackOnBody: true,
                swapThreshold: 0.65,
                onEnd: function (evt) {
                    var nodeId = evt.item.getAttribute('data-node-id');
                    var newParentId = evt.to.getAttribute('data-parent-id') || null;
                    if (!moveNode(nodeId, newParentId, evt.newIndex)) {
                        // Invalid nesting - rebuild from the unchanged document.
                        flash('That component cannot go there', true);
                        renderTree();
                    }
                }
            });
        });
    }

    // ---------- rendering: settings --------------------------------------

    function renderSettings() {
        var host = document.getElementById('nodeSettings');
        if (!host) { return; }
        host.innerHTML = '';

        if (!state.selectedId) {
            host.innerHTML = '<p class="cms-empty">Select an element on the page or in the tree to edit it.</p>';
            return;
        }
        var hit = find(state.selectedId);
        if (!hit) {
            host.innerHTML = '<p class="cms-empty">That element no longer exists.</p>';
            return;
        }
        var node = hit.node;
        var d = def(node.type);

        var title = document.createElement('h6');
        title.className = 'cms-settings-title';
        title.innerHTML = '<i class="fa ' + icon(node) + '"></i> ' + (d ? d.label : node.type);
        host.appendChild(title);

        if (hit.parent) {
            var crumb = document.createElement('p');
            crumb.className = 'cms-settings-crumb';
            crumb.textContent = 'inside ' + (def(hit.parent.type) ? def(hit.parent.type).label : hit.parent.type);
            host.appendChild(crumb);
        }

        // Which device the design controls below are editing. Desktop is the base value
        // every device inherits; the others record an override on top of it.
        host.appendChild(deviceStrip());

        // Content is the same on every device, so it is edited on the base layer only.
        if (d && d.props && d.props.length) {
            host.appendChild(group('Content', d.props.map(function (p) {
                return field(node, 'props', p);
            })));
        }

        // Design, grouped the way the schema groups it, with the rarely-needed
        // properties behind a disclosure rather than in the wall of controls.
        var styleProps = (d && d.styleProps) || [];
        var groupOrder = ['Layout', 'Spacing', 'Typography', 'Background', 'Style'];
        var byGroup = {};
        styleProps.forEach(function (p) {
            if (p.advanced) { return; }
            (byGroup[p.group] = byGroup[p.group] || []).push(p);
        });
        groupOrder.forEach(function (name) {
            if (!byGroup[name] || !byGroup[name].length) { return; }
            host.appendChild(group(name, byGroup[name].map(function (p) {
                return field(node, 'style', p);
            })));
        });

        var advanced = styleProps.filter(function (p) { return p.advanced; });
        if (advanced.length) {
            host.appendChild(disclosure('Advanced', advanced.map(function (p) {
                return field(node, 'style', p);
            })));
        }

        // Data binding
        if (d && d.supportsDataBinding) {
            host.appendChild(group('Data', [bindingEditor(node)]));
        }

        // Responsive
        host.appendChild(group('Responsive', [responsiveEditor(node)]));
    }

    function deviceStrip() {
        var wrap = document.createElement('div');
        wrap.className = 'cms-device-strip';

        DEVICES.forEach(function (d) {
            var b = document.createElement('button');
            b.type = 'button';
            b.className = 'cms-device-btn' + (d.key === state.device ? ' active' : '');
            b.setAttribute('data-device', d.key);
            b.title = d.label;
            b.innerHTML = '<i class="fa ' + d.icon + '"></i><span>' + d.label + '</span>';
            b.onclick = function () { setDevice(d.key); };
            wrap.appendChild(b);
        });

        if (state.device !== 'desktop') {
            var note = document.createElement('div');
            note.className = 'cms-device-note';
            note.textContent = 'Design changes apply to ' + state.device +
                ' and narrower. Content is shared across every device.';
            wrap.appendChild(note);
        }
        return wrap;
    }

    function disclosure(titleText, children) {
        var wrap = document.createElement('details');
        wrap.className = 'cms-settings-group cms-settings-advanced';
        var summary = document.createElement('summary');
        summary.className = 'cms-settings-group-title';
        summary.textContent = titleText;
        wrap.appendChild(summary);
        children.forEach(function (c) { if (c) { wrap.appendChild(c); } });
        return wrap;
    }

    function group(titleText, children) {
        var wrap = document.createElement('div');
        wrap.className = 'cms-settings-group';
        var h = document.createElement('div');
        h.className = 'cms-settings-group-title';
        h.textContent = titleText;
        wrap.appendChild(h);
        children.forEach(function (c) { if (c) { wrap.appendChild(c); } });
        return wrap;
    }

    // ---------- rendering: one control per design property ----------------
    //
    // Every control here writes a value the style schema declares and the compiler can
    // render. Prefer a visual affordance over a raw CSS box: presets for radius and
    // shadow, four boxes for spacing, swatches for colour, segments for alignment.

    // Theme colours offered before any custom value, so a page stays on-palette.
    var COLOR_TOKENS = [
        { key: 'primary', label: 'Primary' },
        { key: 'secondary', label: 'Secondary' },
        { key: 'accent', label: 'Accent' },
        { key: 'heading', label: 'Heading' },
        { key: 'text', label: 'Text' },
        { key: 'muted', label: 'Muted' },
        { key: 'surface', label: 'Surface' },
        { key: 'background', label: 'Background' },
        { key: 'border', label: 'Border' },
        { key: 'transparent', label: 'None' }
    ];

    function fieldShell(p, node, isStyle) {
        var wrap = document.createElement('div');
        wrap.className = 'cms-field';

        var head = document.createElement('div');
        head.className = 'cms-field-head';

        var lbl = document.createElement('label');
        lbl.textContent = p.label;
        head.appendChild(lbl);

        wrap.appendChild(head);
        if (isStyle) { syncOverrideBadge(wrap, node, p); }
        return wrap;
    }

    // Marks a value that applies only to the current device, and offers to clear it.
    // Updated in place rather than by re-rendering, so a badge appearing does not pull
    // focus out of the control the user is still typing in.
    function syncOverrideBadge(wrap, node, p) {
        var head = wrap.querySelector('.cms-field-head');
        var existing = head.querySelector('.cms-override-badge');
        var shouldShow = isOverridden(node, p.name);

        if (!shouldShow) {
            if (existing) { existing.remove(); }
            return;
        }
        if (existing) { return; }

        var badge = document.createElement('a');
        badge.href = 'javascript:void(0)';
        badge.className = 'cms-override-badge';
        badge.title = 'Set for ' + state.device + ' only - click to inherit again';
        badge.textContent = state.device;
        badge.onclick = function () { clearOverride(node.id, p.name); };
        head.appendChild(badge);
    }

    function commit(node, bag, p, value, wrap) {
        if (bag === 'style') {
            setStyle(node.id, p.name, value);
            if (wrap) { syncOverrideBadge(wrap, node, p); }
        } else {
            setProp(node.id, bag, p.name, value);
        }
    }

    function segmented(values, current, onPick, labels) {
        var strip = document.createElement('div');
        strip.className = 'cms-segmented';
        values.forEach(function (v, i) {
            var b = document.createElement('button');
            b.type = 'button';
            b.className = 'cms-segment' + (v === current ? ' active' : '');
            b.setAttribute('data-value', v);
            b.textContent = (labels && labels[i]) || (v === '' ? 'Default' : v);
            b.onclick = function () { onPick(v === current ? '' : v); };
            strip.appendChild(b);
        });
        return strip;
    }

    function colorControl(node, bag, p, current, wrap) {
        var box = document.createElement('div');
        box.className = 'cms-color-control';

        var swatches = document.createElement('div');
        swatches.className = 'cms-swatches';
        COLOR_TOKENS.forEach(function (t) {
            var b = document.createElement('button');
            b.type = 'button';
            b.className = 'cms-swatch cms-swatch-' + t.key + (t.key === current ? ' active' : '');
            b.title = t.label;
            b.setAttribute('data-value', t.key);
            b.onclick = function () {
                commit(node, bag, p, t.key === current ? '' : t.key, wrap);
                renderSettings();
                saveAndReload();
            };
            swatches.appendChild(b);
        });
        box.appendChild(swatches);

        var row = document.createElement('div');
        row.className = 'cms-field-row';

        var text = document.createElement('input');
        text.type = 'text';
        text.className = 'cms-input';
        text.value = current;
        text.placeholder = 'token or #hex';

        var picker = document.createElement('input');
        picker.type = 'color';
        picker.className = 'cms-color-picker';
        picker.value = /^#[0-9a-fA-F]{6}$/.test(current) ? current : '#000000';
        picker.onchange = function () {
            commit(node, bag, p, picker.value, wrap);
            text.value = picker.value;
            saveAndReload();
        };
        row.appendChild(picker);

        text.oninput = function () { commit(node, bag, p, text.value.trim(), wrap); };
        text.onblur = function () { if (state.dirty) { saveAndReload(); } };
        row.appendChild(text);

        box.appendChild(row);
        return box;
    }

    // A CSS shorthand split into four boxes, so nobody has to remember the order.
    var SIDES = ['Top', 'Right', 'Bottom', 'Left'];

    function splitBox(value) {
        var parts = (value || '').trim().split(/\s+/).filter(Boolean);
        if (parts.length === 0) { return ['', '', '', '']; }
        if (parts.length === 1) { return [parts[0], parts[0], parts[0], parts[0]]; }
        if (parts.length === 2) { return [parts[0], parts[1], parts[0], parts[1]]; }
        if (parts.length === 3) { return [parts[0], parts[1], parts[2], parts[1]]; }
        return parts.slice(0, 4);
    }

    function joinBox(parts) {
        var filled = parts.map(function (v) { return (v || '').trim() || '0'; });
        if (filled.every(function (v) { return v === '0'; })) { return ''; }
        if (filled[0] === filled[2] && filled[1] === filled[3]) {
            return filled[0] === filled[1] ? filled[0] : filled[0] + ' ' + filled[1];
        }
        return filled.join(' ');
    }

    function spacingControl(node, bag, p, current, wrap) {
        var box = document.createElement('div');
        box.className = 'cms-spacing-control';
        var parts = splitBox(current);

        SIDES.forEach(function (side, i) {
            var cell = document.createElement('div');
            cell.className = 'cms-spacing-cell';

            var caption = document.createElement('span');
            caption.textContent = side;
            cell.appendChild(caption);

            var input = document.createElement('input');
            input.type = 'text';
            input.className = 'cms-input cms-spacing-input';
            input.setAttribute('data-side', side.toLowerCase());
            input.value = parts[i];
            input.placeholder = '0';
            input.oninput = function () {
                parts[i] = input.value;
                commit(node, bag, p, joinBox(parts), wrap);
            };
            input.onblur = function () { if (state.dirty) { saveAndReload(); } };
            cell.appendChild(input);
            box.appendChild(cell);
        });
        return box;
    }

    function field(node, bag, p) {
        var isStyle = bag === 'style';
        var wrap = fieldShell(p, node, isStyle);
        var current = isStyle
            ? styleValue(node, p.name)
            : ((node[bag] && node[bag][p.name] != null) ? node[bag][p.name] : '');

        var control = null;

        if (p.editor === 'color') {
            control = colorControl(node, bag, p, current, wrap);
        } else if (p.editor === 'spacing') {
            control = spacingControl(node, bag, p, current, wrap);
        } else if (p.editor === 'align') {
            control = segmented(['left', 'center', 'right'], current, function (v) {
                commit(node, bag, p, v, wrap);
                renderSettings();
                saveAndReload();
            }, ['Left', 'Center', 'Right']);
        } else if (p.editor === 'radius' || p.editor === 'shadow') {
            var presets = (p.options || []).filter(function (o) { return o !== ''; });
            control = segmented(presets, current, function (v) {
                commit(node, bag, p, v, wrap);
                renderSettings();
                saveAndReload();
            }, presets.map(function (o) { return o.charAt(0).toUpperCase() + o.slice(1); }));
        } else if (p.editor === 'select') {
            control = document.createElement('select');
            control.className = 'cms-input';
            (p.options || []).forEach(function (o) {
                var opt = document.createElement('option');
                opt.value = o;
                opt.textContent = o === '' ? '(default)' : o;
                if (o === current) { opt.selected = true; }
                control.appendChild(opt);
            });
            control.onchange = function () { commit(node, bag, p, control.value, wrap); saveAndReload(); };
        } else if (p.editor === 'textarea' || p.editor === 'richtext') {
            control = document.createElement('textarea');
            control.className = 'cms-input';
            control.rows = p.editor === 'richtext' ? 6 : 3;
            control.value = current;
            control.oninput = function () { commit(node, bag, p, control.value, wrap); };
            control.onblur = function () { if (state.dirty) { saveAndReload(); } };
        } else {
            control = document.createElement('input');
            control.className = 'cms-input';
            control.type = p.editor === 'number' ? 'number' : 'text';
            control.value = current;
            if (p.placeholder) { control.placeholder = p.placeholder; }
            control.oninput = function () { commit(node, bag, p, control.value, wrap); };
            control.onchange = function () { commit(node, bag, p, control.value, wrap); };
            control.onblur = function () { if (state.dirty) { saveAndReload(); } };
        }

        wrap.appendChild(control);

        if (p.hint) {
            var hint = document.createElement('div');
            hint.className = 'cms-hint';
            hint.textContent = p.hint;
            wrap.appendChild(hint);
        } else if (p.editor === 'image') {
            var imageHint = document.createElement('div');
            imageHint.className = 'cms-hint';
            imageHint.textContent = 'Paste a path, or upload under Client Pages.';
            wrap.appendChild(imageHint);
        }
        return wrap;
    }

    function bindingEditor(node) {
        var wrap = document.createElement('div');
        var b = node.dataBinding || null;

        var srcWrap = document.createElement('div');
        srcWrap.className = 'cms-field';
        var lbl = document.createElement('label');
        lbl.textContent = 'Repeat for each';
        srcWrap.appendChild(lbl);

        var sel = document.createElement('select');
        sel.className = 'cms-input';
        var none = document.createElement('option');
        none.value = '';
        none.textContent = '(no data - fixed content)';
        sel.appendChild(none);
        state.contentSources.forEach(function (s) {
            if (s.sourceType === 'Manual') { return; }
            var o = document.createElement('option');
            o.value = s.sourceType;
            o.textContent = s.displayName;
            if (b && b.sourceType === s.sourceType) { o.selected = true; }
            sel.appendChild(o);
        });
        sel.onchange = function () {
            var hit = find(node.id);
            snapshot();
            if (!sel.value) {
                hit.node.dataBinding = null;
            } else {
                hit.node.dataBinding = {
                    sourceType: sel.value,
                    repeat: true,
                    itemCount: (b && b.itemCount) || 6,
                    sortBy: (b && b.sortBy) || null,
                    sortDescending: !!(b && b.sortDescending)
                };
            }
            afterStructuralChange();
        };
        srcWrap.appendChild(sel);
        wrap.appendChild(srcWrap);

        if (b && b.sourceType) {
            var countWrap = document.createElement('div');
            countWrap.className = 'cms-field';
            var cl = document.createElement('label');
            cl.textContent = 'How many';
            countWrap.appendChild(cl);
            var count = document.createElement('input');
            count.type = 'number';
            count.className = 'cms-input';
            count.value = b.itemCount || 6;
            count.onchange = function () {
                var hit = find(node.id);
                snapshot();
                hit.node.dataBinding.itemCount = parseInt(count.value, 10) || 6;
                afterStructuralChange();
            };
            countWrap.appendChild(count);
            wrap.appendChild(countWrap);

            var help = document.createElement('div');
            help.className = 'cms-hint';
            help.innerHTML = 'Inside this, use <code>{{FieldName}}</code> in any text or image ' +
                'to pull that field from each record.';
            wrap.appendChild(help);

            var fieldsBox = document.createElement('div');
            fieldsBox.className = 'cms-hint cms-fields-box';
            fieldsBox.textContent = 'Loading available fields…';
            wrap.appendChild(fieldsBox);
            fetch('/cmsbuilder/contentsourcefields?sourceType=' + encodeURIComponent(b.sourceType))
                .then(function (r) { return r.json(); })
                .then(function (fields) {
                    fieldsBox.innerHTML = 'Available: ' + fields.map(function (f) {
                        return '<code>{{' + f.fieldName + '}}</code>';
                    }).join(' ');
                })
                .catch(function () { fieldsBox.textContent = 'Could not load fields.'; });
        }
        return wrap;
    }

    function responsiveEditor(node) {
        var wrap = document.createElement('div');
        ['desktop', 'tablet', 'mobile'].forEach(function (bp) {
            var row = document.createElement('label');
            row.className = 'cms-check';
            var cb = document.createElement('input');
            cb.type = 'checkbox';
            cb.checked = !!(node.responsive && node.responsive[bp] && node.responsive[bp].hidden);
            cb.onchange = function () {
                var hit = find(node.id);
                snapshot();
                if (!hit.node.responsive) { hit.node.responsive = {}; }
                if (cb.checked) {
                    hit.node.responsive[bp] = { hidden: true, style: {} };
                } else {
                    delete hit.node.responsive[bp];
                }
                afterStructuralChange();
            };
            row.appendChild(cb);
            row.appendChild(document.createTextNode(' Hide on ' + bp));
            wrap.appendChild(row);
        });
        return wrap;
    }

    // ---------- palette ---------------------------------------------------

    function openPalette(parentId) {
        var host = document.getElementById('nodePalette');
        var body = document.getElementById('nodePaletteBody');
        if (!host || !body) { return; }
        body.innerHTML = '';

        var allowed = state.catalogList.filter(function (d) {
            return canContain(parentId ? (find(parentId).node.type) : null, d.type);
        });

        if (!allowed.length) {
            body.innerHTML = '<p class="cms-empty">Nothing can be added inside this element.</p>';
        }

        var byCategory = {};
        allowed.forEach(function (d) {
            (byCategory[d.category] = byCategory[d.category] || []).push(d);
        });

        Object.keys(byCategory).forEach(function (cat) {
            var h = document.createElement('div');
            h.className = 'cms-settings-group-title';
            h.textContent = cat;
            body.appendChild(h);

            var grid = document.createElement('div');
            grid.className = 'cms-palette-grid';
            byCategory[cat].forEach(function (d) {
                var b = document.createElement('button');
                b.type = 'button';
                b.className = 'cms-palette-card';
                b.innerHTML = '<i class="fa ' + d.icon + '"></i><span>' + d.label + '</span>';
                b.onclick = function () { closePalette(); addNode(parentId, d.type); };
                grid.appendChild(b);
            });
            body.appendChild(grid);
        });

        host.style.display = 'flex';
    }

    function closePalette() {
        var host = document.getElementById('nodePalette');
        if (host) { host.style.display = 'none'; }
    }

    // ---------- toolbar ---------------------------------------------------

    function renderToolbar() {
        var u = document.getElementById('btnUndo');
        var r = document.getElementById('btnRedo');
        var s = document.getElementById('btnSave');
        if (u) { u.classList.toggle('disabled', state.undo.length === 0); }
        if (r) { r.classList.toggle('disabled', state.redo.length === 0); }
        if (s) { s.classList.toggle('dirty', state.dirty); }
        var badge = document.getElementById('dirtyBadge');
        if (badge) { badge.style.display = state.dirty ? 'inline' : 'none'; }
    }

    function flash(msg, isError) {
        var el = document.getElementById('builderFlash');
        if (!el) { return; }
        el.textContent = msg;
        el.className = 'cms-flash' + (isError ? ' error' : '');
        el.style.display = 'inline-block';
        clearTimeout(el._t);
        el._t = setTimeout(function () { el.style.display = 'none'; }, 2200);
    }

    // ---------- init ------------------------------------------------------

    function init(options) {
        state.pageId = options.pageId;
        state.doc = options.document || { schemaVersion: 1, root: [] };
        if (!state.doc.root) { state.doc.root = []; }
        state.catalogList = options.nodeTypes || [];
        state.contentSources = options.contentSources || [];
        state.catalogList.forEach(function (d) { state.catalog[d.type] = d; });

        // Canvas -> builder selection.
        window.addEventListener('message', function (e) {
            var data = e.data || {};
            if (data.type === 'cms-node-selected') {
                select(data.nodeId, true);
            } else if (data.type === 'cms-canvas-ready') {
                state.canvasReady = true;
                if (state.selectedId) { highlightInCanvas(state.selectedId, false); }
            }
        });

        document.addEventListener('keydown', function (e) {
            var mod = e.ctrlKey || e.metaKey;
            if (!mod) { return; }
            var k = e.key.toLowerCase();
            if (k === 'z' && !e.shiftKey) { e.preventDefault(); undo(); }
            else if ((k === 'z' && e.shiftKey) || k === 'y') { e.preventDefault(); redo(); }
            else if (k === 's') { e.preventDefault(); saveAndReload(); }
        });

        window.addEventListener('beforeunload', function (e) {
            if (state.dirty) { e.preventDefault(); e.returnValue = ''; }
        });

        // The toolbar's viewport buttons and the settings panel's device tabs are one
        // control: choosing a device both resizes the canvas and switches which layer
        // the design controls edit.
        document.querySelectorAll('.cms-viewport-btn').forEach(function (b) {
            b.addEventListener('click', function () {
                var key = b.getAttribute('data-device');
                if (key) { setDevice(key); }
            });
        });

        renderTree();
        renderSettings();
        renderToolbar();
    }

    return {
        init: init,
        undo: undo,
        redo: redo,
        save: saveAndReload,
        addSection: function () { openPalette(null); },
        setDevice: setDevice,
        device: function () { return state.device; },
        openPalette: openPalette,
        closePalette: closePalette
    };
})();
