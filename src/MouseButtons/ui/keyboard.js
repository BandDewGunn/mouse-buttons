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
  { label: "Shift", scan: 0x2A, size: "lshift" },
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
  { label: "Shift", scan: 0x36, size: "rshift" },
];

const modKeys = [
  { label: "Control", scan: 0x1D, size: "mod" },
  { label: "Win", scan: 0x5B, size: "mod", extended: true, icon: "win.svg" },
  { label: "Alt", scan: 0x38, size: "mod" },
  { label: "Space", scan: 0x39, size: "space" },
  { label: "Alt", scan: 0x38, size: "mod", extended: true },
  { label: "Fn", scan: 0x55, size: "mod" },
  { label: "Context menu", scan: 0x5D, size: "mod", extended: true, icon: "context-menu.svg" },
  { label: "Control", scan: 0x1D, size: "mod", extended: true },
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
    key.addEventListener("click", () => send({
      type: "key",
      scanCode: spec.scan,
      extended: !!spec.extended,
    }));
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

document.getElementById("volume-up").addEventListener("click", () => send({
  type: "key",
  scanCode: 0x2E,
  extended: true,
}));
document.getElementById("volume-down").addEventListener("click", () => send({
  type: "key",
  scanCode: 0x30,
  extended: true,
}));

function send(payload) {
  if (!window.chrome || !window.chrome.webview)
    return;
  window.chrome.webview.postMessage(payload);
}
