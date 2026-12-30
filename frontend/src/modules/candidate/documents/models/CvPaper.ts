import type {
  CvDocument,
  CvIdentity,
} from "@/modules/candidate/cvs/models/CvDocument";
import { cleanLinks, shownLink } from "@/modules/candidate/cvs/models/cvLinks";

import type { CvFormat, CvLanguage, CvTemplate } from "./CvLayout";
import {
  contrast,
  CV_FONT_FAMILIES,
  DEFAULT_BACKGROUND,
  DEFAULT_CV_STYLE,
  DEFAULT_TEXT,
  MIN_ACCENT_CONTRAST,
  MIN_TEXT_CONTRAST,
  type CvStyle,
} from "./CvStyle";

/**
 * L'aperçu en direct du CV, dessiné dans le navigateur pendant la saisie.
 * Copie des règles du serveur (`CvFormats.Apply`, `CvContent`, `CvTheme`) :
 * le PDF téléchargé reste la référence.
 */

/** Les titres du document, dans la langue choisie pour le CV (pas celle de l'application) : copie de `CvTitles.resx`. */
const TITLES = {
  fr: {
    profile: "Profil",
    summary: "Résumé",
    experience: "Expérience professionnelle",
    education: "Formation",
    skills: "Compétences",
    languages: "Langues",
    projects: "Projets",
    volunteering: "Engagements",
    interests: "Centres d'intérêt",
    referees: "Référents",
    personalDetails: "Informations personnelles",
    birthDate: "Date de naissance",
    nationality: "Nationalité",
    maritalStatus: "Situation familiale",
    present: "aujourd'hui",
    aboutMe: "À propos de moi",
    languageSkills: "Compétences linguistiques",
  },
  en: {
    profile: "Profile",
    summary: "Summary",
    experience: "Work experience",
    education: "Education",
    skills: "Skills",
    languages: "Languages",
    projects: "Projects",
    volunteering: "Volunteering",
    interests: "Interests",
    referees: "Referees",
    personalDetails: "Personal details",
    birthDate: "Date of birth",
    nationality: "Nationality",
    maritalStatus: "Marital status",
    present: "present",
    aboutMe: "About me",
    languageSkills: "Language skills",
  },
} as const;

export interface PaperEntry {
  heading: string;
  detail: string;
  period: string;
  text: string;
  bullets: string[];
}

/** Une section mise à plat ; `side` : rangée dans la colonne du modèle « modern ». */
export interface PaperSection {
  key: string;
  title: string;
  entries: PaperEntry[];
  items: string[];
  side: boolean;
}

/** UC-108 R7 : un lien professionnel, écrit court ; il s'ouvre quand le CV se lit en entier. */
export interface PaperLink {
  text: string;
  href: string;
}

export interface PaperContent {
  fullName: string;
  headline: string;
  contact: string[];
  /** Les liens allumés, sur leur propre ligne sous le contact. */
  links: PaperLink[];
  sections: PaperSection[];
  showsPhoto: boolean;
}

export interface PaperTheme {
  accent: string;
  text: string;
  muted: string;
  background: string;
  /** Le texte posé sur la couleur principale (colonne du modèle « modern »). */
  onAccent: string;
  /** La famille CSS de la police choisie. */
  font: string;
  bodySize: number;
  spacing: number;
  sidebar: boolean;
  centered: boolean;
  roundPhoto: boolean;
}

const TEMPLATE_THEMES: Record<
  CvTemplate,
  Pick<PaperTheme, "accent" | "bodySize" | "spacing" | "sidebar" | "centered">
> = {
  classic: {
    accent: "#1F2937",
    bodySize: 10,
    spacing: 9,
    sidebar: false,
    centered: false,
  },
  modern: {
    accent: "#0F4C5C",
    bodySize: 10,
    spacing: 10,
    sidebar: true,
    centered: false,
  },
  compact: {
    accent: "#374151",
    bodySize: 9,
    spacing: 6,
    sidebar: false,
    centered: false,
  },
  elegant: {
    accent: "#7C2D12",
    bodySize: 10,
    spacing: 11,
    sidebar: false,
    centered: true,
  },
};

/** La couleur `from` rapprochée de `to` d'une part `share` (0 à 1). */
const mix = (from: string, to: string, share: number) => {
  const channel = (color: string, start: number) =>
    parseInt(color.slice(start, start + 2), 16);
  const blend = (start: number) =>
    Math.round(
      channel(from, start) +
        (channel(to, start) - channel(from, start)) * share,
    )
      .toString(16)
      .padStart(2, "0");
  return `#${blend(1)}${blend(3)}${blend(5)}`.toUpperCase();
};

/**
 * UC-041 : le style d'un modèle, corrigé par l'apparence choisie (UC-048).
 * Copie de `CvTheme` du serveur.
 */
export const paperTheme = (
  template: CvTemplate,
  style: CvStyle = DEFAULT_CV_STYLE,
): PaperTheme => {
  const base = TEMPLATE_THEMES[template];
  const background = style.background ?? DEFAULT_BACKGROUND;
  const text = style.textColor ?? DEFAULT_TEXT;
  // Couleur du modèle illisible sur le fond choisi : les titres prennent la couleur du texte.
  const accent =
    style.accent ??
    (contrast(base.accent, background) >= MIN_ACCENT_CONTRAST
      ? base.accent
      : text);
  return {
    ...base,
    accent,
    text,
    muted: mix(text, background, 0.3),
    background,
    onAccent:
      contrast("#FFFFFF", accent) >= MIN_TEXT_CONTRAST ? "#FFFFFF" : "#111827",
    font: CV_FONT_FAMILIES[style.font].css,
    bodySize:
      base.bodySize +
      (style.textSize === "small" ? -1 : style.textSize === "large" ? 1 : 0),
    spacing:
      base.spacing *
      (style.spacing === "tight" ? 0.7 : style.spacing === "airy" ? 1.35 : 1),
    roundPhoto: style.photoShape === "round",
  };
};

export interface PaperOptions {
  format: CvFormat;
  showPhoto: boolean;
  hasPhoto: boolean;
  language: CvLanguage;
  /** UC-038 : les sections montrées même vides (premier CV), pour voir ce qui reste à remplir. */
  pending?: readonly string[];
}

const hasText = (value: string) => value.trim().length > 0;
const join = (...parts: string[]) => parts.filter(hasText).join(", ");

/** « 2021-03 » devient « 03/2021 » ; une autre écriture reste telle quelle. */
export const paperMonth = (value: string) => {
  const match = /^(\d{4})-(\d{2})$/.exec(value);
  return match ? `${match[2]}/${match[1]}` : value;
};

/** « 03/2021 - aujourd'hui » ; rien sans dates. */
export const paperPeriod = (start: string, end: string, present: string) =>
  !hasText(start) && !hasText(end)
    ? ""
    : `${paperMonth(start)} - ${hasText(end) ? paperMonth(end) : present}`;

const birthDate = (value: string, language: CvLanguage) => {
  if (!/^\d{4}-\d{2}-\d{2}$/.test(value)) return null;
  const date = new Date(`${value}T00:00:00Z`);
  if (Number.isNaN(date.getTime())) return null;
  return new Intl.DateTimeFormat(language, {
    day: "numeric",
    month: "long",
    year: "numeric",
    timeZone: "UTC",
  }).format(date);
};

const personalDetails = (identity: CvIdentity, language: CvLanguage) => {
  const titles = TITLES[language];
  const details: string[] = [];
  const birth = birthDate(identity.birthDate, language);
  if (birth) details.push(`${titles.birthDate} : ${birth}`);
  if (hasText(identity.nationality))
    details.push(`${titles.nationality} : ${identity.nationality}`);
  if (hasText(identity.maritalStatus))
    details.push(`${titles.maritalStatus} : ${identity.maritalStatus}`);
  return details;
};

/**
 * UC-045 R2 et UC-042 : ce que le format montre du CV, section par section,
 * sans les sections vides. Les informations personnelles ne s'affichent qu'en
 * Afrique francophone et en Europass (sans la situation familiale), les référents qu'en Afrique anglophone, la photo jamais
 * au Canada ni aux États-Unis.
 */
export const paperContent = (
  cv: CvDocument,
  options: PaperOptions,
): PaperContent => {
  const titles = TITLES[options.language];
  const sections: PaperSection[] = [];
  const add = (
    key: string,
    title: string,
    entries: PaperEntry[],
    items: string[] = [],
    side = false,
  ) => {
    const shown = items.filter(hasText);
    if (
      entries.length > 0 ||
      shown.length > 0 ||
      options.pending?.includes(key)
    )
      sections.push({ key, title, entries, items: shown, side });
  };
  const entry = (
    heading: string,
    detail = "",
    period = "",
    text = "",
    bullets: string[] = [],
  ): PaperEntry => ({ heading, detail, period, text, bullets });

  // UC-099 : l'Europass commence par les informations personnelles et met les langues avant les compétences.
  const isEuropass = options.format === "europass";
  const addPersonalDetails = () =>
    add(
      "personalDetails",
      titles.personalDetails,
      [],
      options.format === "africa_fr"
        ? personalDetails(cv.identity, options.language)
        : isEuropass
          ? // La situation familiale n'y figure jamais.
            personalDetails(
              { ...cv.identity, maritalStatus: "" },
              options.language,
            )
          : [],
      true,
    );
  const addLanguages = (title: string) =>
    add(
      "languages",
      title,
      [],
      cv.languages.map((l) =>
        hasText(l.level) ? `${l.name} (${l.level})` : l.name,
      ),
      true,
    );

  if (isEuropass) addPersonalDetails();
  add(
    "summary",
    options.format === "usa"
      ? titles.summary
      : isEuropass
        ? titles.aboutMe
        : titles.profile,
    hasText(cv.summary) ? [entry("", "", "", cv.summary)] : [],
  );
  add(
    "experiences",
    titles.experience,
    cv.experiences.map((e) =>
      entry(
        e.title,
        join(e.company, e.city),
        paperPeriod(e.start, e.end, titles.present),
        "",
        e.missions.filter(hasText),
      ),
    ),
  );
  add(
    "educations",
    titles.education,
    cv.educations.map((e) => entry(e.degree, join(e.school, e.city), e.year)),
  );
  if (isEuropass) addLanguages(titles.languageSkills);
  add("skills", titles.skills, [], cv.skills, true);
  if (!isEuropass) addLanguages(titles.languages);
  add(
    "projects",
    titles.projects,
    cv.projects.map((p) => entry(p.name, "", "", p.description)),
  );
  add(
    "volunteering",
    titles.volunteering,
    cv.volunteering.map((v) =>
      entry(v.role, v.organization, "", v.description),
    ),
  );
  if (!isEuropass) addPersonalDetails();
  add("interests", titles.interests, [], cv.interests, true);
  add(
    "referees",
    titles.referees,
    options.format === "africa_en"
      ? cv.referees.map((r) =>
          entry(r.name, join(r.role, r.organization), "", r.contact),
        )
      : [],
  );

  return {
    fullName: cv.identity.fullName,
    headline: cv.identity.headline,
    contact: [cv.identity.phone, cv.identity.email, cv.identity.city].filter(
      hasText,
    ),
    links: cleanLinks(cv.links)
      .filter((link) => link.onCv)
      .map(({ url }) => ({ text: shownLink(url), href: url })),
    sections,
    showsPhoto:
      options.showPhoto &&
      options.hasPhoto &&
      options.format !== "canada" &&
      options.format !== "usa",
  };
};
