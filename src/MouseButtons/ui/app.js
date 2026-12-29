const reset = document.getElementById("reset");
const swap = document.getElementById("swap");
const swapToggle = document.getElementById("swap-toggle");
const checkUpdate = document.getElementById("check-update");
const updatePanel = document.getElementById("update-panel");
const updateTitle = document.getElementById("update-title");
const updateStatus = document.getElementById("update-status");
const updateProgress = document.getElementById("update-progress");
const updateProgressBar = document.getElementById("update-progress-bar");
const updatePrimary = document.getElementById("update-primary");
const updateSecondary = document.getElementById("update-secondary");
const mouse = document.getElementById("mouse");
const frontKey = document.getElementById("front-key");
const rearKey = document.getElementById("rear-key");
const frontLeader = document.getElementById("front-leader");
const rearLeader = document.getElementById("rear-leader");

const keyIcons = {
  "Left Win": "win.svg",
  "Right Win": "win.svg",
  "Menu": "context-menu.svg",
  "Volume Up": "volume-up.svg",
  "Volume Down": "volume-down.svg",
};

const keyArrows = {
  Up: "↑",
  Left: "←",
  Down: "↓",
  Right: "→",
};

let mouseFront = null;
let mouseRear = null;
let lastState = {};
let frontPressed = false;
let rearPressed = false;

function markSide(pad, capturing) {
  if (!pad)
    return;
  pad.classList.toggle("capturing", capturing);
}

function markPressed(pad, pressed) {
  if (!pad)
    return;
  pad.classList.toggle("pressed", pressed);
}

function renderButtonTest(front, rear) {
  frontPressed = !!front;
  rearPressed = !!rear;
  markPressed(mouseFront, frontPressed);
  markPressed(mouseRear, rearPressed);
}

function placeKey(label, name) {
  if (!label)
    return;
  if (!name) {
    label.hidden = true;
    label.replaceChildren();
    label.classList.remove("stacked");
    label.classList.remove("combo");
    label.style.fontSize = "";
    return;
  }

  label.hidden = false;
  label.replaceChildren();
  label.classList.remove("stacked");
  label.classList.remove("combo");
  if (name.includes(" + ")) {
    label.classList.add("combo");
    label.textContent = name;
    label.style.fontSize = "";
    return;
  }
  const icon = keyIcons[name];
  if (icon) {
    const image = document.createElement("img");
    image.src = icon;
    image.alt = "";
    image.draggable = false;
    image.addEventListener("load", () => drawLeaders());
    label.append(image);
    return;
  }

  const rows = captionRows(name);
  if (rows) {
    label.classList.add("stacked");
    label.style.fontSize = "";
    let sawPlain = false;
    let splitAdded = false;
    for (const row of rows) {
      if (row.shift && sawPlain && !splitAdded) {
        const split = document.createElement("div");
        split.className = "variant-split";
        label.append(split);
        splitAdded = true;
      }
      if (!row.shift)
        sawPlain = true;
      label.append(variantRow(row));
    }
    return;
  }

  const arrow = keyArrows[name];
  label.textContent = arrow || name;
  label.style.fontSize = "22px";
}

function variantRow(row) {
  const line = document.createElement("div");
  line.className = "variant";

  if (row.shift || row.langs.length) {
    const caption = document.createElement("span");
    caption.className = "variant-label";
    if (row.shift) {
      const icon = document.createElement("img");
      icon.className = "shift-icon";
      icon.src = "shift.svg";
      icon.alt = "";
      icon.draggable = false;
      icon.addEventListener("load", () => drawLeaders());
      caption.append(icon);
    }
    if (row.langs.length)
      caption.append(document.createTextNode(row.langs.join(" ")));
    line.append(caption);
  }

  const value = document.createElement("span");
  value.className = "variant-value";
  value.textContent = row.value;
  line.append(value);
  return line;
}

function buttonCenter(pad) {
  const box = pad.getBoundingClientRect();
  return {
    x: box.left + box.width / 2,
    y: box.top + box.height / 2,
  };
}

function labelAnchor(label, side) {
  const box = label.getBoundingClientRect();
  return {
    x: side === "front" ? box.right : box.left,
    y: box.top + box.height / 2,
  };
}

function setLeader(line, from, to) {
  if (!line || !from || !to) {
    if (line)
      line.setAttribute("hidden", "");
    return;
  }

  const origin = mouse.getBoundingClientRect();
  line.removeAttribute("hidden");
  line.setAttribute("x1", String(from.x - origin.left));
  line.setAttribute("y1", String(from.y - origin.top));
  line.setAttribute("x2", String(to.x - origin.left));
  line.setAttribute("y2", String(to.y - origin.top));
}

function drawLeaders() {
  const frontName = lastState.front && lastState.front.name;
  const rearName = lastState.rear && lastState.rear.name;
  if (frontName && mouseFront && !frontKey.hidden)
    setLeader(frontLeader, buttonCenter(mouseFront), labelAnchor(frontKey, "front"));
  else
    setLeader(frontLeader, null, null);

  if (rearName && mouseRear && !rearKey.hidden)
    setLeader(rearLeader, buttonCenter(mouseRear), labelAnchor(rearKey, "rear"));
  else
    setLeader(rearLeader, null, null);
}

function setSwap(enabled) {
  swapToggle.setAttribute("aria-checked", enabled ? "true" : "false");
}

function render(state) {
  lastState = state || {};
  const capture = lastState.capture || null;
  const frontName = lastState.front && lastState.front.name;
  const rearName = lastState.rear && lastState.rear.name;
  markSide(mouseFront, capture === "front");
  markSide(mouseRear, capture === "rear");
  placeKey(frontKey, frontName);
  placeKey(rearKey, rearName);
  setSwap(!!lastState.swap);
  drawLeaders();
  requestAnimationFrame(drawLeaders);
}

function send(target) {
  if (!window.chrome || !window.chrome.webview)
    return;
  window.chrome.webview.postMessage({ type: "capture", target });
}

function sidePath(svg, label, fallbackId) {
  return svg.querySelector(`[inkscape\\:label="${label}"]`)
    || svg.getElementById(fallbackId);
}

function bindSide(pad, target, title) {
  if (!pad)
    return;
  pad.classList.add("mouse-side");
  pad.setAttribute("role", "button");
  pad.setAttribute("aria-label", title);
  pad.addEventListener("mousedown", (event) => event.preventDefault());
  pad.addEventListener("click", () => send(target));
}

async function loadMouse() {
  const response = await fetch("mouse.svg");
  const svgText = await response.text();
  mouse.querySelector("svg:not(#leaders)")?.remove();
  mouse.insertAdjacentHTML("beforeend", svgText);
  const svg = mouse.querySelector("svg:not(#leaders)");
  if (!svg)
    return;

  svg.removeAttribute("width");
  svg.removeAttribute("height");
  svg.setAttribute("preserveAspectRatio", "xMidYMid meet");
  mouseFront = sidePath(svg, "forward-button", "path21");
  mouseRear = sidePath(svg, "back-button", "path22");
  bindSide(mouseFront, "front", "Передняя кнопка");
  bindSide(mouseRear, "rear", "Задняя кнопка");
  render(lastState);
  renderButtonTest(frontPressed, rearPressed);
}

window.addEventListener("resize", () => render(lastState));
if (document.fonts && document.fonts.ready)
  document.fonts.ready.then(() => render(lastState));

reset.addEventListener("click", () => {
  if (!window.chrome || !window.chrome.webview)
    return;
  window.chrome.webview.postMessage({ type: "reset" });
});

function toggleSwap() {
  const enabled = swapToggle.getAttribute("aria-checked") !== "true";
  setSwap(enabled);
  if (!window.chrome || !window.chrome.webview)
    return;
  window.chrome.webview.postMessage({ type: "swap", value: enabled });
}

swap.addEventListener("click", () => toggleSwap());

function setUpdateButtonsBusy(busy) {
  checkUpdate.disabled = busy;
  checkUpdate.textContent = busy ? "Проверка…" : "Проверить обновления";
}

function showUpdateUi(data) {
  updatePanel.hidden = !data.visible;
  if (!data.visible)
    return;

  updateTitle.textContent = data.title || "Обновление";
  updateStatus.textContent = data.status || "";
  const showProgress = !!data.showProgress;
  updateProgress.hidden = !showProgress;
  updateProgressBar.style.width = `${Math.max(0, Math.min(100, data.progress || 0))}%`;
  updatePrimary.hidden = !data.primary;
  updateSecondary.hidden = !data.secondary;
  updatePrimary.textContent = data.primary || "";
  updateSecondary.textContent = data.secondary || "";
}

function postUpdate(type) {
  if (!window.chrome || !window.chrome.webview)
    return;
  window.chrome.webview.postMessage({ type });
}

checkUpdate.addEventListener("click", () => {
  if (!window.chrome || !window.chrome.webview || checkUpdate.disabled)
    return;
  setUpdateButtonsBusy(true);
  postUpdate("checkUpdates");
});

updatePrimary.addEventListener("click", () => postUpdate("updatePrimary"));
updateSecondary.addEventListener("click", () => postUpdate("updateSecondary"));

if (window.chrome && window.chrome.webview)
  window.chrome.webview.addEventListener("message", (event) => {
    const data = event.data || {};
    if (data.type === "updateUi") {
      showUpdateUi(data);
      return;
    }
    if (data.type === "updatesChecked") {
      setUpdateButtonsBusy(false);
      return;
    }
    if (data.type === "buttonTest") {
      renderButtonTest(data.front, data.rear);
      return;
    }
    render(data);
  });

loadMouse();
