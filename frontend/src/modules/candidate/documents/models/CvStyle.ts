/**
 * UC-048 : l'apparence du CV (couleurs, police, taille du texte, espacement,
 * forme de la photo). Copie des règles du serveur (`CvStyle`, `CvColors`) :
 * l'écran refuse avant l'envoi ce que le serveur refuserait.
 */

export const CV_FONTS = [
  "lato",
  "inter",
  "merriweather",
  "source-sans",
] as const;
export type CvFont = (typeof CV_FONTS)[number];

export const CV_TEXT_SIZES = ["small", "normal", "large"] as const;
export type CvTextSize = (typeof CV_TEXT_SIZES)[number];

export const CV_SPACINGS = ["tight", "normal", "airy"] as const;
export type CvSpacing = (typeof CV_SPACINGS)[number];

export const CV_PHOTO_SHAPES = ["square", "round"] as const;
export type CvPhotoShape = (typeof CV_PHOTO_SHAPES)[number];

export type CvColorRole = "accent" | "textColor" | "background";

/** Une couleur `null` est celle du modèle (R6). */
export interface CvStyle {
  font: CvFont;
  textSize: CvTextSize;
  spacing: CvSpacing;
  photoShape: CvPhotoShape;
  accent: string | null;
  textColor: string | null;
  background: string | null;
}

export const DEFAULT_CV_STYLE: CvStyle = {
  font: "lato",
  textSize: "normal",
  spacing: "normal",
  photoShape: "square",
  accent: null,
  textColor: null,
  background: null,
};

export const DEFAULT_TEXT = "#000000";
export const DEFAULT_BACKGROUND = "#FFFFFF";
export const MIN_TEXT_CONTRAST = 4.5;
export const MIN_ACCENT_CONTRAST = 3;

/** R2 : 10 couleurs sûres par rôle (lisibles sur un fond blanc ou clair). */
export const CV_PALETTES: Record<CvColorRole, readonly string[]> = {
  accent: [
    "#1F2937",
    "#1E3A8A",
    "#0F4C5C",
    "#047857",
    "#7C2D12",
    "#9D174D",
    "#5B21B6",
    "#B45309",
    "#374151",
    "#0369A1",
  ],
  textColor: [
    "#000000",
    "#111827",
    "#1F2937",
    "#374151",
    "#1E293B",
    "#1C1917",
    "#172554",
    "#14532D",
    "#3B0764",
    "#422006",
  ],
  background: [
    "#FFFFFF",
    "#FAFAF9",
    "#FFFBEB",
    "#F0F9FF",
    "#F0FDF4",
    "#FDF2F8",
    "#F5F3FF",
    "#FEF3C7",
    "#ECFEFF",
    "#F8FAFC",
  ],
};

/** Le nom affiché et la famille CSS de chaque police (fichiers dans `public/fonts`). */
export const CV_FONT_FAMILIES: Record<CvFont, { label: string; css: string }> =
  {
    lato: { label: "Lato", css: "'CV Lato', sans-serif" },
    inter: { label: "Inter", css: "'CV Inter', sans-serif" },
    merriweather: { label: "Merriweather", css: "'CV Merriweather', serif" },
    "source-sans": {
      label: "Source Sans",
      css: "'CV Source Sans', sans-serif",
    },
  };

const HEX = /^#[0-9A-F]{6}$/;

/** « #1e3a8a » devient « #1E3A8A » ; `null` si ce n'est pas un code à 6 chiffres. */
export const normalizeColor = (value: string): string | null => {
  const upper = value.trim().toUpperCase();
  return HEX.test(upper) ? upper : null;
};

const channels = (color: string) =>
  [1, 3, 5].map((start) => parseInt(color.slice(start, start + 2), 16));

const linear = (color: string, start: number) => {
  const c = parseInt(color.slice(start, start + 2), 16) / 255;
  return c <= 0.03928 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4;
};

const luminance = (color: string) =>
  0.2126 * linear(color, 1) +
  0.7152 * linear(color, 3) +
  0.0722 * linear(color, 5);

/** Le rapport de contraste WCAG 2 (de 1 à 21). */
export const contrast = (first: string, second: string) => {
  const a = luminance(first);
  const b = luminance(second);
  return (Math.max(a, b) + 0.05) / (Math.min(a, b) + 0.05);
};

/** R3 : la couleur qui ne se lit pas assez, ou `null` si tout est lisible. */
export const unreadableColor = (style: CvStyle): CvColorRole | null => {
  const background = style.background ?? DEFAULT_BACKGROUND;
  if (contrast(style.textColor ?? DEFAULT_TEXT, background) < MIN_TEXT_CONTRAST)
    return style.background !== null && style.textColor === null
      ? "background"
      : "textColor";
  if (
    style.accent !== null &&
    contrast(style.accent, background) < MIN_ACCENT_CONTRAST
  )
    return "accent";
  return null;
};

const toHex = (values: number[]) =>
  `#${values
    .map((v) =>
      Math.round(Math.min(255, Math.max(0, v)))
        .toString(16)
        .padStart(2, "0"),
    )
    .join("")
    .toUpperCase()}`;

/**
 * R3 : la couleur la plus proche de `color` qui se lit sur `background`,
 * assombrie (fond clair) ou éclaircie (fond sombre) par petits pas.
 */
export const nearestReadable = (
  color: string,
  background: string,
  minimum: number,
): string => {
  const target = luminance(background) > 0.18 ? 0 : 255;
  const start = channels(color);
  for (let step = 1; step <= 20; step += 1) {
    const share = step / 20;
    const next = toHex(start.map((v) => v + (target - v) * share));
    if (contrast(next, background) >= minimum) return next;
  }
  return target === 0 ? "#000000" : "#FFFFFF";
};

/** R3 : la proposition lisible pour la couleur refusée. */
export const readableSuggestion = (
  style: CvStyle,
  role: CvColorRole,
): string => {
  const background = style.background ?? DEFAULT_BACKGROUND;
  if (role === "accent")
    return nearestReadable(
      style.accent ?? DEFAULT_TEXT,
      background,
      MIN_ACCENT_CONTRAST,
    );
  if (role === "textColor")
    return nearestReadable(
      style.textColor ?? DEFAULT_TEXT,
      background,
      MIN_TEXT_CONTRAST,
    );
  // Fond trop sombre pour le texte : on éclaircit le fond.
  return nearestReadable(
    background,
    style.textColor ?? DEFAULT_TEXT,
    MIN_TEXT_CONTRAST,
  );
};

/** Ce qui fait relire l'aperçu du serveur quand l'apparence enregistrée change. */
export const styleKey = (style: CvStyle) =>
  [
    style.font,
    style.textSize,
    style.spacing,
    style.photoShape,
    style.accent ?? "-",
    style.textColor ?? "-",
    style.background ?? "-",
  ].join("|");

/** Une valeur reçue (écran ou API) parmi celles connues, sinon `null`. */
export const oneOf = <T extends string>(
  values: readonly T[],
  value: string,
): T | null => values.find((v) => v === value) ?? null;

/** R6 : l'apparence est celle des modèles (rien n'a été choisi). */
export const isDefaultStyle = (style: CvStyle): boolean =>
  styleKey(style) === styleKey(DEFAULT_CV_STYLE);

/** Une couleur saisie au sélecteur, hors de la palette du rôle. */
export const isCustomColor = (role: CvColorRole, value: string | null) =>
  value !== null && !CV_PALETTES[role].includes(value);

/** R3 : la couleur refusée et la proposition lisible, ou `null` si tout se lit. */
export const colorRefusal = (
  style: CvStyle,
): { role: CvColorRole; suggestion: string } | null => {
  const role = unreadableColor(style);
  return role ? { role, suggestion: readableSuggestion(style, role) } : null;
};
