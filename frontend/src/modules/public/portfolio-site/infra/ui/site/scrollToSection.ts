import { scrollerOf } from "./siteMotion";

/**
 * La rubrique est cherchée dans le site touché : plusieurs aperçus peuvent
 * cohabiter. Dans un aperçu, seul son cadre défile, jamais la page autour.
 */
export const scrollToSection = (from: Element, section: string): void => {
  const site = from.closest<HTMLElement>(".psite");
  const target =
    section === "top"
      ? site
      : site?.querySelector<HTMLElement>(`[data-section="${section}"]`);
  if (!site || !target) return;
  const isCalm = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
  const behavior = isCalm ? "auto" : "smooth";
  const scroller = scrollerOf(site);
  if (scroller) {
    const frame = scroller.getBoundingClientRect();
    // L'aperçu est réduit : les distances mesurées à l'écran aussi.
    const scale = frame.height / scroller.clientHeight || 1;
    const distance = (target.getBoundingClientRect().top - frame.top) / scale;
    scroller.scrollTo({ top: scroller.scrollTop + distance, behavior });
  } else target.scrollIntoView({ behavior, block: "start" });
  target.focus({ preventScroll: true });
};
