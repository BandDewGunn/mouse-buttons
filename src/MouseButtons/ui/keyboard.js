const rows = {
  fn: document.getElementById("fn-row"),
  num: document.getElementById("num-row"),
  tab: document.getElementById("tab-row"),
  home: document.getElementById("home-row"),
  shift: document.getElementById("shift-row"),
  mod: document.getElementById("mod-row"),
  sys: document.getElementById("sys-row"),
  ins: document.getElementById("ins-row"),
  del: document.getElementById("del-row"),
  up: document.getElementById("up-row"),
  arrow: document.getElementById("arrow-row"),
  numpad: document.getElementById("numpad-keys"),
};

const fnKeys = [
  { label: "Esc", scan: 0x01 },
  { label: "F1", scan: 0x3B },
  { label: "F2", scan: 0x3C },
  { label: "F3", scan: 0x3D },
  { label: "F4", scan: 0x3E },
  { label: "F5", scan: 0x3F },
  { label: "F6", scan: 0x40 },
  { label: "F7", scan: 0x41 },
  { label: "F8", scan: 0x42 },
  { label: "F9", scan: 0x43 },
  { label: "F10", scan: 0x44 },
  { label: "F11", scan: 0x57 },
  { label: "F12", scan: 0x58 },
];

const numKeys = [
  { label: "`", scan: 0x29 },
  { label: "1", scan: 0x02 },
  { label: "2", scan: 0x03 },
  { label: "3", scan: 0x04 },
  { label: "4", scan: 0x05 },
  { label: "5", scan: 0x06 },
  { label: "6", scan: 0x07 },
  { label: "7", scan: 0x08 },
  { label: "8", scan: 0x09 },
  { label: "9", scan: 0x0A },
  { label: "0", scan: 0x0B },
  { label: "-", scan: 0x0C },
  { label: "=", scan: 0x0D },
  { label: "Backspace", scan: 0x0E, size: "backspace" },
];

const tabKeys = [
  { label: "Tab", scan: 0x0F, size: "tab" },
  { label: "Q", scan: 0x10 },
  { label: "W", scan: 0x11 },
  { label: "E", scan: 0x12 },
  { label: "R", scan: 0x13 },
  { label: "T", scan: 0x14 },
  { label: "Y", scan: 0x15 },
  { label: "U", scan: 0x16 },
  { label: "I", scan: 0x17 },
  { label: "O", scan: 0x18 },
  { label: "P", scan: 0x19 },
  { label: "[", scan: 0x1A },
  { label: "]", scan: 0x1B },
  { label: "\\", scan: 0x2B, size: "backslash" },
];

const homeKeys = [
  { label: "Caps Lock", scan: 0x3A, size: "caps" },
  { label: "A", scan: 0x1E },
  { label: "S", scan: 0x1F },
  { label: "D", scan: 0x20 },
  { label: "F", scan: 0x21 },
  { label: "G", scan: 0x22 },
  { label: "H", scan: 0x23 },
  { label: "J", scan: 0x24 },
  { label: "K", scan: 0x25 },
  { label: "L", scan: 0x26 },
  { label: ";", scan: 0x27 },
  { label: "'", scan: 0x28 },
  { label: "Enter", scan: 0x1C, size: "enter" },
];

const shiftKeys = [
  { label: "Shift", scan: 0x2A, size: "lshift", chip: "Shift" },
  { label: "Z", scan: 0x2C },
  { label: "X", scan: 0x2D },
  { label: "C", scan: 0x2E },
  { label: "V", scan: 0x2F },
  { label: "B", scan: 0x30 },
  { label: "N", scan: 0x31 },
  { label: "M", scan: 0x32 },
  { label: ",", scan: 0x33 },
  { label: ".", scan: 0x34 },
  { label: "/", scan: 0x35 },
  { label: "Shift", scan: 0x36, size: "rshift", chip: "Right Shift" },
];

const modKeys = [
  { label: "Control", scan: 0x1D, size: "mod", chip: "Control" },
  { label: "Win", scan: 0x5B, size: "mod", extended: true, icon: "win.svg" },
  { label: "Alt", scan: 0x38, size: "mod", chip: "Alt" },
  { label: "Space", scan: 0x39, size: "space" },
  { label: "Alt", scan: 0x38, size: "mod", extended: true, chip: "Right Alt" },
  { label: "Fn", scan: 0x55, size: "mod" },
  { label: "Context menu", scan: 0x5D, size: "mod", extended: true, icon: "context-menu.svg" },
  { label: "Control", scan: 0x1D, size: "mod", extended: true, chip: "Right Control" },
];

const sysKeys = [
  { label: "Print", scan: 0x37, size: "nav", extended: true },
  { label: "Scroll", scan: 0x46, size: "nav" },
  { label: "Pause", scan: 0x45, size: "nav" },
];

const insKeys = [
  { label: "Insert", scan: 0x52, size: "nav", extended: true },
  { label: "Home", scan: 0x47, size: "nav", extended: true },
  { label: "Pg Up", scan: 0x49, size: "nav", extended: true },
];

const delKeys = [
  { label: "Delete", scan: 0x53, size: "nav", extended: true },
  { label: "End", scan: 0x4F, size: "nav", extended: true },
  { label: "Pg Dn", scan: 0x51, size: "nav", extended: true },
];

const upKeys = [
  { label: "↑", aria: "Up", scan: 0x48, size: "arrow", extended: true },
];

const arrowKeys = [
  { label: "←", aria: "Left", scan: 0x4B, size: "arrow", extended: true },
  { label: "↓", aria: "Down", scan: 0x50, size: "arrow", extended: true },
  { label: "→", aria: "Right", scan: 0x4D, size: "arrow", extended: true },
];

const numpadKeys = [
  { label: "Num Lock", scan: 0x45, size: "nav numlock", extended: true },
  { label: "/", aria: "Num /", scan: 0x35, extended: true },
  { label: "*", aria: "Num *", scan: 0x37 },
  { label: "-", aria: "Num -", scan: 0x4A },
  { label: "7", aria: "Num 7", scan: 0x47 },
  { label: "8", aria: "Num 8", scan: 0x48 },
  { label: "9", aria: "Num 9", scan: 0x49 },
  { label: "+", aria: "Num +", scan: 0x4E, size: "plus" },
  { label: "4", aria: "Num 4", scan: 0x4B },
  { label: "5", aria: "Num 5", scan: 0x4C },
  { label: "6", aria: "Num 6", scan: 0x4D },
  { label: "1", aria: "Num 1", scan: 0x4F },
  { label: "2", aria: "Num 2", scan: 0x50 },
  { label: "3", aria: "Num 3", scan: 0x51 },
  { label: "Enter", aria: "Num Enter", scan: 0x1C, size: "numenter nav", extended: true },
  { label: "0", aria: "Num 0", scan: 0x52, size: "numzero" },
  { label: ".", aria: "Num .", scan: 0x53 },
];

const maxComboKeys = 32;
const comboCheck = document.getElementById("combo-check");
const comboPreview = document.getElementById("combo-preview");
const applyButton = document.getElementById("apply");
const selectedKeys = [];
let comboMode = false;

function chipLabel(spec) {
  return spec.chip || spec.aria || spec.label;
}

function bindKey(element, spec) {
  element.dataset.scan = String(spec.scan);
  element.dataset.extended = spec.extended ? "1" : "0";
  element.dataset.chip = chipLabel(spec);
  element.addEventListener("click", () => onKeyPress(spec, element));
}

function addKeys(row, keys) {
  for (const spec of keys) {
    const key = document.createElement("button");
    key.type = "button";
    key.className = spec.size ? `key ${spec.size}` : "key";
    key.setAttribute("aria-label", spec.aria || spec.label);
    if (spec.icon) {
      key.classList.add("icon");
      const img = document.createElement("img");
      img.src = spec.icon;
      img.alt = "";
      img.draggable = false;
      key.append(img);
    } else if (!spec.aria && keyLegends[spec.label]) {
      addLegend(key, spec.label, keyLegends[spec.label]);
    } else {
      key.textContent = spec.label;
    }
    bindKey(key, spec);
    row.append(key);
  }
}

function addLegend(key, base, legend) {
  key.classList.add("legend");
  if (!legend.shift)
    key.classList.add("letter");
  else if (!legend.alt)
    key.classList.add("pair");

  if (legend.shift) {
    const shift = document.createElement("span");
    shift.className = "legend-shift";
    shift.textContent = legend.shift;
    key.append(shift);
  }

  const main = document.createElement("span");
  main.className = "legend-base";
  main.textContent = base;
  key.append(main);

  if (legend.alt) {
    const alt = document.createElement("span");
    alt.className = "legend-alt";
    alt.textContent = legend.alt;
    key.append(alt);
  }
}

function addSpacer(row) {
  const spacer = document.createElement("span");
  spacer.className = "key-spacer";
  spacer.setAttribute("aria-hidden", "true");
  row.append(spacer);
}

addKeys(rows.fn, fnKeys);
addKeys(rows.num, numKeys);
addKeys(rows.tab, tabKeys);
addKeys(rows.home, homeKeys);
addKeys(rows.shift, shiftKeys);
addKeys(rows.mod, modKeys);
addKeys(rows.sys, sysKeys);
addKeys(rows.ins, insKeys);
addKeys(rows.del, delKeys);
addSpacer(rows.up);
addKeys(rows.up, upKeys);
addSpacer(rows.up);
addKeys(rows.arrow, arrowKeys);
addKeys(rows.numpad, numpadKeys);

const volumeUp = document.getElementById("volume-up");
const volumeDown = document.getElementById("volume-down");
bindKey(volumeUp, { label: "Volume Up", scan: 0x2E, extended: true });
bindKey(volumeDown, { label: "Volume Down", scan: 0x30, extended: true });

comboCheck.addEventListener("change", () => {
  comboMode = comboCheck.checked;
  if (!comboMode)
    clearSelection();
  send({ type: "comboMode", enabled: comboMode });
  renderCombo();
});

applyButton.addEventListener("click", () => {
  if (!comboMode || selectedKeys.length < 2)
    return;
  send({
    type: "combo",
    keys: selectedKeys.map((key) => ({
      scanCode: key.scan,
      extended: key.extended,
    })),
  });
});

if (window.chrome && window.chrome.webview) {
  window.chrome.webview.addEventListener("message", (event) => {
    const data = event.data || {};
    if (data.type === "reset") {
      resetPicker();
      return;
    }
    if (data.type === "physicalKey")
      addPhysicalKey(data);
  });
}

function onKeyPress(spec, element) {
  if (!comboMode) {
    send({
      type: "key",
      scanCode: spec.scan,
      extended: !!spec.extended,
    });
    return;
  }

  toggleKey({
    scan: spec.scan,
    extended: !!spec.extended,
    chip: chipLabel(spec),
    element,
  });
}

function addPhysicalKey(data) {
  if (!comboMode)
    return;

  const scan = Number(data.scanCode);
  const extended = !!data.extended;
  const element = findKeyElement(scan, extended);
  const existing = selectedKeys.find((key) => key.scan === scan && key.extended === extended);
  if (existing)
    return;

  toggleKey({
    scan,
    extended,
    chip: element ? element.dataset.chip : (data.name || `Scan ${scan}`),
    element,
  });
}

function toggleKey(entry) {
  const index = selectedKeys.findIndex((key) => key.scan === entry.scan && key.extended === entry.extended);
  if (index >= 0) {
    selectedKeys.splice(index, 1);
    if (entry.element)
      entry.element.classList.remove("selected");
    renderCombo();
    return;
  }

  if (selectedKeys.length >= maxComboKeys)
    return;

  selectedKeys.push(entry);
  if (entry.element)
    entry.element.classList.add("selected");
  renderCombo();
}

function findKeyElement(scan, extended) {
  return document.querySelector(`[data-scan="${scan}"][data-extended="${extended ? 1 : 0}"]`);
}

function clearSelection() {
  for (const key of selectedKeys) {
    if (key.element)
      key.element.classList.remove("selected");
  }
  selectedKeys.length = 0;
}

function renderCombo() {
  comboPreview.replaceChildren();
  if (!comboMode || selectedKeys.length === 0) {
    comboPreview.hidden = true;
  } else {
    comboPreview.hidden = false;
    selectedKeys.forEach((key, index) => {
      if (index > 0) {
        const plus = document.createElement("span");
        plus.className = "combo-plus";
        plus.textContent = "+";
        comboPreview.append(plus);
      }
      const chip = document.createElement("span");
      chip.className = "combo-chip";
      chip.textContent = key.chip;
      comboPreview.append(chip);
    });
  }

  applyButton.hidden = !(comboMode && selectedKeys.length >= 2);
  reportSize();
}

function reportSize() {
  requestAnimationFrame(() => {
    send({
      type: "size",
      width: Math.ceil(document.body.scrollWidth),
      height: Math.ceil(document.body.scrollHeight),
    });
  });
}

function resetPicker() {
  comboMode = false;
  comboCheck.checked = false;
  clearSelection();
  renderCombo();
}

function send(payload) {
  if (!window.chrome || !window.chrome.webview)
    return;
  window.chrome.webview.postMessage(payload);
}

renderCombo();
if (document.fonts && document.fonts.ready)
  document.fonts.ready.then(() => reportSize());
window.addEventListener("load", () => reportSize());
