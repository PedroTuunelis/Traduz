const root = document.documentElement;
const language = document.querySelector("select");
const viewer = document.querySelector("dialog");
const video = viewer.querySelector("video");
const filmLinks = document.querySelectorAll("[data-play]");
const start = viewer.querySelector(".start-film");
const tracks = [...video.querySelectorAll("track")];
const deepLink = () => ["#film", "#filme"].includes(location.hash);

function setLanguage(lang) {
  root.lang = language.value = lang;
  document.title = lang === "pt-BR" ? "Traduz — Traduza com uma só tecla" : "Traduz — Translate with one key";
}

function initialLanguage() {
  if (["#pt", "#filme"].includes(location.hash)) return "pt-BR";
  if (["#en", "#film"].includes(location.hash)) return "en";
  try {
    const choice = localStorage.getItem("traduz-language");
    if (["en", "pt-BR"].includes(choice)) return choice;
  } catch { /* Storage is optional. */ }
  return navigator.language.toLowerCase().startsWith("pt") ? "pt-BR" : "en";
}

setLanguage(initialLanguage());
language.closest("label").hidden = false;
language.addEventListener("change", () => {
  setLanguage(language.value);
  try { localStorage.setItem("traduz-language", root.lang); } catch { /* Private browsing */ }
  if (["#pt", "#en"].includes(location.hash)) history.replaceState(null, "", root.lang === "en" ? "#en" : "#pt");
});

function playFilm() {
  start.hidden = true;
  video.hidden = false;
  if (!video.hasAttribute("src")) {
    video.poster = "film.jpg";
    video.src = filmLinks[0].href;
    for (const track of tracks) track.src = track.dataset.src;
  }
  for (const track of tracks) track.track.mode = track.srclang === root.lang ? "showing" : "disabled";
  video.play().catch(() => { /* Native controls remain available. */ });
}

function showFilm(play) {
  start.hidden = play;
  video.hidden = !play;
  viewer.showModal();
  if (play) playFilm();
  else start.focus();
}

start.addEventListener("click", () => {
  playFilm();
  video.focus();
});

function followLink() {
  if (deepLink() || ["#pt", "#en"].includes(location.hash)) setLanguage(initialLanguage());
  if (deepLink()) showFilm(false);
  else if (viewer.open) viewer.close();
}

if (typeof viewer.showModal === "function") {
  for (const link of filmLinks) {
    link.addEventListener("click", event => {
      if (event.ctrlKey || event.metaKey || event.altKey || event.shiftKey) return;
      event.preventDefault();
      showFilm(true);
    });
  }
  viewer.addEventListener("click", event => {
    if (event.target === viewer) viewer.close();
  });
  viewer.addEventListener("close", () => {
    video.pause();
    if (video.readyState) video.currentTime = 0;
    if (deepLink()) {
      history.replaceState(null, "", root.lang === "en" ? "#en" : "#pt");
      filmLinks[0].focus({ preventScroll: true });
    }
  });
  window.addEventListener("hashchange", followLink);
  if (deepLink()) followLink();
}

// One still drawing per size, in the same coordinates as the floating key.
const canvas = document.querySelector(".art canvas");
const ctx = canvas.getContext("2d");
function drawLight() {
  const scale = Math.min(2, window.devicePixelRatio);
  canvas.width = Math.round(canvas.clientWidth * scale);
  canvas.height = Math.round(canvas.clientHeight * scale);
  ctx.scale(canvas.width / 1200, canvas.height / 800);
  const glow = ctx.createLinearGradient(0, 0, 1200, 0);
  for (const [offset, color] of [
    [0.06, "#ff523000"], [0.27, "#ff795a55"], [0.44, "#ff603dce"],
    [0.61, "#ff925eff"], [0.77, "#ff6140d9"], [0.95, "#ec55310d"]
  ]) glow.addColorStop(offset, color);

  function silk(t, width, opacity) {
    ctx.beginPath();
    ctx.moveTo(0, 390 + 320*t);
    ctx.bezierCurveTo(281, 224 + 220*t, 294, 703 - 75*t, 589, 601 - 70*t);
    ctx.bezierCurveTo(858, 516 - 40*t, 915, 121 + 326*t, 1200, 229 + 95*t);
    ctx.strokeStyle = glow;
    ctx.globalAlpha = opacity;
    ctx.lineWidth = width;
    ctx.stroke();
  }
  ctx.globalCompositeOperation = "lighter";
  for (let n = 0; n < 75; n++) {
    const t = n/74;
    silk(t, .7 + .25*Math.cos(13*t), .16 + .41*Math.pow(t, 4));
  }
  for (const t of [.14, .78, .96]) {
    silk(t, 7, .04);
    silk(t, 2, .14);
    silk(t, 1, .68);
  }
  let seed = 73;
  function random() {
    seed = seed * 16807 % 2147483647;
    return seed / 2147483647;
  }
  for (let i = 0; i < 450; i++) {
    const x = 145 + random() * 1000;
    const y = 115 + random() * 570;
    const r = Math.pow(random(), 4) * 1.75 + .4;
    ctx.globalAlpha = (.1 + random() * .72) * Math.sin((x-145) * Math.PI / 1000);
    ctx.fillStyle = i%3 ? "#ff7340" : "#ffba8f";
    ctx.beginPath();
    ctx.arc(x, y, r, 0, Math.PI * 2);
    ctx.fill();
  }
}
if (ctx && window.ResizeObserver) new ResizeObserver(drawLight).observe(canvas);
