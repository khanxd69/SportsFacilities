import "bootstrap";

// Landing page stats-strip count-up — animates each .stat .n from 0 to its real
// data-count value once the strip scrolls into view. Purely cosmetic; the underlying
// numbers come from the server (Controllers/HomeController.cs), never fabricated here.
function initStatsCountUp() {
  const strip = document.getElementById("stats-strip");
  if (!strip || !("IntersectionObserver" in window)) return;

  const animate = () => {
    strip.querySelectorAll(".stat .n").forEach((el) => {
      const target = parseInt(el.getAttribute("data-count") || "0", 10);
      const steps = 24;
      const increment = Math.max(1, Math.round(target / steps));
      let current = 0;
      const timer = setInterval(() => {
        current += increment;
        if (current >= target) {
          current = target;
          clearInterval(timer);
        }
        el.textContent = String(current);
      }, 40);
    });
  };

  const observer = new IntersectionObserver(
    (entries) => {
      entries.forEach((entry) => {
        if (entry.isIntersecting) {
          animate();
          observer.disconnect();
        }
      });
    },
    { threshold: 0.4 }
  );
  observer.observe(strip);
}

document.addEventListener("DOMContentLoaded", initStatsCountUp);
