/* Onyx portfolio landing — interactions + tracking (no dependencies, ~8 KB minified)
 *
 * WhatsApp number and message are set ONCE in the page root (data-wa-number / data-wa-message),
 * which the Razor view fills from the two variables at its top. All WhatsApp buttons are rebuilt from them here.
 *
 * Tracking: every event is pushed to window.dataLayer (for GTM). Pixels already on the page
 * (gtag / fbq / ttq) are called directly only when no GTM container is present, and only with consent.
 * Nothing here loads a pixel or a tag by itself.
 */
(function () {
  "use strict";
  var root = document.getElementById("onx-pf");
  if (!root) return;
  root.classList.add("js");

  // ---------------- config (single source: root data attributes) ----------------
  var CFG = {
    waNumber: (root.getAttribute("data-wa-number") || "").replace(/\D/g, ""),
    waMessage: root.getAttribute("data-wa-message") || "",
    page: "onyx_portfolio",
    // consent: "granted" | "denied" | "unknown" — set by the server from the site's consent cookie
    analytics: root.getAttribute("data-consent-analytics") || "unknown",
    marketing: root.getAttribute("data-consent-marketing") || "unknown"
  };
  var waAvailable = CFG.waNumber.length >= 8;                                  // WhatsApp is a per-page opt-in (Portfolio:ShowWhatsApp)
  // Where the page has no number from the server, every [data-wa] keeps the server-provided CTA target instead.
  var waLink = waAvailable ? "https://wa.me/" + CFG.waNumber + "?text=" + encodeURIComponent(CFG.waMessage) : "";
  if (waLink) Array.prototype.forEach.call(document.querySelectorAll("[data-wa]"), function (a) { a.href = waLink; });

  // ---------------- UTM / click ids: kept for the whole visit ----------------
  var ATTR_KEYS = ["utm_source", "utm_medium", "utm_campaign", "utm_content", "utm_term", "utm_id", "fbclid", "ttclid", "gclid"];
  var attribution = {};
  try {
    var stored = JSON.parse(sessionStorage.getItem("onx_attr") || "{}");
    var qs = new URLSearchParams(location.search), fresh = {};
    ATTR_KEYS.forEach(function (k) { var v = qs.get(k); if (v) fresh[k] = v.slice(0, 150); });
    attribution = Object.keys(fresh).length ? fresh : stored;
    sessionStorage.setItem("onx_attr", JSON.stringify(attribution));
  } catch (e) {
    try { var q = new URLSearchParams(location.search); ATTR_KEYS.forEach(function (k) { if (q.get(k)) attribution[k] = q.get(k); }); } catch (e2) {}
  }
  // keep UTMs on links to the main site, so the visit stays attributed
  var siteHome = root.getAttribute("data-site-home") || "https://onyxvanguardsolutions.com/";
  if (Object.keys(attribution).length) {
    Array.prototype.forEach.call(document.querySelectorAll('a[href^="' + siteHome + '"]'), function (a) {
      try { var u = new URL(a.href); Object.keys(attribution).forEach(function (k) { if (/^utm_/.test(k)) u.searchParams.set(k, attribution[k]); }); a.href = u.toString(); } catch (e) {}
    });
  }

  // ---------------- tracking layer ----------------
  window.dataLayer = window.dataLayer || [];
  var hasGTM = function () {
    var g = window.google_tag_manager; if (!g) return false;
    for (var k in g) if (/^GTM-/.test(k)) return true; return false;
  };
  var currentSection = "cover";
  // event map: name -> [GA4 name, Meta standard/custom, TikTok]
  var MAP = {
    pf_page_view:      ["pf_page_view", ["trackCustom", "PortfolioView"], "ViewContent"],
    pf_whatsapp_click: ["whatsapp_click", ["track", "Contact"], "Contact"],
    pf_video_play:     ["video_play", ["trackCustom", "VideoPlay"], "ClickButton"],
    pf_work_view:      ["work_view", ["trackCustom", "WorkView"], null],
    pf_section_view:   ["section_view", null, null],
    pf_scroll_depth:   ["scroll_depth", null, null]
  };
  function track(name, params) {
    var p = {};
    Object.keys(params || {}).forEach(function (k) { p[k] = params[k]; });
    p.page_type = CFG.page;
    Object.keys(attribution).forEach(function (k) { p[k] = attribution[k]; });
    var dl = { event: name };
    Object.keys(p).forEach(function (k) { dl[k] = p[k]; });
    window.dataLayer.push(dl);                       // GTM handles tags + consent mode
    if (hasGTM()) return;                            // avoid double counting
    var m = MAP[name] || [name, null, null];
    try { if (CFG.analytics === "granted" && typeof window.gtag === "function") window.gtag("event", m[0], p); } catch (e) {}
    if (CFG.marketing !== "granted") return;
    try { if (m[1] && typeof window.fbq === "function") window.fbq(m[1][0], m[1][1], { content_name: p.section || p.work || p.video_id || CFG.page, content_category: p.section || "" }); } catch (e) {}
    try { if (m[2] && window.ttq && typeof window.ttq.track === "function") window.ttq.track(m[2], { content_id: p.video_id || p.work || p.section || CFG.page, content_type: "product", content_name: p.section || "" }); } catch (e) {}
  }
  window.OnyxPortfolio = { track: track, attribution: attribution, config: CFG };
  // consent can be updated later by the site's banner: OnyxPortfolio.setConsent({analytics:'granted', marketing:'denied'})
  window.OnyxPortfolio.setConsent = function (c) { if (c.analytics) CFG.analytics = c.analytics; if (c.marketing) CFG.marketing = c.marketing; };

  track("pf_page_view", { section: "cover" });

  // ---------------- WhatsApp clicks (section that drove the click) ----------------
  document.addEventListener("click", function (e) {
    var a = e.target.closest && e.target.closest("[data-wa]");
    if (!a) return;
    var section = a.getAttribute("data-section") || currentSection;
    if (section === "float") section = "float:" + currentSection;
    // a click is an intent to contact, not a confirmed conversation or lead
    track("pf_whatsapp_click", { section: section, cta: a.getAttribute("data-cta") || "", last_section_viewed: currentSection, whatsapp: waAvailable ? 1 : 0 });
  }, true);

  // ---------------- reveal + section view + current section ----------------
  var reveals = document.querySelectorAll(".onx-pf .reveal");
  if ("IntersectionObserver" in window) {
    var ro = new IntersectionObserver(function (es) {
      es.forEach(function (en) { if (en.isIntersecting) { en.target.classList.add("in"); ro.unobserve(en.target); } });
    }, { rootMargin: "0px 0px -8% 0px", threshold: 0.08 });
    Array.prototype.forEach.call(reveals, function (el) { ro.observe(el); });

    var seen = {};
    var so = new IntersectionObserver(function (es) {
      es.forEach(function (en) {
        var s = en.target.getAttribute("data-section");
        if (en.isIntersecting) {
          currentSection = s.replace(/-\d+$/, "");
          if (!seen[s]) { seen[s] = 1; track("pf_section_view", { section: s }); }
        }
      });
    }, { rootMargin: "-45% 0px -45% 0px" });
    Array.prototype.forEach.call(document.querySelectorAll(".onx-pf [data-section]:not(a)"), function (el) { so.observe(el); });
  } else {
    Array.prototype.forEach.call(reveals, function (el) { el.classList.add("in"); });
  }

  // ---------------- scroll depth + floating button ----------------
  var marks = [25, 50, 75, 90], hit = {}, fl = document.querySelector(".onx-pf .wa-float"), contact = document.getElementById("contact"), ticking = false;
  function onScroll() {
    ticking = false;
    var h = document.documentElement, max = h.scrollHeight - innerHeight, pct = max > 0 ? Math.round(scrollY / max * 100) : 100;
    marks.forEach(function (m) { if (pct >= m && !hit[m]) { hit[m] = 1; track("pf_scroll_depth", { percent: m }); } });
    if (fl) {
      var nearContact = contact ? contact.getBoundingClientRect().top < innerHeight * 0.9 : false;
      fl.classList.toggle("on", scrollY > innerHeight * 0.7 && !nearContact && !document.documentElement.classList.contains("onx-lock"));
    }
  }
  addEventListener("scroll", function () { if (!ticking) { ticking = true; requestAnimationFrame(onScroll); } }, { passive: true });
  onScroll();

  // ---------------- modal helpers ----------------
  var ICON_X = '<svg viewBox="0 0 24 24"><path d="M6 6l12 12M18 6L6 18"/></svg>';
  var ICON_WA = '<svg viewBox="0 0 24 24"><path d="M12 2.2a9.7 9.7 0 0 0-8.4 14.6L2.3 21.8l5.1-1.3A9.7 9.7 0 1 0 12 2.2zm4.4 11.7c-.2-.1-1.4-.7-1.7-.8-.2-.1-.4-.1-.5.1l-.8 1c-.1.2-.3.2-.5.1a6.6 6.6 0 0 1-3.3-2.9c-.2-.4.2-.4.7-1.3.1-.2 0-.3 0-.4l-.8-1.8c-.2-.5-.4-.4-.5-.4h-.5a.9.9 0 0 0-.7.3 2.8 2.8 0 0 0-.9 2.1 4.9 4.9 0 0 0 1 2.6 11.2 11.2 0 0 0 4.3 3.8c1.6.7 2.2.7 3 .6a2.6 2.6 0 0 0 1.7-1.2 2.1 2.1 0 0 0 .1-1.2c0-.1-.2-.2-.4-.3z"/></svg>';
  var lastFocus = null, openModal = null;
  function makeModal(cls, label) {
    var m = document.createElement("div");
    m.className = "onx-modal " + cls; m.setAttribute("role", "dialog"); m.setAttribute("aria-modal", "true"); m.setAttribute("aria-label", label);
    m.innerHTML = '<button class="m-close" type="button" aria-label="إغلاق">' + ICON_X + "</button>";
    document.body.appendChild(m);
    m.addEventListener("click", function (e) { if (e.target === m) close(); });
    m.querySelector(".m-close").addEventListener("click", close);
    return m;
  }
  function open(m) {
    lastFocus = document.activeElement; openModal = m; m.classList.add("open");
    document.documentElement.classList.add("onx-lock"); onScroll();
    setTimeout(function () { m.querySelector(".m-close").focus(); }, 30);
    try { history.pushState({ onxModal: 1 }, ""); } catch (e) {}
  }
  function close(fromPop) {
    if (!openModal) return;
    var m = openModal; openModal = null; m.classList.remove("open");
    var f = m.querySelector("iframe"); if (f) f.remove();             // stops playback
    document.documentElement.classList.remove("onx-lock"); onScroll();
    if (lastFocus && lastFocus.focus) lastFocus.focus();
    if (fromPop !== true) { try { if (history.state && history.state.onxModal) history.back(); } catch (e) {} }
  }
  addEventListener("popstate", function () { if (openModal) close(true); });   // phone "back" closes the viewer
  document.addEventListener("keydown", function (e) {
    if (!openModal) return;
    if (e.key === "Escape") close();
    if (openModal === lb) { if (e.key === "ArrowLeft") step(1); if (e.key === "ArrowRight") step(-1); }
    if (e.key === "Tab") {                                        // keep focus inside
      var f = openModal.querySelectorAll("button, a[href], iframe"), first = f[0], last = f[f.length - 1];
      if (e.shiftKey && document.activeElement === first) { e.preventDefault(); last.focus(); }
      else if (!e.shiftKey && document.activeElement === last) { e.preventDefault(); first.focus(); }
    }
  });

  // ---------------- video modal (Google Drive preview, loaded only on click) ----------------
  var vm = makeModal("onx-video", "تشغيل الفيديو");
  vm.insertAdjacentHTML("beforeend", '<div class="m-frame"><div class="m-spin">جارٍ تحميل الفيديو…</div></div>' +
    '<div class="m-bar"><a class="m-open" href="#" target="_blank" rel="noopener">لم يعمل الفيديو؟ افتحه مباشرة في Google Drive</a>' +
    '<a class="wa-mini" data-wa data-section="video_modal" data-cta="video_modal" target="_blank" rel="noopener" href="' + (waLink || "#videos") + '">' + (waLink ? ICON_WA : "") + "<span>تواصل معنا</span></a></div>");
  document.addEventListener("click", function (e) {
    var a = e.target.closest && e.target.closest(".onx-pf a.vid[data-vid]");
    if (!a || e.ctrlKey || e.metaKey || e.shiftKey) return;
    e.preventDefault();
    var id = a.getAttribute("data-vid"), frame = vm.querySelector(".m-frame");
    frame.className = "m-frame " + (a.getAttribute("data-orient") === "h" ? "h" : "v");
    var old = frame.querySelector("iframe"); if (old) old.remove();
    var ifr = document.createElement("iframe");
    ifr.src = "https://drive.google.com/file/d/" + id + "/preview";
    ifr.title = a.getAttribute("data-title") || "فيديو";
    ifr.allow = "autoplay; fullscreen; picture-in-picture"; ifr.setAttribute("allowfullscreen", "");
    var spin = frame.querySelector(".m-spin"); if (spin) spin.textContent = "جارٍ تحميل الفيديو…";
    clearTimeout(vm._t); vm._t = setTimeout(function () { if (spin) spin.textContent = "إذا لم يظهر الفيديو، افتحه من الرابط بالأسفل"; }, 7000);
    frame.appendChild(ifr);
    vm.querySelector(".m-open").href = "https://drive.google.com/file/d/" + id + "/view";
    open(vm);
    var sec = (a.closest("[data-section]") || {}).getAttribute ? a.closest("[data-section]").getAttribute("data-section") : currentSection;
    track("pf_video_play", { video_id: id, video_title: a.getAttribute("data-title") || "", section: sec.replace(/-\d+$/, "") });
  });

  // ---------------- image viewer (zoom works, swipe, arrows) ----------------
  var lb = makeModal("onx-lightbox", "عرض العمل"), items = [], idx = 0;
  lb.insertAdjacentHTML("beforeend",
    '<button class="m-nav m-prev" type="button" aria-label="السابق"><svg viewBox="0 0 24 24"><path d="M9 5l7 7-7 7"/></svg></button>' +
    '<img class="m-img" alt="">' +
    '<button class="m-nav m-next" type="button" aria-label="التالي"><svg viewBox="0 0 24 24"><path d="M15 5l-7 7 7 7"/></svg></button>' +
    '<div class="m-bar"><span class="m-count"></span><a class="wa-mini" data-wa data-section="work_viewer" data-cta="work_viewer" target="_blank" rel="noopener" href="' + (waLink || "#contact") + '">' + (waLink ? ICON_WA : "") + "<span>أريد عملاً مشابهاً</span></a></div>");
  var img = lb.querySelector(".m-img");
  function show(i) {
    idx = (i + items.length) % items.length;
    var a = items[idx], im = a.querySelector("img");
    img.src = a.getAttribute("data-full"); img.alt = im ? im.alt : "";
    lb.querySelector(".m-count").textContent = (idx + 1) + " / " + items.length;
    var one = items.length < 2; lb.querySelector(".m-prev").hidden = one; lb.querySelector(".m-next").hidden = one;
    var n = items[(idx + 1) % items.length]; if (n) { var pre = new Image(); pre.src = n.getAttribute("data-full"); }
    var sec = a.closest("[data-section]"); sec = sec ? sec.getAttribute("data-section").replace(/-\d+$/, "") : currentSection;
    track("pf_work_view", { work: a.getAttribute("data-work") || "", section: sec });
  }
  function step(d) { show(idx + d); }
  lb.querySelector(".m-prev").addEventListener("click", function () { step(-1); });
  lb.querySelector(".m-next").addEventListener("click", function () { step(1); });
  document.addEventListener("click", function (e) {
    var a = e.target.closest && e.target.closest(".onx-pf a.zoom");
    if (!a || e.ctrlKey || e.metaKey || e.shiftKey) return;
    e.preventDefault();
    // The viewer steps through the works of the same gallery section (or of the hero, for its own tiles).
    var groupOf = function (x) { var g = x.closest("[data-gallery], [data-section]"); return g ? (g.getAttribute("data-gallery") || g.getAttribute("data-section")) : ""; };
    var group = groupOf(a);
    items = Array.prototype.filter.call(document.querySelectorAll(".onx-pf a.zoom"), function (x) { return groupOf(x) === group; });
    open(lb); show(items.indexOf(a));
  });
  var sx = null, sy = null;
  img.addEventListener("touchstart", function (e) { if (e.touches.length === 1) { sx = e.touches[0].clientX; sy = e.touches[0].clientY; } }, { passive: true });
  img.addEventListener("touchend", function (e) {
    if (sx === null) return;
    var dx = e.changedTouches[0].clientX - sx, dy = e.changedTouches[0].clientY - sy; sx = null;
    if (Math.abs(dx) > 50 && Math.abs(dx) > Math.abs(dy) * 1.3) step(dx < 0 ? 1 : -1);   // RTL: swipe left = next
    else if (dy > 90 && Math.abs(dy) > Math.abs(dx) * 1.5) close();                      // swipe down closes
  });

  // service tiles / anchors: smooth scroll
  document.addEventListener("click", function (e) {
    var a = e.target.closest && e.target.closest('.onx-pf a[href^="#"]');
    if (!a) return;
    var t = document.getElementById(a.getAttribute("href").slice(1));
    if (!t) return;
    e.preventDefault();
    t.scrollIntoView({ behavior: matchMedia("(prefers-reduced-motion: reduce)").matches ? "auto" : "smooth", block: "start" });
  });
})();
