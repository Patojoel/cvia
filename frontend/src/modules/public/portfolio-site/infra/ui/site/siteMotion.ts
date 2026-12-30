/**
 * Le moteur d'animation des six modèles (UC-118 R5). Les feuilles de style
 * décrivent chaque mouvement ; ce moteur dit seulement quand :
 *
 * - `data-live` sur le site : les apparitions attendent d'être vues. Sans ce
 *   signal (moins de mouvement demandé, pas de script), tout est déjà visible.
 * - `[data-reveal]` reçoit `data-seen` en entrant dans l'écran.
 * - `[data-progress]` reçoit `--p`, de 0 (il entre en bas) à 1 (il sort en haut).
 * - `[data-spy="rubrique"]` reçoit `data-on` quand sa rubrique est à l'écran.
 * - `[data-count]` compte jusqu'à son nombre la première fois qu'on le voit.
 */
const COUNT_MS = 900;

const isCalm = () =>
  window.matchMedia("(prefers-reduced-motion: reduce)").matches;

/** Ce qui défile autour d'un site : le cadre d'un aperçu, sinon la page. */
export const scrollerOf = (site: Element): HTMLElement | null =>
  site.closest<HTMLElement>("[data-site-scroller]");

const countUp = (element: HTMLElement) => {
  const total = Number(element.dataset.count);
  if (!Number.isFinite(total)) return;
  const start = performance.now();
  const step = (now: number) => {
    const done = Math.min(1, (now - start) / COUNT_MS);
    element.textContent = String(Math.round(total * (1 - (1 - done) ** 3)));
    if (done < 1) requestAnimationFrame(step);
  };
  requestAnimationFrame(step);
};

export const startSiteMotion = (site: HTMLElement): (() => void) => {
  if (isCalm() || typeof IntersectionObserver === "undefined") {
    delete site.dataset.live;
    return () => undefined;
  }
  site.dataset.live = "";
  const scroller = scrollerOf(site);

  const observer = new IntersectionObserver(
    (entries) => {
      for (const { isIntersecting, target } of entries) {
        if (!isIntersecting || !(target instanceof HTMLElement)) continue;
        target.dataset.seen = "";
        observer.unobserve(target);
        const number = target.querySelector<HTMLElement>("[data-count]");
        if (number) countUp(number);
      }
    },
    // Un aperçu défile tout seul : ses blocs apparaissent juste avant d'y entrer.
    scroller
      ? { root: scroller, rootMargin: "0px 0px 25% 0px" }
      : { threshold: 0.12 },
  );
  for (const element of site.querySelectorAll("[data-reveal]:not([data-seen])"))
    observer.observe(element);

  const moving = [...site.querySelectorAll<HTMLElement>("[data-progress]")];
  const spies = [...site.querySelectorAll<HTMLElement>("[data-spy]")].map(
    (link) => ({
      link,
      section: site.querySelector(`[data-section="${link.dataset.spy}"]`),
    }),
  );

  const measure = () => {
    const screen = scroller?.getBoundingClientRect() ?? {
      top: 0,
      bottom: window.innerHeight,
      height: window.innerHeight,
    };
    for (const element of moving) {
      const box = element.getBoundingClientRect();
      const isFar =
        box.bottom < screen.top - screen.height / 2 ||
        box.top > screen.bottom + screen.height / 2;
      if (isFar) continue;
      const progress =
        (screen.bottom - box.top) / (screen.height + box.height || 1);
      element.style.setProperty(
        "--p",
        Math.max(0, Math.min(1, progress)).toFixed(3),
      );
    }
    if (spies.length === 0) return;
    const area = scroller ?? document.documentElement;
    const isAtEnd = area.scrollTop + area.clientHeight >= area.scrollHeight - 8;
    const line = screen.top + screen.height * 0.4;
    const passed = spies.findLastIndex(
      ({ section }) => !!section && section.getBoundingClientRect().top < line,
    );
    const current = isAtEnd ? spies.length - 1 : Math.max(0, passed);
    spies.forEach(({ link }, index) =>
      link.toggleAttribute("data-on", index === current),
    );
  };

  let frame = 0;
  const ask = () => {
    frame ||= requestAnimationFrame(() => {
      frame = 0;
      measure();
    });
  };
  measure();
  const target = scroller ?? window;
  target.addEventListener("scroll", ask, { passive: true });
  // Une image ou une écriture qui arrive change les hauteurs.
  const resizes = new ResizeObserver(ask);
  resizes.observe(site);

  return () => {
    observer.disconnect();
    resizes.disconnect();
    target.removeEventListener("scroll", ask);
    cancelAnimationFrame(frame);
  };
};
