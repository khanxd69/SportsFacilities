import "bootstrap";

// Password show/hide toggle — markup comes from TagHelpers/InputTagHelper.cs
// (every <sf-input type="password"> gets one automatically). Never submits the form.
function initPasswordToggles() {
  document.querySelectorAll(".password-toggle-btn").forEach((btn) => {
    btn.addEventListener("click", () => {
      const targetId = btn.getAttribute("data-password-toggle");
      const input = targetId && document.getElementById(targetId);
      if (!input) return;

      const showing = input.type === "password";
      input.type = showing ? "text" : "password";
      btn.classList.toggle("is-visible", showing);
      const label = showing ? "Hide password" : "Show password";
      btn.setAttribute("aria-label", label);
      btn.title = label;
    });
  });
}

// Image gallery/carousel — markup comes from Views/Shared/Components/_ImageGallery.cshtml.
// Plain crossfade + dot/arrow controls, no external library. Single-image galleries render
// with no prev/next/dots at all, so this is a no-op for them.
function initImageGalleries() {
  document.querySelectorAll("[data-image-gallery]").forEach((gallery) => {
    const slides = Array.from(gallery.querySelectorAll(".image-gallery-slide"));
    const dots = Array.from(gallery.querySelectorAll("[data-gallery-dot]"));
    if (slides.length < 2) return;

    let index = 0;
    const show = (next) => {
      index = (next + slides.length) % slides.length;
      slides.forEach((slide, i) => slide.classList.toggle("is-active", i === index));
      dots.forEach((dot, i) => dot.classList.toggle("is-active", i === index));
    };

    gallery.querySelector("[data-gallery-prev]")?.addEventListener("click", () => show(index - 1));
    gallery.querySelector("[data-gallery-next]")?.addEventListener("click", () => show(index + 1));
    dots.forEach((dot, i) => dot.addEventListener("click", () => show(i)));
  });
}

// Chrome's back button can restore the public landing page from the back/forward cache
// (bfcache) without a fresh server request — modern Chrome even allows this for pages
// marked Cache-Control: no-store (see the CacheControlNoStoreEnterBackForwardCache feature).
// When that happens, HomeController's authenticated redirect never runs, so an authenticated
// user can be left sitting on the public landing page. The spec-defined hook for a bfcache
// restore is the `pageshow` event's `persisted` flag; forced here only on the pages that must
// never be shown stale to an authenticated user (the public Home landing), scoped via the
// data-bfcache-auth attribute MVC emits on <body>. A simple reload re-runs the server-side
// Home routing, which redirects logged-in users to their role dashboard. No-op otherwise.
function initBFCacheAuthGuard() {
  if (!document.body || document.body.getAttribute("data-bfcache-auth") !== "true") return;
  window.addEventListener(
    "pageshow",
    (event) => {
      if (event.persisted) {
        window.location.reload();
      }
    },
    { once: false }
  );
}

document.addEventListener("DOMContentLoaded", () => {
  initPasswordToggles();
  initImageGalleries();
  initBFCacheAuthGuard();
});
