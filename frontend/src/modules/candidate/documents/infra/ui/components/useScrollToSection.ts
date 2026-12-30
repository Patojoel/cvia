import { useEffect, type RefObject } from "react";

const MARGIN = 16;

/** Amène la section du CV en cours de saisie dans le cadre, si elle n'y est pas déjà. */
export function useScrollToSection(
  viewport: RefObject<HTMLElement | null>,
  section: string | null,
): void {
  useEffect(() => {
    const frame = viewport.current;
    const target = frame?.querySelector(`[data-section="${section}"]`);
    if (!frame || !target) return;
    const box = frame.getBoundingClientRect();
    const rect = target.getBoundingClientRect();
    if (rect.top >= box.top && rect.bottom <= box.bottom) return;
    frame.scrollTo({
      top: frame.scrollTop + rect.top - box.top - MARGIN,
      behavior: "smooth",
    });
  }, [viewport, section]);
}
