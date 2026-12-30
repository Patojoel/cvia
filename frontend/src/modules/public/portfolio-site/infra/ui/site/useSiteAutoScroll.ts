import { useEffect, type RefObject } from "react";

/** La durée d'un aller et retour, pauses comprises. */
const CYCLE = 16_000;
/** On montre l'accueil et les premières réalisations, pas tout le site. */
const SCREENS = 3.2;

/** Où en est la visite, de 0 (haut) à 1 : pause, descente, pause, remontée. */
export const tourPosition = (elapsed: number): number => {
  const cycle = (elapsed % CYCLE) / CYCLE;
  const ramp =
    cycle < 0.12
      ? 0
      : cycle < 0.55
        ? (cycle - 0.12) / 0.43
        : cycle < 0.7
          ? 1
          : cycle < 0.95
            ? 1 - (cycle - 0.7) / 0.25
            : 0;
  return ramp * ramp * (3 - 2 * ramp);
};

/**
 * Fait défiler tout seul l'aperçu d'un site, pour montrer ses animations. S'arrête
 * dès qu'on le touche, et ne démarre pas si l'appareil demande moins de mouvement.
 */
export function useSiteAutoScroll(
  scroller: RefObject<HTMLElement | null>,
  isEnabled: boolean,
) {
  useEffect(() => {
    const element = scroller.current;
    if (
      !element ||
      !isEnabled ||
      window.matchMedia("(prefers-reduced-motion: reduce)").matches
    )
      return;
    let frame = 0;
    let start = 0;
    const step = (now: number) => {
      start ||= now;
      const reach = Math.min(
        element.scrollHeight - element.clientHeight,
        element.clientHeight * SCREENS,
      );
      element.scrollTop = reach * tourPosition(now - start);
      frame = requestAnimationFrame(step);
    };
    const stop = () => cancelAnimationFrame(frame);
    frame = requestAnimationFrame(step);
    element.addEventListener("pointerdown", stop);
    element.addEventListener("wheel", stop, { passive: true });
    return () => {
      stop();
      element.removeEventListener("pointerdown", stop);
      element.removeEventListener("wheel", stop);
    };
  }, [scroller, isEnabled]);
}
