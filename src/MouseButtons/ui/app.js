const front = document.getElementById("front");
const rear = document.getElementById("rear");
const reset = document.getElementById("reset");

function fill(button, primary, hint, capturing, assigned) {
  button.classList.toggle("capturing", capturing);
  button.classList.toggle("assigned", assigned);
  button.replaceChildren(document.createTextNode(primary));
  if (!hint)
    return;

  const note = document.createElement("span");
  note.className = "hint";
  note.textContent = hint;
  button.append(note);
}

function render(state) {
  const capture = state.capture || null;
  const frontName = state.front && state.front.name;
  const rearName = state.rear && state.rear.name;
  fill(front, capture === "front" ? "Нажмите клавишу" : (frontName || "Вперёд"), capture === "front" ? "Esc — отмена" : "", capture === "front", !!frontName);
  fill(rear, capture === "rear" ? "Нажмите клавишу" : (rearName || "Назад"), capture === "rear" ? "Esc — отмена" : "", capture === "rear", !!rearName);
}

function send(target) {
  if (!window.chrome || !window.chrome.webview)
    return;
  window.chrome.webview.postMessage({ type: "capture", target });
}

front.addEventListener("click", () => send("front"));
rear.addEventListener("click", () => send("rear"));
reset.addEventListener("click", () => {
  if (!window.chrome || !window.chrome.webview)
    return;
  window.chrome.webview.postMessage({ type: "reset" });
});

if (window.chrome && window.chrome.webview)
  window.chrome.webview.addEventListener("message", (event) => render(event.data));
