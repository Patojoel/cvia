import { useLayoutEffect, type RefObject } from "react";

import { useElementWidth } from "@/shared/hooks/useElementWidth";

const MARGIN = 10;

const clamp = (value: number, max: number) =>
  Math.min(Math.max(0, value), Math.max(0, max));

/** Amène la partie `focus` de la page dans le cadre, par un glissement CSS. */
const slideTo = (frame: HTMLElement, page: HTMLElement, focus: string) => {
  const section = page.querySelector(`[data-section="${focus}"]`);
  if (!section) return;
  // Positions lues l'une par rapport à l'autre : un glissement en cours ne les fausse pas.
  const pageRect = page.getBoundingClientRect();
  const rect = section.getBoundingClientRect();
  const height = frame.clientHeight;
  // Une longue partie montre sa fin : c'est là que la réponse s'ajoute.
  const top =
    rect.height > height
      ? rect.bottom - pageRect.top - height + MARGIN
      : rect.top - pageRect.top - MARGIN;
  const x = clamp(
    rect.left - pageRect.left - MARGIN,
    pageRect.width - frame.clientWidth,
  );
  const y = clamp(top, pageRect.height - height);
  page.style.transform = `translate(${-x}px, ${-y}px)`;
};

/** Le bandeau suit la partie du CV en cours, et ce qui s'y ajoute (`content`). */
export function usePaperFocus(
  frame: RefObject<HTMLElement | null>,
  paper: RefObject<HTMLElement | null>,
  focus: string,
  content: unknown,
): void {
  const width = useElementWidth(frame);

  useLayoutEffect(() => {
    // Après le dessin de la page : elle attend de connaître sa largeur.
    const id = requestAnimationFrame(() => {
      if (frame.current && paper.current)
        slideTo(frame.current, paper.current, focus);
    });
    return () => cancelAnimationFrame(id);
  }, [frame, paper, focus, content, width]);
}
