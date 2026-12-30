/**
 * UC-118 : les six modèles et les six couleurs. Toutes les couleurs d'un site
 * vivent ici, jamais dans les jetons de l'application. Chaque modèle a sa propre
 * écriture, dans sa feuille de style.
 */

export const SITE_TEMPLATES = [
  "kiosque",
  "mosaique",
  "defile",
  "sommaire",
  "studio",
  "fil",
] as const;
export type SiteTemplate = (typeof SITE_TEMPLATES)[number];

export interface SiteColors {
  nameId: `portfolioSite.palette.${string}`;
  background: string;
  ink: string;
  /** La grande couleur : l'accueil de Kiosque, le bloc du métier, le contact. */
  field: string;
  onField: string;
  accent: string;
  onAccent: string;
  /** L'accent lisible en petit texte sur le fond et sur les blocs en retrait. */
  accentText: string;
  /** Les blocs en retrait et le fond des photos. */
  tint: string;
  isDark: boolean;
}

export const SITE_PALETTES = {
  soleil: {
    nameId: "portfolioSite.palette.soleil",
    background: "#ffffff",
    ink: "#17130a",
    field: "#ffc21a",
    onField: "#17130a",
    accent: "#c92a12",
    onAccent: "#ffffff",
    accentText: "#b8250f",
    tint: "#fff0c2",
    isDark: false,
  },
  lagune: {
    nameId: "portfolioSite.palette.lagune",
    background: "#e6f2f3",
    ink: "#06272e",
    field: "#0a6f7d",
    onField: "#ffffff",
    accent: "#ff7350",
    onAccent: "#26100a",
    accentText: "#0a6675",
    tint: "#ffffff",
    isDark: false,
  },
  hibiscus: {
    nameId: "portfolioSite.palette.hibiscus",
    background: "#fff4f6",
    ink: "#2b0a17",
    field: "#b01450",
    onField: "#ffffff",
    accent: "#b01450",
    onAccent: "#ffffff",
    accentText: "#b01450",
    tint: "#ffd9e3",
    isDark: false,
  },
  craie: {
    nameId: "portfolioSite.palette.craie",
    background: "#ffffff",
    ink: "#111318",
    field: "#1f3bd6",
    onField: "#ffffff",
    accent: "#1f3bd6",
    onAccent: "#ffffff",
    accentText: "#1f3bd6",
    tint: "#eef0f6",
    isDark: false,
  },
  nuit: {
    nameId: "portfolioSite.palette.nuit",
    background: "#101116",
    ink: "#f3f1ec",
    field: "#1c1e26",
    onField: "#f3f1ec",
    accent: "#ff8464",
    onAccent: "#26100a",
    accentText: "#ff8464",
    tint: "#262933",
    isDark: true,
  },
  foret: {
    nameId: "portfolioSite.palette.foret",
    background: "#f2f6f0",
    ink: "#0e2a1d",
    field: "#0f5a3c",
    onField: "#f5fbf4",
    accent: "#0f5a3c",
    onAccent: "#f5fbf4",
    accentText: "#0f5a3c",
    tint: "#dbe8d9",
    isDark: false,
  },
} as const satisfies Record<string, SiteColors>;

export type SitePalette = keyof typeof SITE_PALETTES;

/** R2 : le nom de chaque modèle, à qui il va, et sa couleur de départ. */
export const TEMPLATE_STYLES = {
  kiosque: {
    nameId: "portfolioSite.template.kiosque",
    jobsId: "portfolioSite.template.kiosque.jobs",
    palette: "soleil",
  },
  mosaique: {
    nameId: "portfolioSite.template.mosaique",
    jobsId: "portfolioSite.template.mosaique.jobs",
    palette: "lagune",
  },
  defile: {
    nameId: "portfolioSite.template.defile",
    jobsId: "portfolioSite.template.defile.jobs",
    palette: "hibiscus",
  },
  sommaire: {
    nameId: "portfolioSite.template.sommaire",
    jobsId: "portfolioSite.template.sommaire.jobs",
    palette: "craie",
  },
  studio: {
    nameId: "portfolioSite.template.studio",
    jobsId: "portfolioSite.template.studio.jobs",
    palette: "nuit",
  },
  fil: {
    nameId: "portfolioSite.template.fil",
    jobsId: "portfolioSite.template.fil.jobs",
    palette: "foret",
  },
} as const satisfies Record<
  SiteTemplate,
  { nameId: string; jobsId: string; palette: SitePalette }
>;

/** Celui qui va à tous les métiers : le départ et le repli. */
export const DEFAULT_TEMPLATE: SiteTemplate = "mosaique";

const isKnownPalette = (value: string): value is SitePalette =>
  Object.hasOwn(SITE_PALETTES, value);

export const isSiteTemplate = (value: string): value is SiteTemplate =>
  SITE_TEMPLATES.some((template) => template === value);

/**
 * Ce que l'API envoie, lu avec des replis : un modèle inconnu de ce front devient
 * Mosaïque ; une couleur inconnue, celle du modèle.
 */
export const readSiteStyle = (
  template: string,
  palette: string,
): { template: SiteTemplate; palette: SitePalette } => {
  const known = isSiteTemplate(template) ? template : DEFAULT_TEMPLATE;
  return {
    template: known,
    palette: isKnownPalette(palette) ? palette : TEMPLATE_STYLES[known].palette,
  };
};

/** L'opacité du texte secondaire (rôle, année, lieu) sur le fond et les blocs. */
export const SITE_MUTED_OPACITY = 0.78;

/** La couleur vue d'un texte à moitié transparent sur son fond. */
const blend = (text: string, background: string, opacity: number) =>
  `#${[1, 3, 5]
    .map((start) => {
      const channel = (color: string) =>
        parseInt(color.slice(start, start + 2), 16);
      return Math.round(
        channel(text) * opacity + channel(background) * (1 - opacity),
      )
        .toString(16)
        .padStart(2, "0");
    })
    .join("")}`;

/** Les couples texte et fond que les feuilles de style utilisent, avec le minimum WCAG AA. */
export const siteTextPairs = (colors: SiteColors) => {
  const muted = (text: string, background: string) =>
    blend(text, background, SITE_MUTED_OPACITY);
  const { background, ink, field, onField, accent, onAccent, tint } = colors;
  return (
    [
      ["texte", ink, background],
      ["texte sur un bloc", ink, tint],
      ["texte secondaire", muted(ink, background), background],
      ["texte secondaire sur un bloc", muted(ink, tint), tint],
      ["texte sur la grande couleur", onField, field],
      ["texte sur l'encre", background, ink],
      ["texte secondaire sur l'encre", muted(background, ink), ink],
      ["texte sur l'accent", onAccent, accent],
      ["accent en texte", colors.accentText, background],
      ["accent en texte sur un bloc", colors.accentText, tint],
    ] as const
  ).map(([use, text, on]) => ({ use, text, background: on, minimum: 4.5 }));
};

/**
 * Les débuts de mots qui désignent une famille de métiers, sans accent. L'ordre
 * compte : « web designer » est de l'image, « architecte logiciel » du logiciel,
 * « styliste » un métier de création.
 */
const JOB_KEYWORDS: readonly (readonly [SiteTemplate, RegExp])[] = [
  ["defile", /\b(photo|decorat|interior design|wedding|mariage)/],
  [
    "kiosque",
    /\b(coutur|modelist|stylist|fashion|mode\b|artisan|coiff|hairdress|barber|esthetic|bijou|jewel|tailor|cuisin|chef\b|patiss|menuisi|carpent|tisse|potier|peintre|sculpt)/,
  ],
  [
    "studio",
    /\b(video|camera|cineas|monteu|filmmaker|film editor|event|evenement|design|graphi|marketing|communica|community|publicit|brand|illustrat|animat|ux\b|ui\b)/,
  ],
  [
    "fil",
    /\b(developp|developer|informati|software|logiciel|data\b|donnees|devops|programm|cyber|reseau|network|web\b|it\b|techni|electri|mecani|mechani|plomb|plumb|soud|weld|comptab|account|gestion|manager|assist|secretai|administrat|logisti|banqu|bank|commercial|vend|sales)/,
  ],
  [
    "sommaire",
    /\b(architec|btp\b|genie civil|civil\b|chantier|construction|ingenieu|engineer|macon|topograph|urbanis|journali|redact|writer|auteur|author|enseign|professeur|teacher|lecturer|chercheu|research|formateur|trainer|traduct|translat|editor|consult|conseil|avocat|lawyer|jurist|notair)/,
  ],
];

/** R1 : le modèle conseillé d'après l'intitulé du métier, en français ou en anglais. */
export const recommendedTemplate = (jobTitle: string): SiteTemplate => {
  const words = jobTitle
    .toLowerCase()
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "");
  return (
    JOB_KEYWORDS.find(([, pattern]) => pattern.test(words))?.[0] ??
    DEFAULT_TEMPLATE
  );
};
