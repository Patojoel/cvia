import { useEffect, useRef, useState } from "react";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { canRetry } from "@/shared/errors/canRetry";
import type { ErrorState } from "@/shared/errors/getErrorState";

import {
  CV_FONT_FAMILIES,
  CV_FONTS,
  CV_PALETTES,
  CV_PHOTO_SHAPES,
  CV_SPACINGS,
  CV_TEXT_SIZES,
  colorRefusal,
  DEFAULT_CV_STYLE,
  isCustomColor,
  isDefaultStyle,
  normalizeColor,
  oneOf,
  unreadableColor,
  type CvColorRole,
  type CvStyle,
} from "../../../../models/CvStyle";
import { saveCvStyleAsync } from "../../../../usecases/save-cv-style/SaveCvStyleAsync";
import { useGetMyCvStyleQuery } from "../../../api/documentsApi";
import { documentsErrorMessage } from "../../documentsErrorMessage";

/** Un code saisi au sélecteur s'enregistre quand le doigt s'arrête. */
const SAVE_DELAY_MS = 400;

/**
 * UC-048 : l'onglet Style de la mise en page. Chaque réglage s'enregistre
 * aussitôt (gratuit, R5) ; une couleur illisible n'est pas envoyée, l'écran
 * propose la plus proche qui se lit (R3).
 */
export function useStylePanel() {
  // 1. Paramètres et outils
  const dispatch = useAppDispatch();
  const { formatMessage } = useI18n();

  // 2. Lectures
  const query = useGetMyCvStyleQuery();

  // 3. État local : le dernier choix (affiché tout de suite), et l'envoi en attente.
  const [draft, setDraft] = useState<CvStyle | null>(null);
  // Le réglage refusé par le réseau, pour le renvoyer tel quel.
  const [failed, setFailed] = useState<{
    error: ErrorState;
    style: CvStyle;
  } | null>(null);
  const timer = useRef<number | undefined>(undefined);
  const pending = useRef<CvStyle | null>(null);

  // 4. Valeurs dérivées
  const style = draft ?? query.data ?? DEFAULT_CV_STYLE;
  const refusal = colorRefusal(style);

  // 5. Actions
  const save = async (next: CvStyle) => {
    pending.current = null;
    const result = await dispatch(saveCvStyleAsync(next));
    if (!saveCvStyleAsync.fulfilled.match(result)) {
      setFailed({
        error: result.payload ?? { kind: "unknown" },
        style: next,
      });
      setDraft(null);
    }
  };

  const apply = (next: CvStyle) => {
    setDraft(next);
    setFailed(null);
    window.clearTimeout(timer.current);
    pending.current = null;
    if (unreadableColor(next)) return;
    pending.current = next;
    timer.current = window.setTimeout(() => void save(next), SAVE_DELAY_MS);
  };

  // 6. Effet : quitter l'écran envoie le dernier choix encore en attente.
  useEffect(
    () => () => {
      window.clearTimeout(timer.current);
      if (pending.current) void dispatch(saveCvStyleAsync(pending.current));
    },
    [dispatch],
  );

  // 7. Contrat rendu à la vue
  return {
    style,
    colors: (["accent", "textColor", "background"] as const).map((role) => ({
      role,
      value: style[role],
      palette: CV_PALETTES[role],
      isCustom: isCustomColor(role, style[role]),
    })),
    chooseColor: (role: CvColorRole, value: string | null) =>
      apply({ ...style, [role]: value }),
    typeColor: (role: CvColorRole, value: string) => {
      const color = normalizeColor(value);
      if (color) apply({ ...style, [role]: color });
    },
    fonts: CV_FONTS.map((font) => ({ font, ...CV_FONT_FAMILIES[font] })),
    chooseFont: (value: string) => {
      const font = oneOf(CV_FONTS, value);
      if (font) apply({ ...style, font });
    },
    sizes: CV_TEXT_SIZES,
    chooseSize: (value: string) => {
      const textSize = oneOf(CV_TEXT_SIZES, value);
      if (textSize) apply({ ...style, textSize });
    },
    spacings: CV_SPACINGS,
    chooseSpacing: (value: string) => {
      const spacing = oneOf(CV_SPACINGS, value);
      if (spacing) apply({ ...style, spacing });
    },
    shapes: CV_PHOTO_SHAPES,
    chooseShape: (value: string) => {
      const photoShape = oneOf(CV_PHOTO_SHAPES, value);
      if (photoShape) apply({ ...style, photoShape });
    },
    refusal: refusal
      ? {
          ...refusal,
          accept: () => apply({ ...style, [refusal.role]: refusal.suggestion }),
        }
      : null,
    printNote: style.background !== null,
    isDefault: isDefaultStyle(style),
    reset: () => apply(DEFAULT_CV_STYLE),
    errorMessage: failed
      ? documentsErrorMessage(failed.error, formatMessage)
      : null,
    retryAction:
      failed && canRetry(failed.error) ? () => apply(failed.style) : undefined,
  };
}

export type StylePanelBehavior = ReturnType<typeof useStylePanel>;
