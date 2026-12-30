import { useEffect, useRef } from "react";

/** La bande de réalisations de Défilé : avancer d'un écran, montrer où l'on est. */
export function useRail() {
  const rail = useRef<HTMLUListElement>(null);
  const bar = useRef<HTMLSpanElement>(null);

  useEffect(() => {
    const element = rail.current;
    if (!element) return;
    const show = () =>
      bar.current?.style.setProperty(
        "--p",
        (
          (element.scrollLeft + element.clientWidth) /
          (element.scrollWidth || 1)
        ).toFixed(3),
      );
    show();
    element.addEventListener("scroll", show, { passive: true });
    const resizes = new ResizeObserver(show);
    resizes.observe(element);
    return () => {
      element.removeEventListener("scroll", show);
      resizes.disconnect();
    };
  }, []);

  const move = (direction: -1 | 1) => {
    const element = rail.current;
    if (!element) return;
    const isCalm = window.matchMedia(
      "(prefers-reduced-motion: reduce)",
    ).matches;
    element.scrollBy({
      left: direction * element.clientWidth * 0.7,
      behavior: isCalm ? "auto" : "smooth",
    });
  };

  return [rail, bar, move] as const;
}
