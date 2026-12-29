const root = document.documentElement;
const language = document.querySelector(".locale select");
const viewer = document.querySelector("dialog");
const screenBox = viewer.querySelector(".screen");
const video = viewer.querySelector("video");
const resume = viewer.querySelector(".resume");
const sound = viewer.querySelector(".sound");
const error = viewer.querySelector(".error");
const key = document.querySelector(".key");
const reduced = matchMedia("(prefers-reduced-motion: reduce)");
const filmLinks = document.querySelectorAll("[data-play]");
const filmHash = () => ["#film", "#filme", "#cinema"].includes(location.hash);
let generation = 0;
let sourceLink;

function chooseLanguage(lang) {
  const pt = lang === "pt-BR";
  root.lang = language.value = lang;
  document.title = pt ? "Traduz — Traduza sem trocar de janela" : "Traduz — Translate selected text on Windows";
  const path = pt ? "media/film-pt.mp4" : "media/film-en.mp4";
  for (const link of filmLinks) link.href = path;
  viewer.querySelector(".file").href = path;
  video.lang = lang;
  for (const link of document.querySelectorAll("[data-guide]")) {
    link.hash = pt ? "português" : "";
  }
}

function pageLanguage() {
  if (location.hash === "#pt") return "pt-BR";
  if (location.hash === "#en") return "en";
  // Use the primary locale exposed by the browser. A secondary language
  // in the list must not change which film plays.
  return /^pt(?:-|$)/i.test(navigator.language) ? "pt-BR" : "en";
}

chooseLanguage(pageLanguage());
language.closest("label").hidden = false;
language.addEventListener("change", () => {
  chooseLanguage(language.value);
  history.replaceState(null, "", root.lang === "pt-BR" ? "#pt" : "#en");
});

function resetTilt() {
  key.style.removeProperty("--yaw");
  key.style.removeProperty("--pitch");
}

key.addEventListener("pointermove", event => {
  if (event.pointerType !== "mouse" || reduced.matches || viewer.open) return;
  const rect = key.getBoundingClientRect();
  const x = (event.clientX - rect.left) / rect.width - .5;
  const y = (event.clientY - rect.top) / rect.height - .5;
  key.style.setProperty("--yaw", x * 13 + "deg");
  key.style.setProperty("--pitch", -y * 14 + "deg");
});
key.addEventListener("pointerleave", resetTilt);
key.addEventListener("pointercancel", resetTilt);

// Both cuts start with the same 1920 × 1080 drawing as the transparent key.
// Match its live projection before moving the film to the centre of the viewport.
function moveToScreen(from, tilt) {
  if (!from || !from.width || reduced.matches || !screenBox.animate) return;
  const to = screenBox.getBoundingClientRect();
  const dx = from.left + from.width / 2 - to.left - to.width / 2;
  const dy = from.top + from.height / 2 - to.top - to.height / 2;
  const first = new DOMMatrix().translate(dx, dy).multiply(new DOMMatrix(tilt)).scale(from.width / to.width);
  screenBox.animate([{ transform: first.toString() }, { transform: "none" }],
    { duration: 475, easing: "cubic-bezier(.2,.78,.2,1)" });
}

async function play(id) {
  resume.hidden = true;
  try {
    // Run synchronously in the click handler, even when the network is slow.
    await video.play();
  } catch (reason) {
    if (id !== generation || !viewer.open || video.error) return;
    if (reason.name === "NotAllowedError" && !video.muted) {
      // A link from another tab may have no transferable sound permission.
      video.muted = true;
      return play(id);
    }
    resume.hidden = false;
    resume.focus();
  }
}

// A hover or keyboard focus is enough to fetch the header, without loading
// both films on every page view. Playback still begins in the click handler.
function prepareFilm() {
  if (viewer.open || video.src === key.href || navigator.connection?.saveData) return;
  video.preload = "metadata";
  video.src = key.href;
}

function showFilm(link) {
  if (viewer.open) return;
  const id = ++generation;
  sourceLink = link;
  const onScreen = key.getBoundingClientRect();
  const match = link && onScreen.bottom > 0 && onScreen.top < innerHeight && window.DOMMatrix;
  const from = match && key.querySelector(".well").getBoundingClientRect();
  const tilt = match && getComputedStyle(key.querySelector(".travel")).transform;
  viewer.showModal();
  resetTilt();
  resume.hidden = sound.hidden = error.hidden = true;
  video.muted = video.controls = false;
  if (video.src !== key.href || video.error) video.src = key.href;
  const reveal = () => {
    if (generation === id && viewer.open) screenBox.classList.add("ready");
  };
  if (video.requestVideoFrameCallback) video.requestVideoFrameCallback(reveal);
  video.onplaying = () => requestAnimationFrame(() => requestAnimationFrame(reveal));
  play(id);
  moveToScreen(from, tilt === "none" ? undefined : tilt);
  setTimeout(() => {
    if (generation === id && viewer.open) video.controls = true;
  }, reduced.matches ? 0 : 590);
}

function closeFilm() {
  if (!viewer.open) return;
  ++generation;
  viewer.close();
  video.onplaying = null;
  video.pause();
  video.removeAttribute("src");
  video.load();
  screenBox.classList.remove("ready");
  for (const motion of screenBox.getAnimations()) motion.cancel();
  if (filmHash()) history.replaceState(null, "", location.pathname + location.search);
  (sourceLink || key).focus({ preventScroll: true });
}

if (typeof viewer.showModal === "function") {
  for (const link of filmLinks) {
    link.addEventListener("pointerenter", prepareFilm);
    link.addEventListener("focus", prepareFilm);
    link.addEventListener("click", event => {
      if (event.ctrlKey || event.metaKey || event.altKey || event.shiftKey) return;
      event.preventDefault();
      showFilm(link);
    });
  }
  function followLink() {
    if (filmHash()) showFilm(null);
    else {
      closeFilm();
      if (["#pt", "#en"].includes(location.hash)) chooseLanguage(pageLanguage());
    }
  }
  key.addEventListener("keydown", event => {
    if (event.key !== " " || event.repeat) return;
    event.preventDefault();
    showFilm(key);
  });
  resume.addEventListener("click", () => play(generation));
  sound.addEventListener("click", () => { video.muted = false; });
  video.addEventListener("volumechange", () => { sound.hidden = !video.muted; });
  video.addEventListener("playing", () => { sound.hidden = !video.muted; });
  video.addEventListener("error", () => {
    if (viewer.open && video.error) error.hidden = false;
  });
  viewer.querySelector(".close").addEventListener("click", closeFilm);
  viewer.addEventListener("click", event => { if (event.target === viewer) closeFilm(); });
  viewer.addEventListener("cancel", event => { event.preventDefault(); closeFilm(); });
  window.addEventListener("hashchange", followLink);
  window.addEventListener("pagehide", closeFilm);
  if (filmHash()) followLink();
}
