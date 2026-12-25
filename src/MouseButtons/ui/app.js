const reset = document.getElementById("reset");
const mouse = document.getElementById("mouse");
const frontKey = document.getElementById("front-key");
const rearKey = document.getElementById("rear-key");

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

function markSide(pad, capturing) {
  if (!pad)
    return;
  pad.classList.toggle("capturing", capturing);
}

function placeKey(label, pad, name) {
  if (!label)
    return;
  if (!pad || !name) {
    label.hidden = true;
    label.textContent = "";
    return;
  }

  const mouseBox = mouse.getBoundingClientRect();
  const padBox = pad.getBoundingClientRect();
  const insetX = padBox.width * 0.16;
  const insetY = padBox.height * 0.18;
  const width = Math.max(0, padBox.width - insetX * 2);
  const height = Math.max(0, padBox.height - insetY * 2);
  label.hidden = false;
  label.replaceChildren();
  label.style.left = `${padBox.left - mouseBox.left + insetX}px`;
  label.style.top = `${padBox.top - mouseBox.top + insetY}px`;
  label.style.width = `${width}px`;
  label.style.height = `${height}px`;
  const icon = keyIcons[name];
  if (icon) {
    const image = document.createElement("img");
    image.src = icon;
    image.alt = "";
    image.draggable = false;
    const size = Math.max(14, Math.min(width, height) * 0.78);
    image.style.width = `${size}px`;
    image.style.height = `${size}px`;
    label.append(image);
    return;
  }

  const arrow = keyArrows[name];
  if (arrow) {
    label.textContent = arrow;
    label.style.fontSize = `${Math.max(14, Math.min(width, height) * 0.78)}px`;
    return;
  }

  label.textContent = legendText(name);
  fitKey(label, width, height);
}

function fitKey(label, width, height) {
  const maxSize = Math.max(11, Math.min(height * 0.72, 26));
  const minSize = 8;
  let low = minSize;
  let high = maxSize;
  let best = minSize;
  label.style.fontSize = `${maxSize}px`;
  if (label.scrollWidth <= width && label.scrollHeight <= height) {
    label.style.fontSize = `${maxSize}px`;
    return;
  }

  for (let step = 0; step < 12; step += 1) {
    const mid = (low + high) / 2;
    label.style.fontSize = `${mid}px`;
    if (label.scrollWidth <= width + 0.5 && label.scrollHeight <= height + 0.5) {
      best = mid;
      low = mid;
    } else {
      high = mid;
    }
  }

  label.style.fontSize = `${best}px`;
}

function render(state) {
  lastState = state || {};
  const capture = lastState.capture || null;
  const frontName = lastState.front && lastState.front.name;
  const rearName = lastState.rear && lastState.rear.name;
  markSide(mouseFront, capture === "front");
  markSide(mouseRear, capture === "rear");
  placeKey(frontKey, mouseFront, frontName);
  placeKey(rearKey, mouseRear, rearName);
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
  mouse.querySelector("svg")?.remove();
  mouse.insertAdjacentHTML("afterbegin", svgText);
  const svg = mouse.querySelector("svg");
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
}

window.addEventListener("resize", () => render(lastState));
if (document.fonts && document.fonts.ready)
  document.fonts.ready.then(() => render(lastState));

reset.addEventListener("click", () => {
  if (!window.chrome || !window.chrome.webview)
    return;
  window.chrome.webview.postMessage({ type: "reset" });
});

if (window.chrome && window.chrome.webview)
  window.chrome.webview.addEventListener("message", (event) => render(event.data));

loadMouse();
