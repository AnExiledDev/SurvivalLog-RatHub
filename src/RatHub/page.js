// Rat Hub's web half. Runs in Root.html, the document every game page iframe sits in. Draws the window over all of
// them in the warm gold look of the other mod windows: the rat cages at home on the left with the rats in them, and the
// live rats in the bag and storage on the right. It also puts a rat button in the HUD's tool column through Exiled's
// Toolkit. Talks to the plugin through the Toolkit's send ("slmod|rathub|<verb>") and is driven by window.__slrathub.
(function () {
  if (window.__slrathub) return;

  var PREFIX = 'slmod|rathub|';
  var HUD_CLASS = 'rh-hud-btn';
  // Where the button sits in the tool column among the other mods' buttons (Exiled's Toolkit sorts them by this).
  var DOCK_ORDER = 70;
  var UI_SIZE_NAME = 'RatHub';
  var BUSY_TIMEOUT_MS = 5000;
  var SVG_NS = 'http://www.w3.org/2000/svg';
  var RAT_PATH = 'M4 15c0-4 3.2-7 7.2-7 1 0 1.9.2 2.7.5A3 3 0 0 1 20 10a3 3 0 0 1-1.7 2.7c.5.7.7 1.4.7 2.3 0 .6-.4 1-1 1H5c-.6 0-1-.4-1-1zm0 2c-1.7 0-3 1.3-3 3h2c0-.6.4-1 1-1h3v-2z';
  var LOCAL = { pick: true };
  var SCROLLERS = ['rh-cages', 'rh-loose'];

  var state = { data: emptyData(), isOpen: false, isLive: false, key: '', picked: 0 };
  var ui = null;
  var isBusy = false;
  var busyTimer = 0;
  var hasReportedHudPlaced = false;

  // The Toolkit's page API (window.ExiledToolkit). The game can run its script after this one, so this stays null
  // until it has; the HUD button and the messages to the plugin start then.
  var etk = null;
  var hudButton = null;

  function emptyData() {
    return { game: false, home: false, filling: 0, cages: [], loose: [] };
  }

  // The plugin sends the words in the game's language before every call, so a missing one is a bug; its key shows. A
  // count (PageCounts) takes the line for its number, which goes first.
  function say(key) {
    var words = window.__slrathubWords || {};

    if (words[key + '.one'] !== undefined && window.ExiledText) {
      var args = Array.prototype.slice.call(arguments, 1);

      return window.ExiledText.countNamed.apply(null, [words, key, Number(args[0])].concat(args.slice(1)));
    }

    var text = words[key] || key;

    for (var i = 1; i < arguments.length; i++) text = text.split('{' + (i - 1) + '}').join(String(arguments[i]));

    return text;
  }

  function send(message) {
    if (etk) etk.send(PREFIX, message);
  }

  // One press at a time: a double click would otherwise ask twice. Every press is answered by a status line, which
  // frees the buttons; the timer frees them anyway if that answer never comes.
  function sendAction(message) {
    if (isBusy) return;

    isBusy = true;
    clearTimeout(busyTimer);
    busyTimer = setTimeout(clearBusy, BUSY_TIMEOUT_MS);
    send(message);
  }

  function clearBusy() {
    isBusy = false;
    clearTimeout(busyTimer);
  }

  function el(tag, className, text) {
    var node = document.createElement(tag);

    if (className) node.className = className;
    if (text != null) node.textContent = text;

    return node;
  }

  function add(parent) {
    for (var i = 1; i < arguments.length; i++) {
      if (arguments[i]) parent.appendChild(arguments[i]);
    }

    return parent;
  }

  function act(node, action, args) {
    node.setAttribute('data-act', action);

    if (args != null) node.setAttribute('data-args', String(args));

    return node;
  }

  function button(text, action, args, isEnabled, extraClass) {
    var node = act(el('button', 'rh-btn' + (extraClass ? ' ' + extraClass : ''), text), action, args);

    if (!isEnabled) node.disabled = true;

    return node;
  }

  function svg(path) {
    var node = document.createElementNS(SVG_NS, 'svg');
    var shape = document.createElementNS(SVG_NS, 'path');

    node.setAttribute('viewBox', '0 0 24 24');
    node.setAttribute('class', 'rh-svg');
    shape.setAttribute('d', path);
    shape.setAttribute('fill', 'currentColor');
    node.appendChild(shape);

    return node;
  }

  var CSS = [
    '#rh-root{--rh-accent:#FFC83A;--rh-glow:rgba(255,200,58,.35);--rh-text:#f0e8d8;--rh-text2:#cbbfa8;--rh-text3:#a89a82;--rh-line:rgba(220,188,120,.2);--rh-soft:rgba(220,188,120,.11);--rh-card:rgba(70,58,44,.55);--rh-red:#e53935;position:fixed;inset:0;z-index:2147483000;display:none;align-items:center;justify-content:center;background:rgba(10,6,2,.45);font-family:"Noto Sans SC","Microsoft YaHei","PingFang SC",sans-serif;color:var(--rh-text);user-select:none}',
    '#rh-root *{box-sizing:border-box}',
    '.rh-plate{position:relative;width:min(1400px,96vw);height:min(780px,92vh);display:flex;flex-direction:column;gap:12px;padding:18px 22px;border-radius:4px;border:1px solid rgba(220,188,120,.28);background:radial-gradient(ellipse at 15% 0%,rgba(150,100,40,.3),transparent 55%),linear-gradient(180deg,#3a3129 0%,#2b241d 55%,#241e18 100%);box-shadow:0 30px 90px rgba(0,0,0,.7),inset 0 1px 0 rgba(255,230,180,.08)}',
    '.rh-plate::before{content:"";position:absolute;top:0;left:0;right:0;height:2px;background:linear-gradient(90deg,transparent 10%,var(--rh-accent) 50%,transparent 90%);opacity:.6}',
    '.rh-svg{width:15px;height:15px;flex:none}',
    '.rh-hd{display:flex;align-items:center;gap:16px}',
    '.rh-logo{width:40px;height:40px;flex:none;border-radius:4px;display:flex;align-items:center;justify-content:center;background:linear-gradient(180deg,#ffd25a,#e8a91c);border:1px solid #ffd36a;color:#2a1f10;box-shadow:0 0 14px rgba(255,200,58,.25)}',
    '.rh-logo .rh-svg{width:26px;height:26px}',
    '.rh-ttl{font-size:26px;letter-spacing:6px;color:#fff;line-height:1;white-space:nowrap}',
    '.rh-ttl small{display:block;font-size:12px;letter-spacing:1px;color:var(--rh-text3);margin-top:5px}',
    '.rh-sp{flex:1}',
    '.rh-body{flex:1;min-height:0;display:flex;gap:12px}',
    '.rh-well{flex:1;min-width:0;display:flex;flex-direction:column;background:linear-gradient(180deg,rgba(58,48,38,.75),rgba(44,36,28,.75));border:1px solid var(--rh-line);border-radius:4px;min-height:0;overflow:hidden}',
    '.rh-list{flex:1;min-height:0;overflow-y:auto;display:flex;flex-direction:column;gap:6px;padding:0 12px 12px}',
    '.rh-list::-webkit-scrollbar{width:6px}',
    '.rh-list::-webkit-scrollbar-thumb{background:rgba(255,200,58,.35);border-radius:3px}',
    '.rh-sect{font-size:15px;font-weight:700;letter-spacing:3px;color:var(--rh-accent);text-shadow:0 0 12px var(--rh-glow);display:flex;align-items:center;gap:10px;padding:14px 16px 8px;text-transform:uppercase}',
    '.rh-sect::before{content:"";width:4px;height:16px;background:var(--rh-accent);box-shadow:0 0 8px var(--rh-glow)}',
    '.rh-sect::after{content:"";flex:1;height:1px;background:linear-gradient(90deg,rgba(255,200,58,.25),transparent)}',
    '.rh-btn{font:inherit;font-size:13px;color:var(--rh-text);padding:6px 12px;border-radius:4px;border:1px solid var(--rh-line);background:linear-gradient(180deg,rgba(92,78,60,.9),rgba(66,55,42,.92));cursor:pointer;white-space:nowrap;display:inline-flex;gap:6px;align-items:center}',
    '.rh-btn:hover:not(:disabled){border-color:var(--rh-accent);background:linear-gradient(180deg,rgba(110,90,58,.95),rgba(80,64,40,.95))}',
    '.rh-btn:disabled{opacity:.4;cursor:default}',
    '.rh-btn.rh-sm{font-size:12px;padding:3px 9px}',
    '.rh-btn.rh-x{width:30px;height:30px;padding:0;font-size:18px;justify-content:center}',
    '.rh-btn.rh-gold{color:#2a1f10;font-weight:700;border-color:#ffd36a;background:linear-gradient(180deg,#ffd25a,#e8a91c)}',
    '.rh-btn.rh-gold:hover:not(:disabled){background:linear-gradient(180deg,#ffdf80,#f0b52a)}',
    '.rh-bulk{display:flex;gap:10px;align-items:center;flex-wrap:wrap;padding:0 12px 10px}',
    '.rh-cage{border-radius:4px;background:var(--rh-card);border:1px solid var(--rh-soft);padding:8px 10px;display:flex;flex-direction:column;gap:5px;cursor:pointer}',
    '.rh-cage:hover{border-color:rgba(255,200,58,.45)}',
    '.rh-cage.rh-on{border-color:var(--rh-accent);box-shadow:0 0 12px rgba(255,200,58,.18)}',
    '.rh-ch{display:flex;align-items:center;gap:10px}',
    '.rh-ch b{flex:1;font-size:14px;font-weight:600;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}',
    '.rh-n{font-size:13px;color:var(--rh-accent);font-weight:600;white-space:nowrap}',
    '.rh-row{display:flex;align-items:center;gap:10px;padding:5px 8px;border-radius:4px;background:rgba(20,14,8,.3)}',
    '.rh-row.rh-big{padding:8px 10px;background:var(--rh-card);border:1px solid var(--rh-soft)}',
    '.rh-ico{width:28px;height:28px;flex:none;object-fit:contain}',
    '.rh-nm{flex:1;min-width:0;display:flex;flex-direction:column;gap:2px}',
    '.rh-nm b{font-size:13px;font-weight:600;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}',
    '.rh-nm small{font-size:12px;color:var(--rh-text3)}',
    '.rh-nm small.rh-low{color:#ff8a80}',
    '.rh-empty{font-size:12px;color:var(--rh-text3);padding:3px 8px}',
    '.rh-badge{flex:none;font-size:11px;padding:2px 7px;border-radius:3px;background:rgba(255,255,255,.08);color:var(--rh-text3);white-space:nowrap}',
    '.rh-note{padding:16px;color:var(--rh-text3);font-size:14px;text-align:center}',
    '.rh-hint{padding:0 16px 8px;font-size:12px;color:var(--rh-text3)}',
    '.rh-foot{display:flex;gap:14px;align-items:center;font-size:13px;color:var(--rh-text3);border-top:1px solid var(--rh-soft);padding-top:10px}',
    '.rh-status{flex:1;color:var(--rh-text2)}'
  ].join('\n');

  function build() {
    if (ui && document.body.contains(ui.root)) return;

    var root = el('div');
    root.id = 'rh-root';
    var plate = el('div', 'rh-plate unity-interactive');
    var head = el('div', 'rh-hd');
    var body = el('div', 'rh-body');
    var foot = el('div', 'rh-foot');
    var status = el('div', 'rh-status');
    var keys = el('div');

    add(foot, status, keys);
    add(plate, head, body, foot);
    root.appendChild(plate);

    document.body.appendChild(root);
    root.addEventListener('click', onClick);
    // Clicks inside the window must not reach the game pages underneath; the mask itself closes nothing on purpose.
    root.addEventListener('mousedown', function (e) { e.stopPropagation(); });

    ui = { root: root, plate: plate, head: head, body: body, status: status, keys: keys };

    if (etk) dressPanel();
  }

  function dressPanel() {
    etk.addStyle(document, 'rh-style', CSS);
    etk.size(ui.root, { mod: UI_SIZE_NAME, fit: ui.plate });
  }

  function onClick(e) {
    var target = e.target.closest('[data-act]');

    if (!target) return;

    e.stopPropagation();

    if (target.disabled) return;

    var action = target.getAttribute('data-act');
    var args = target.getAttribute('data-args');

    if (LOCAL[action]) {
      state.picked = Number(args);
      render();

      return;
    }

    // Opening or shutting the window gets no status line back, so it must not hold the buttons busy.
    if (action === 'close' || action === 'toggle') {
      send(action);

      return;
    }

    sendAction(args ? action + '|' + args : action);
  }

  function sect(text) {
    return el('div', 'rh-sect', text);
  }

  function hasRoom(cage) {
    return cage.rats.length < cage.slots;
  }

  // The cage a Put in cage press uses and Fill all cages starts with: the one the player clicked while it still stands
  // and has room, else the first with room. null when none has room.
  function targetCage() {
    var cages = state.data.cages || [];
    var picked = cages.filter(function (cage) { return cage.id === state.picked && hasRoom(cage); })[0];
    var first = cages.filter(hasRoom)[0];
    var cage = picked || first;

    return cage || null;
  }

  function render() {
    var scrolls = {};

    SCROLLERS.forEach(function (name) {
      var node = ui.body.querySelector('.' + name);

      if (node) scrolls[name] = node.scrollTop || 0;
    });

    renderHead();
    ui.body.textContent = '';

    if (!state.data.game) ui.body.appendChild(add(el('div', 'rh-well'), el('div', 'rh-note', say('noGame'))));
    else if (!state.data.home) ui.body.appendChild(add(el('div', 'rh-well'), el('div', 'rh-note', state.data.note || say('noGame'))));
    else add(ui.body, cageWell(), looseWell());

    SCROLLERS.forEach(function (name) {
      var node = ui.body.querySelector('.' + name);

      if (node && scrolls[name]) node.scrollTop = scrolls[name];
    });

    renderKeys();
  }

  function renderHead() {
    var ttl = add(el('div', 'rh-ttl', say('title')), el('small', '', say('subtitle')));

    ui.head.textContent = '';
    add(ui.head, add(el('div', 'rh-logo'), svg(RAT_PATH)), ttl, el('div', 'rh-sp'), button('X', 'close', null, true, 'rh-x'));
  }

  function icon(src) {
    if (!src) return null;

    var node = el('img', 'rh-ico');
    node.src = src;

    return node;
  }

  // Days on screen as the plugin rounded them. Under a day left shows red, as the rat is about to die.
  function daysLine(text, days) {
    return el('small', days < 1 ? 'rh-low' : '', text);
  }

  // ===== The cages =====

  function cageWell() {
    var cages = state.data.cages || [];
    var well = el('div', 'rh-well');
    var list = el('div', 'rh-list rh-cages');
    var target = targetCage();

    add(well, sect(say('cages')));

    if (cages.length === 0) list.appendChild(el('div', 'rh-note', say('noCages')));
    else well.appendChild(el('div', 'rh-hint', say('pickCage')));

    cages.forEach(function (cage) { list.appendChild(cageCard(cage, target && target.id === cage.id)); });

    return add(well, list);
  }

  function cageCard(cage, isTarget) {
    var card = act(el('div', 'rh-cage' + (isTarget ? ' rh-on' : '')), 'pick', cage.id);
    var head = add(el('div', 'rh-ch'), el('b', '', cage.name), el('span', 'rh-n', say('count', cage.slots, cage.rats.length)));

    card.appendChild(head);

    cage.rats.forEach(function (rat) {
      var name = add(el('div', 'rh-nm'), el('b', '', rat.name), daysLine(say('daysOf', rat.max, rat.days), rat.days));

      card.appendChild(add(el('div', 'rh-row'), icon(rat.icon), name, button(say('take'), 'take', cage.id + '|' + rat.slot, true, 'rh-sm')));
    });

    if (hasRoom(cage)) card.appendChild(el('div', 'rh-empty', say('empty') + ' x' + (cage.slots - cage.rats.length)));

    return card;
  }

  // ===== The loose rats =====

  function looseWell() {
    var data = state.data;
    var loose = data.loose || [];
    var well = el('div', 'rh-well');
    var list = el('div', 'rh-list rh-loose');
    var target = targetCage();
    var canFill = !!target && loose.some(function (rat) { return rat.ok; }) && !(data.filling > 0);
    var bulk = add(el('div', 'rh-bulk'), button(say('fill'), 'fill', target ? target.id : null, canFill, 'rh-gold'));

    if (data.filling > 0) bulk.appendChild(el('span', 'rh-n', say('filling', data.filling)));
    else if (target) bulk.appendChild(el('span', 'rh-hint', say('goesTo', target.name)));
    else if ((data.cages || []).length > 0) bulk.appendChild(el('span', 'rh-hint', say('allFull')));

    add(well, sect(say('loose')), bulk);

    if (loose.length === 0) list.appendChild(el('div', 'rh-note', say('noLoose')));

    loose.forEach(function (rat) { list.appendChild(looseRow(rat, target)); });

    return add(well, list);
  }

  function looseRow(rat, target) {
    var name = add(el('div', 'rh-nm'), el('b', '', rat.name), daysLine(say('daysIn', rat.days, rat.place), rat.days));
    var row = add(el('div', 'rh-row rh-big'), icon(rat.icon), name);

    if (!rat.ok) return add(row, el('span', 'rh-badge', say('cantCage')));

    return add(row, button(say('put'), 'put', target ? rat.id + '|' + target.id : null, !!target, 'rh-sm'));
  }

  function renderKeys() {
    ui.keys.textContent = state.key ? say('keyClose', state.key) : say('escClose');
  }

  function open(data) {
    build();
    state.data = data || state.data;
    state.isOpen = true;
    ui.status.textContent = '';
    ui.root.style.display = 'flex';
    render();
  }

  function setData(data) {
    state.data = data || state.data;

    if (state.isOpen) render();
  }

  function close() {
    state.isOpen = false;

    if (ui) ui.root.style.display = 'none';
  }

  function status(text) {
    build();
    clearBusy();

    // With the window closed the plugin shows the line as an Exiled's Toolkit toast instead.
    if (state.isOpen) ui.status.textContent = text;
  }

  function live(isLive, key) {
    state.isLive = !!isLive;
    state.key = key || '';

    if (ui && state.isOpen) renderKeys();

    showHudState();
  }

  function showHudState() {
    if (!hudButton) return;

    hudButton.update({ shown: state.isLive, key: state.key, tip: say('tip') });
  }

  function noteHudPlaced() {
    if (!hasReportedHudPlaced) send('diag|HUD button placed in the tool column');
    hasReportedHudPlaced = true;
  }

  function startWithToolkit(api) {
    etk = api;

    if (ui) dressPanel();

    hudButton = etk.addHudButton({
      id: HUD_CLASS, order: DOCK_ORDER, icon: RAT_PATH, title: 'Rat Hub', tip: say('tip'), key: state.key, shown: state.isLive,
      onClick: function () { send('toggle'); },
      onPlace: noteHudPlaced
    });
    send('ready');
  }

  window.__slrathub = { open: open, setData: setData, close: close, status: status, live: live };
  (window.ExiledToolkitReady = window.ExiledToolkitReady || []).push(startWithToolkit);
})();
