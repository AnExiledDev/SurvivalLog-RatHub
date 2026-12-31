// Rat Hub's web half. Runs in Root.html, the document every game page iframe sits in. Draws the window over all of
// them in the look the mods share (ExiledLook): the live rats in the bag, storage and traps on the left, and the rat
// cages at home on the right with their rats, power and food. It also puts a rat button in the HUD's tool column through
// Exiled's Toolkit. Talks to the plugin through the Toolkit's send ("slmod|rathub|<verb>") and is driven by
// window.__slrathub. A refresh keeps every node and writes only what changed.
(function () {
  if (window.__slrathub) return;

  var PREFIX = 'slmod|rathub|';
  var HUD_CLASS = 'rh-hud-btn';
  // Where the button sits in the tool column among the other mods' buttons (Exiled's Toolkit sorts them by this).
  var DOCK_ORDER = 70;
  var UI_SIZE_NAME = 'RatHub';
  var BUSY_TIMEOUT_MS = 5000;
  // The second click of a double click comes this soon after the first, about this close to it.
  var DOUBLE_CLICK_MS = 500;
  var DOUBLE_CLICK_PX = 6;
  var SVG_NS = 'http://www.w3.org/2000/svg';
  var RAT_PATH = 'M4 15c0-4 3.2-7 7.2-7 1 0 1.9.2 2.7.5A3 3 0 0 1 20 10a3 3 0 0 1-1.7 2.7c.5.7.7 1.4.7 2.3 0 .6-.4 1-1 1H5c-.6 0-1-.4-1-1zm0 2c-1.7 0-3 1.3-3 3h2c0-.6.4-1 1-1h3v-2z';
  var BOLT_PATH = 'M13 2 4 14h6l-1 8 9-12h-6z';
  // How many cages and loose rats are drawn at first, and how many more each time the end of the list comes near.
  var CAGE_STEP = 8;
  var LOOSE_STEP = 30;
  // The game's reasons for a cage making no power, by number: [word, pill colour].
  var STOPS = [['run', ' good'], ['noRats', ''], ['noFood', ' bad'], ['mains', ''], ['battery', '']];
  // What a feed changes, by the plugin's number.
  var FEEDS = ['feed0', 'feed1', 'feed2'];

  var state = { data: emptyData(), isOpen: false, isLive: false, key: '', picked: 0, cages: CAGE_STEP, loose: LOOSE_STEP };
  var ui = null;
  var isBusy = false;
  var busyTimer = 0;
  var lastMove = { at: 0, x: 0, y: 0 };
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

  // One press at a time. Every press is answered by a status line, which frees the buttons; the timer frees them anyway
  // if that answer never comes.
  function sendAction(message) {
    if (isBusy) return;

    isBusy = true;
    clearTimeout(busyTimer);
    busyTimer = setTimeout(clearBusy, BUSY_TIMEOUT_MS);
    send(message);
  }

  // The next rat moves up into the spot of the one that just left, so the second click of a double click would move that
  // one too.
  function isSecondClick(e) {
    var now = Date.now();
    var isSecond = now - lastMove.at < DOUBLE_CLICK_MS && Math.abs(e.clientX - lastMove.x) <= DOUBLE_CLICK_PX && Math.abs(e.clientY - lastMove.y) <= DOUBLE_CLICK_PX;

    if (!isSecond) lastMove = { at: now, x: e.clientX, y: e.clientY };

    return isSecond;
  }

  function clearBusy() {
    isBusy = false;
    clearTimeout(busyTimer);
  }

  function el(tag, className, text) {
    return look().el(document, tag, className, text);
  }

  // The shared look, which the plugin sends ahead of this script.
  function look() {
    return window.ExiledLook;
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

  function svg(path) {
    var node = document.createElementNS(SVG_NS, 'svg');
    var shape = document.createElementNS(SVG_NS, 'path');

    node.setAttribute('viewBox', '0 0 24 24');
    shape.setAttribute('d', path);
    shape.setAttribute('fill', 'currentColor');
    node.appendChild(shape);

    return node;
  }

  var CSS = [
    '#rh-root{z-index:2147483000}',
    '.rh-plate{width:min(1400px,96vw);height:min(800px,92vh)}',
    '.rh-note{display:flex;flex:1}',
    '.rh-side{width:380px}',
    '.rh-side .ex-go{margin-right:8px}',
    '.rh-goes{min-height:34px;margin-right:8px}',
    '.rh-loose>.ex-row{min-height:50px;margin-bottom:4px}',
    '.rh-loose .ex-two>*,.rh-cage .ex-two>small{white-space:normal}',
    '.rh-cage{display:flex;gap:16px;margin-bottom:8px}',
    '.rh-facts{display:flex;flex-direction:column;flex:none;gap:7px;width:286px}',
    '.rh-top{display:flex;align-items:center;gap:10px}',
    '.rh-top>img{width:44px;height:44px;flex:none;object-fit:contain}',
    '.rh-top .ex-name{font-size:15px;overflow-wrap:anywhere}',
    '.rh-top>div{display:flex;flex-direction:column;align-items:flex-start;gap:4px;min-width:0}',
    '.rh-power{display:flex;align-items:center;gap:6px}',
    '.rh-power svg,.rh-plate .ex-fig svg{width:16px;height:16px;flex:none;color:#ffc933}',
    '.rh-power span{flex:1;min-width:0}',
    '.rh-food{display:flex;align-items:center;gap:8px}',
    '.rh-bonus{display:flex;flex-direction:column;gap:2px;font-size:12px}',
    '.rh-bonus:empty{display:none}',
    '.rh-bonus>div{display:flex;justify-content:space-between;gap:8px}',
    '.rh-pets{display:flex;align-items:center;gap:8px;font-size:12px}',
    '.rh-pets span{flex:1;min-width:0;color:#d9cfc0}',
    '.rh-in{display:flex;flex-direction:column;flex:1;gap:8px;min-width:0}',
    '.rh-in .ex-h em{margin-left:auto}',
    '.rh-rats{display:grid;grid-template-columns:repeat(auto-fill,minmax(192px,1fr));gap:6px}',
    '.rh-rat{display:flex;align-items:center;gap:8px;min-height:52px;padding:4px 8px 4px 5px;border:0;border-radius:8px;background:#17130f;color:inherit;font:inherit;text-align:left;cursor:pointer;contain:content}',
    '.rh-rat:hover{background:#40372d}',
    '.rh-rat>img{width:40px;height:40px;flex:none;object-fit:contain}',
    '.rh-rat .rh-out{display:none;color:#ffc933}',
    '.rh-rat:hover .rh-out{display:block}',
    '.rh-rat:hover .rh-left{display:none}',
    '.rh-rat .ex-bar{margin-top:4px}',
    '.rh-free{display:flex;align-items:center;justify-content:center;min-height:52px;border:2px dashed #40372d;border-radius:8px;color:#a9a196;font-size:12px}'
  ].join('\n');

  function build() {
    if (ui && document.body.contains(ui.root)) return;

    var root = el('div', 'ex-ui ex-mask');
    root.id = 'rh-root';
    root.style.display = 'none';

    ui = {
      root: root, plate: el('div', 'ex-win rh-plate unity-interactive'), title: el('div', 'ex-title'), sub: el('div', 'ex-sub'),
      figs: el('div', 'ex-figs'), power: figure(svg(BOLT_PATH)), caged: figure(), hungry: figure(), dying: figure(),
      body: el('div', 'ex-cols'), note: el('div', 'ex-note'), status: el('div', 'ex-say'), keys: el('div')
    };

    look().cls(ui.hungry, 'ex-fig ex-bad');
    look().cls(ui.dying, 'ex-fig ex-bad');
    ui.home = buildHome();
    ui.away = add(el('div', 'rh-note'), ui.note);
    add(ui.figs, ui.power, ui.caged, ui.hungry, ui.dying);

    var head = add(el('div', 'ex-head'), add(el('div', 'ex-logo'), svg(RAT_PATH)), add(el('div'), ui.title, ui.sub), el('div', 'ex-gap'), ui.figs, act(el('button', 'ex-x', 'X'), 'close'));

    add(ui.plate, head, ui.body, add(el('div', 'ex-foot'), ui.status, ui.keys));
    root.appendChild(ui.plate);
    document.body.appendChild(root);
    root.addEventListener('click', onClick);
    // Clicks inside the window must not reach the game pages underneath; the mask itself closes nothing on purpose.
    root.addEventListener('mousedown', function (e) { e.stopPropagation(); });

    if (etk) dressPanel();
  }

  function figure(icon) {
    var node = el('div', 'ex-fig');

    node.say = el('span');

    return add(node, icon, node.say);
  }

  // The two columns. They stay built while the player is away, out of the window.
  function buildHome() {
    var side = el('div', 'ex-side rh-side');
    var main = el('div', 'ex-main');

    ui.looseHead = el('span');
    ui.looseCount = el('em');
    ui.fill = act(el('button', 'ex-go'), 'fill');
    ui.goes = el('div', 'ex-soft rh-goes');
    ui.noLoose = el('div', 'ex-note');
    ui.loose = el('div', 'ex-scroll rh-loose');
    ui.cagesHead = el('span');
    ui.hint = el('em');
    ui.noCages = el('div', 'ex-note');
    ui.cages = el('div', 'ex-scroll rh-cages');

    add(side, add(el('div', 'ex-h'), ui.looseHead, ui.looseCount), ui.fill, ui.goes, ui.noLoose, ui.loose);
    add(main, add(el('div', 'ex-h'), ui.cagesHead, ui.hint), ui.noCages, ui.cages);

    ui.moreLoose = look().grow(ui.loose, function () { drawMore('loose', LOOSE_STEP); });
    ui.moreCages = look().grow(ui.cages, function () { drawMore('cages', CAGE_STEP); });

    return [side, main];
  }

  function drawMore(name, step) {
    if (!state.isOpen || state[name] >= (state.data[name] || []).length) return;

    state[name] += step;

    if (name === 'loose') renderLoose(targetCage());
    else renderCages(targetCage());
  }

  function dressPanel() {
    look().dress(document);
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

    if (action === 'pick') {
      state.picked = Number(args);
      render();

      return;
    }

    // Opening or shutting the window gets no status line back, so it must not hold the buttons busy.
    if (action === 'close' || action === 'toggle') {
      send(action);

      return;
    }

    if (isBusy || ((action === 'take' || action === 'put') && isSecondClick(e))) return;

    sendAction(args ? action + '|' + args : action);
  }

  function hasRoom(cage) {
    return cage.rats.length < cage.slots;
  }

  // The cage a Put in cage press uses and Fill all cages starts with: the one the player clicked while it still stands
  // and has room, else the first with room. null when none has room.
  function targetCage() {
    var cages = state.data.cages || [];
    var picked = cages.filter(function (cage) { return cage.id === state.picked && hasRoom(cage); })[0];

    return picked || cages.filter(hasRoom)[0] || null;
  }

  function render() {
    var data = state.data;
    var isHome = !!(data.game && data.home);

    look().text(ui.title, say('title'));
    look().text(ui.sub, say('subtitle'));
    renderFigures(isHome);
    renderKeys();
    showBody(isHome ? ui.home : [ui.away]);

    if (!isHome) {
      look().text(ui.note, data.game && data.note || say('noGame'));

      return;
    }

    var target = targetCage();

    renderLoose(target);
    renderCages(target);
  }

  function showBody(nodes) {
    if (nodes[0].parentNode === ui.body) return;

    ui.body.textContent = '';
    nodes.forEach(function (node) { ui.body.appendChild(node); });
  }

  // ===== The figures along the top =====

  function renderFigures(isHome) {
    var cages = isHome ? state.data.cages || [] : [];
    var rats = 0;
    var power = 0;
    var hungry = 0;
    var dying = isHome ? countDying(state.data.loose || []) : 0;

    cages.forEach(function (cage) {
      rats += cage.rats.length;

      if (cage.stop === 0) power += cage.power;
      if (cage.stop === 2) hungry++;

      dying += countDying(cage.rats);
    });

    fill(ui.power, cages.some(function (cage) { return cage.stop !== undefined; }), say('power', tenth(power)));
    fill(ui.caged, cages.length > 0, say('caged', rats));
    fill(ui.hungry, hungry > 0, say('hungry', hungry));
    fill(ui.dying, dying > 0, say('dying', dying));
  }

  function countDying(rats) {
    return rats.filter(function (rat) { return rat.days < 1; }).length;
  }

  function fill(node, isShown, text) {
    look().show(node, isShown);
    look().text(node.say, text);
  }

  function tenth(n) {
    return Math.round(n * 10) / 10;
  }

  // ===== The cages =====

  function renderCages(target) {
    var cages = state.data.cages || [];

    look().text(ui.cagesHead, say('cages'));
    look().text(ui.hint, cages.length ? say('pickCage') : '');
    look().show(ui.noCages, !cages.length);
    look().text(ui.noCages, say('noCages'));
    look().show(ui.cages, cages.length > 0);
    look().list(ui.cages, cages.slice(0, state.cages), idOf, makeCage, function (card, cage) { drawCage(card, cage, !!target && target.id === cage.id); });

    if (state.cages < cages.length) ui.moreCages.again();
  }

  function idOf(thing) {
    return thing.id;
  }

  function makeCage() {
    var card = act(el('div'), 'pick');
    var top = el('div', 'rh-top');
    var facts = el('div', 'rh-facts');
    var part = card.rhBits = {
      icon: el('img'), name: el('div', 'ex-name'), pill: el('span'), power: el('div', 'rh-power'), makes: el('span'), each: el('small', 'ex-soft'),
      food: el('div', 'rh-food'), meal: el('div'), mealIcon: el('img'), foodDays: el('b'), foodText: el('small'), eating: el('small'),
      bonus: el('div', 'rh-bonus'), pets: el('div', 'rh-pets'), petText: el('span'), petSwitch: act(el('button'), 'pets'),
      count: el('span'), rats: el('div', 'rh-rats'), free: el('div', 'rh-free')
    };

    part.rats.appendChild(part.free);
    part.rats.__exEnd = part.free;
    add(top, part.icon, add(el('div'), part.name, part.pill));
    add(part.power, svg(BOLT_PATH), part.makes, part.each);
    add(part.food, add(part.meal, part.mealIcon), add(el('div', 'ex-two'), part.foodDays, part.foodText, part.eating));
    add(part.pets, part.petText, part.petSwitch);
    add(facts, top, part.power, part.food, part.bonus, part.pets);

    return add(card, facts, add(el('div', 'rh-in'), add(el('div', 'ex-h'), part.count), part.rats));
  }

  function drawCage(card, cage, isTarget) {
    var part = card.rhBits;

    look().cls(card, 'ex-card act rh-cage' + (isTarget ? ' on' : ''));
    look().attr(card, 'data-args', cage.id);
    look().img(part.icon, cage.icon);
    look().text(part.name, cage.name);
    look().text(part.count, say('count', cage.slots, cage.rats.length));
    look().show(part.free, hasRoom(cage));
    look().text(part.free, say('free', cage.slots - cage.rats.length));
    look().list(part.rats, cage.rats, ratKey, makeRat, function (node, rat) { drawRat(node, rat, cage.id); });
    drawWork(part, cage);
  }

  // Everything but the rats. A cage the plugin could not read these for comes without them.
  function drawWork(part, cage) {
    var isKnown = cage.stop !== undefined;
    var stop = STOPS[cage.stop] || STOPS[1];
    var hasRats = cage.rats.length > 0;

    look().show(part.pill, isKnown);
    look().show(part.power, isKnown && hasRats);
    look().show(part.food, isKnown);
    look().show(part.pets, isKnown && cage.hasPet);

    if (!isKnown) {
      look().list(part.bonus, [], bonusKey, makeBonus, drawBonus);

      return;
    }

    look().cls(part.pill, 'ex-pill' + stop[1]);
    look().text(part.pill, say(stop[0]));
    look().text(part.makes, say(cage.stop === 0 ? 'power' : 'could', cage.power));
    look().text(part.each, say('each', cage.each));
    drawFood(part, cage, hasRats);
    look().list(part.bonus, bonuses(cage), bonusKey, makeBonus, drawBonus);
    look().text(part.petText, say('pets'));
    look().cls(part.petSwitch, 'ex-sw' + (cage.pets ? ' on' : ''));
    look().attr(part.petSwitch, 'data-args', cage.id + '|' + (cage.pets ? 0 : 1));
  }

  function drawFood(part, cage, hasRats) {
    var meal = cage.eating;
    var isOut = cage.stop === 2 || !cage.food;
    var isLow = hasRats && !isOut && cage.foodDays > 0 && cage.foodDays < 1;

    look().cls(part.meal, 'ex-ic sm' + (meal ? '' : ' none'));
    look().img(part.mealIcon, meal && meal.icon);
    look().text(part.foodDays, isOut ? say('noFood') : cage.foodDays > 0 ? say('foodDays', cage.foodDays) : say('satiety', cage.food));
    look().cls(part.foodDays, isOut && hasRats ? 'ex-bad' : isLow ? 'ex-warn' : '');
    look().show(part.foodText, !isOut && cage.foodDays > 0);
    look().text(part.foodText, say('satiety', cage.food));
    look().show(part.eating, !!meal);
    look().text(part.eating, meal ? say('eating', meal.name, Math.round(meal.left * 100)) : '');
  }

  // What raises the cage's numbers right now, as [what it does, how long is left].
  function bonuses(cage) {
    var lines = (cage.feeds || []).map(function (feed) {
      return [say(FEEDS[feed.kind], feed.percent), feed.hours < 48 ? say('hours', feed.hours) : say('days', tenth(feed.hours / 24))];
    });

    if (cage.cat > 0) lines.unshift([say(cage.catHere ? 'catHere' : 'catHome', cage.cat), '']);

    return lines;
  }

  function bonusKey(line) {
    return line[0];
  }

  function makeBonus() {
    return add(el('div', 'ex-good'), el('span'), el('small', 'ex-soft'));
  }

  function drawBonus(node, line) {
    look().text(node.firstChild, line[0]);
    look().text(node.lastChild, line[1]);
  }

  function ratKey(rat) {
    return rat.slot;
  }

  // The whole tile takes the rat out. Pointing at it swaps the days for "Take out".
  function makeRat() {
    var node = act(el('button', 'rh-rat'), 'take');
    var part = node.rhBits = { icon: el('img'), name: el('b'), left: el('small'), out: el('small', 'rh-out'), bar: el('div') };

    add(part.bar, el('i'));

    return add(node, part.icon, add(el('div', 'ex-two'), part.name, part.left, part.out, part.bar));
  }

  function drawRat(node, rat, cageId) {
    var part = node.rhBits;
    var share = rat.max > 0 ? rat.days / rat.max : 0;
    var tone = rat.days < 1 ? ' bad' : share < 0.25 ? ' warn' : '';

    look().attr(node, 'data-args', [cageId, rat.slot, rat.kind, rat.days].join('|'));
    look().img(part.icon, rat.icon);
    look().text(part.name, rat.name);
    look().text(part.left, say('daysOf', rat.max, rat.days));
    look().cls(part.left, 'rh-left' + daysTone(rat.days));
    look().text(part.out, say('take'));
    look().cls(part.bar, 'ex-bar' + tone);
    look().bar(part.bar, share);
  }

  // Under a day left shows red, as the rat is about to die.
  function daysTone(days) {
    return days < 1 ? ' ex-bad' : '';
  }

  // ===== The loose rats =====

  function renderLoose(target) {
    var data = state.data;
    var loose = data.loose || [];
    var isFilling = data.filling > 0;
    var canFill = !!target && !isFilling && loose.some(function (rat) { return rat.ok; });

    look().text(ui.looseHead, say('loose'));
    look().text(ui.looseCount, loose.length || '');
    look().text(ui.fill, say('fill'));
    look().off(ui.fill, !canFill);
    look().attr(ui.fill, 'data-args', target ? target.id : null);
    look().text(ui.goes, isFilling ? say('filling', data.filling) : target ? say('goesTo', target.name) : (data.cages || []).length ? say('allFull') : '');
    look().show(ui.noLoose, !loose.length);
    look().text(ui.noLoose, say('noLoose'));
    look().show(ui.loose, loose.length > 0);
    look().list(ui.loose, loose.slice(0, state.loose), idOf, makeLoose, function (row, rat) { drawLoose(row, rat, target); });

    if (state.loose < loose.length) ui.moreLoose.again();
  }

  function makeLoose() {
    var row = el('div', 'ex-row');
    var part = row.rhBits = { icon: el('img'), name: el('b'), left: el('small'), put: act(el('button', 'ex-btn'), 'put') };

    return add(row, part.icon, add(el('div', 'ex-two'), part.name, part.left), part.put);
  }

  function drawLoose(row, rat, target) {
    var part = row.rhBits;
    var left = say('daysIn', rat.days, rat.place);

    look().img(part.icon, rat.icon);
    look().text(part.name, rat.name);
    look().text(part.left, rat.ok ? left : say('cantCage', left));
    look().cls(part.left, daysTone(rat.days));
    look().show(part.put, rat.ok);
    look().text(part.put, say('put'));
    look().attr(part.put, 'data-act', rat.ok ? 'put' : null);
    look().off(part.put, !target || !rat.ok);
    look().attr(part.put, 'data-args', target && rat.ok ? rat.id + '|' + target.id : null);
  }

  function renderKeys() {
    look().text(ui.keys, state.key ? say('keyClose', state.key) : say('escClose'));
  }

  function open(data) {
    build();
    state.data = data || state.data;
    state.isOpen = true;
    state.cages = CAGE_STEP;
    state.loose = LOOSE_STEP;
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

    // The next save has cages of its own.
    if (!state.isLive) state.picked = 0;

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
