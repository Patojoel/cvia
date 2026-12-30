import type { CSSProperties } from "react";

import {
  SITE_MUTED_OPACITY,
  SITE_PALETTES,
  type SitePalette,
} from "../../../models/siteStyle";

/** Les couleurs choisies, en variables lues par les feuilles de style. */
export const siteVariables = (palette: SitePalette): CSSProperties => {
  const colors = SITE_PALETTES[palette];
  return {
    "--ps-bg": colors.background,
    "--ps-ink": colors.ink,
    "--ps-field": colors.field,
    "--ps-on": colors.onField,
    "--ps-acc": colors.accent,
    "--ps-onacc": colors.onAccent,
    "--ps-at": colors.accentText,
    "--ps-tint": colors.tint,
    "--ps-muted": SITE_MUTED_OPACITY,
    colorScheme: colors.isDark ? "dark" : "light",
  } as CSSProperties;
};
