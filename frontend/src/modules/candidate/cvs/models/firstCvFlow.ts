import {
  emptyEducation,
  emptyExperience,
  type CvDocument,
  type CvEducation,
  type CvExperience,
  type CvIdentity,
  type CvLanguage,
} from "./CvDocument";

/** UC-038 R1 : l'identité, demandée une seule fois après la première connexion. */
export const WELCOME_STEPS = [
  "identity.name",
  "identity.job",
  "identity.contact",
  "identity.photo",
  "identity.next",
] as const;
export type WelcomeStep = (typeof WELCOME_STEPS)[number];

/** UC-038 : la création, une question par écran. */
export const CREATION_STEPS = [
  "work.any",
  "work.job",
  "work.years",
  "work.tasks",
  "work.recap",
  "studies.degree",
  "skills.list",
  "languages.list",
  "layout.template",
] as const;
export type CreationStep = (typeof CREATION_STEPS)[number];
export type FirstCvStep = WelcomeStep | CreationStep;

/** Les étapes numérotées en haut de l'écran. */
export const WELCOME_STAGES = ["name", "job", "contact", "photo"] as const;
export const CREATION_STAGES = [
  "work",
  "studies",
  "skills",
  "languages",
  "layout",
] as const;
export type WelcomeStage = (typeof WELCOME_STAGES)[number];
export type CreationStage = (typeof CREATION_STAGES)[number];
/** UC-034 : montrer son CV, le laisser lire, puis vérifier. */
export const IMPORT_STAGES = ["file", "read", "check"] as const;
export type ImportStage = (typeof IMPORT_STAGES)[number];
export type FirstCvStage = WelcomeStage | CreationStage | ImportStage;

/** Le rang de l'étape en cours ; après la dernière, toutes sont cochées. */
export const welcomeStageIndex = (step: WelcomeStep): number =>
  WELCOME_STEPS.indexOf(step);
export const creationStageIndex = (step: CreationStep): number =>
  CREATION_STAGES.findIndex((stage) => step.startsWith(`${stage}.`));

const has = (value: string, length = 2) => value.trim().length >= length;

/** L'e-mail est facultatif ; écrit, il doit ressembler à une adresse. */
export const isEmailOrEmpty = (email: string): boolean =>
  email.trim() === "" || /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email.trim());

export type MissingAnswer =
  "name" | "job" | "city" | "phone" | "email" | "workJob";

/** La réponse obligatoire qui manque à cette étape, pour le dire sous le bouton ; null : on peut continuer. */
export const missingAnswer = (
  step: FirstCvStep,
  { identity }: CvDocument,
  experience: CvExperience | undefined,
): MissingAnswer | null => {
  switch (step) {
    case "identity.name":
      return has(identity.fullName) ? null : "name";
    case "identity.job":
      return has(identity.headline) ? null : "job";
    case "identity.contact":
      if (!has(identity.city)) return "city";
      if (identity.phone.replace(/\D/g, "").length < 8) return "phone";
      return isEmailOrEmpty(identity.email) ? null : "email";
    case "work.job":
      return has(experience?.title ?? "") ? null : "workJob";
    default:
      return null;
  }
};

/** Peut-on continuer ? Seules les réponses obligatoires retiennent le candidat. */
export const canLeaveStep = (
  step: FirstCvStep,
  document: CvDocument,
  experience: CvExperience | undefined,
): boolean => missingAnswer(step, document, experience) === null;

/** R1 : les réponses obligatoires sont là ; la photo et l'e-mail n'en font pas partie. */
export const isIdentityComplete = (document: CvDocument): boolean =>
  WELCOME_STEPS.every((step) => canLeaveStep(step, document, undefined));

/** R3 : reprendre au même endroit ; une réponse obligatoire qui manque passe avant. */
export const resumeWelcomeStep = (
  saved: string,
  document: CvDocument,
): WelcomeStep => {
  const missing = WELCOME_STEPS.findIndex(
    (step) => !canLeaveStep(step, document, undefined),
  );
  const reached = WELCOME_STEPS.findIndex((step) => step === saved);
  if (missing >= 0)
    return WELCOME_STEPS[
      reached < 0 ? missing : Math.min(missing, reached)
    ] as WelcomeStep;
  // Identité complète : la suite, sauf si le candidat était revenu en arrière.
  return reached < 0
    ? "identity.next"
    : (WELCOME_STEPS[reached] as WelcomeStep);
};

/** Une étape inconnue (ancien parcours) reprend à la première partie vide. */
export const resumeCreationStep = (
  saved: string,
  document: CvDocument,
): CreationStep => {
  const known = CREATION_STEPS.find((step) => step === saved);
  const hasWork = document.experiences.length > 0;
  if (known) return known.startsWith("work.") && !hasWork ? "work.any" : known;
  return hasWork ? "work.recap" : "work.any";
};

export const nextWelcomeStep = (step: WelcomeStep): WelcomeStep =>
  WELCOME_STEPS[WELCOME_STEPS.indexOf(step) + 1] ?? "identity.next";

export const previousWelcomeStep = (step: WelcomeStep): WelcomeStep | null =>
  WELCOME_STEPS[WELCOME_STEPS.indexOf(step) - 1] ?? null;

/** Après « Avez-vous déjà travaillé ? », le bouton touché décide ; ensuite, l'ordre. */
export const nextCreationStep = (step: CreationStep): CreationStep | null =>
  CREATION_STEPS[CREATION_STEPS.indexOf(step) + 1] ?? null;

/** R9 : sans travail, « Retour » saute aussi les écrans du travail. */
export const previousCreationStep = (
  step: CreationStep,
  document: CvDocument,
): CreationStep | null => {
  if (step === "work.any" || step === "work.recap") return null;
  if (step === "studies.degree")
    return document.experiences.length > 0 ? "work.recap" : "work.any";
  if (step === "work.job")
    return filledExperiences(document).length > 1 ? "work.recap" : "work.any";
  return CREATION_STEPS[CREATION_STEPS.indexOf(step) - 1] ?? null;
};

/** L'avancement sur 100, d'après l'étape atteinte : l'identité en est le premier tiers. */
export const firstCvProgress = (saved: string): number => {
  const reached = CREATION_STEPS.findIndex((step) => step === saved);
  return Math.round(30 + (Math.max(0, reached) / CREATION_STEPS.length) * 70);
};

/** La partie du CV montrée en haut de l'écran pendant la question. */
export const paperFocus = (step: FirstCvStep): string => {
  if (step === "identity.contact") return "contact";
  if (step.startsWith("identity.") || step.startsWith("layout."))
    return "header";
  if (step.startsWith("work.")) return "experiences";
  if (step.startsWith("studies.")) return "educations";
  return step.startsWith("skills.") ? "skills" : "languages";
};

const PAPER_SECTIONS = ["experiences", "educations", "skills", "languages"];

/** Les parties encore à remplir, dessinées en gris sur l'aperçu ; une partie passée n'y est plus (R9). */
export const pendingSections = (step: FirstCvStep): string[] => {
  if (step.startsWith("identity.")) return PAPER_SECTIONS;
  return PAPER_SECTIONS.slice(creationStageIndex(step as CreationStep));
};

// --- Le travail ---

const filledExperiences = (document: CvDocument): CvExperience[] =>
  document.experiences.filter((e) => has(e.title, 1));

export const FIRST_YEAR = 1960;

/** L'année d'une période « 2022 » ou « 2022-01 » ; `fallback` si elle est vide. */
export const yearOf = (period: string, fallback: number): number => {
  const year = Number.parseInt(period.slice(0, 4), 10);
  return Number.isNaN(year) ? fallback : year;
};

/** Un nouveau travail, à la suite des autres : on commence par le plus récent. */
export const addExperience = (document: CvDocument): CvDocument => ({
  ...document,
  experiences: [...filledExperiences(document), emptyExperience()],
});

export const updateExperience = (
  document: CvDocument,
  index: number,
  change: Partial<CvExperience>,
): CvDocument => ({
  ...document,
  experiences: document.experiences.map((experience, i) =>
    i === index ? { ...experience, ...change } : experience,
  ),
});

export const removeExperience = (
  document: CvDocument,
  index: number,
): CvDocument => ({
  ...document,
  experiences: document.experiences.filter((_, i) => i !== index),
});

/** Un travail commencé puis abandonné ne laisse pas de ligne vide sur le CV. */
export const withoutEmptyExperiences = (document: CvDocument): CvDocument => ({
  ...document,
  experiences: filledExperiences(document),
});

/** Les années affichées à l'ouverture de l'écran : celles du travail, ou les deux dernières années. */
export const withYears = (
  experience: CvExperience,
  thisYear: number,
): CvExperience =>
  experience.start.trim()
    ? experience
    : { ...experience, start: `${thisYear - 2}`, end: `${thisYear}` };

/** Une année de plus ou de moins ; la fin ne passe jamais avant le début. */
export const shiftYear = (
  experience: CvExperience,
  field: "start" | "end",
  delta: number,
  thisYear: number,
): CvExperience => {
  const clamp = (year: number) =>
    Math.min(thisYear, Math.max(FIRST_YEAR, year));
  const year = clamp(yearOf(experience[field], thisYear) + delta);
  if (field === "end") {
    return year < yearOf(experience.start, FIRST_YEAR)
      ? experience
      : { ...experience, end: `${year}` };
  }
  const ends = experience.end && yearOf(experience.end, thisYear) < year;
  return {
    ...experience,
    start: `${year}`,
    end: ends ? `${year}` : experience.end,
  };
};

/** La même règle pour une année choisie dans la liste. */
export const setYear = (
  experience: CvExperience,
  field: "start" | "end",
  year: number,
  thisYear: number,
): CvExperience =>
  shiftYear(
    experience,
    field,
    year - yearOf(experience[field], thisYear),
    thisYear,
  );

/** « J'y travaille encore » : un poste actuel n'a pas de fin. */
export const toggleStillThere = (
  experience: CvExperience,
  thisYear: number,
): CvExperience => ({
  ...experience,
  end: experience.end ? "" : `${thisYear}`,
});

// --- Les études ---

/** Touche un diplôme : il devient le dernier diplôme ; le même le retire. */
export const chooseDegree = (
  document: CvDocument,
  degree: string,
  thisYear: number,
): CvDocument => {
  const [first, ...others] = document.educations;
  if (first?.degree === degree) return { ...document, educations: others };
  return {
    ...document,
    educations: [
      { ...(first ?? { ...emptyEducation(), year: `${thisYear}` }), degree },
      ...others,
    ],
  };
};

export const updateEducation = (
  document: CvDocument,
  change: Partial<CvEducation>,
): CvDocument => {
  const [first, ...others] = document.educations;
  return first
    ? { ...document, educations: [{ ...first, ...change }, ...others] }
    : document;
};

// --- Les atouts et les langues ---

/** Un objectif court et atteignable. */
export const SKILLS_GOAL = 4;

export const skillsLeft = (document: CvDocument): number =>
  Math.max(0, SKILLS_GOAL - document.skills.length);

/** Touche un niveau ; le même niveau retire la langue. */
export const chooseLanguageLevel = (
  document: CvDocument,
  name: string,
  level: string,
): CvDocument => {
  const known = document.languages.find((l) => l.name === name);
  if (known?.level === level)
    return {
      ...document,
      languages: document.languages.filter((l) => l.name !== name),
    };
  return {
    ...document,
    languages: known
      ? document.languages.map((l) => (l.name === name ? { ...l, level } : l))
      : [...document.languages, { name, level }],
  };
};

/** Les langues du pays, puis celles du candidat qui n'y sont pas, avec le niveau déjà donné. */
export const languageRows = (
  proposed: readonly string[],
  known: readonly CvLanguage[],
): CvLanguage[] =>
  [...new Set([...proposed, ...known.map((l) => l.name)])].map((name) => ({
    name,
    level: known.find((l) => l.name === name)?.level ?? "",
  }));

// --- L'identité déjà connue ---

/** R1 : le numéro et l'adresse du compte remplissent les cases vides. */
export const withAccountContact = (
  document: CvDocument,
  account: { phoneNumber: string | null; email: string | null } | undefined,
): CvDocument => {
  const { identity } = document;
  return {
    ...document,
    identity: {
      ...identity,
      phone: identity.phone || (account?.phoneNumber ?? ""),
      email: identity.email || (account?.email ?? ""),
    },
  };
};

/** R2 : ce que le candidat a déjà dit de lui l'emporte sur ce que l'import a lu. */
export const withKnownIdentity = (
  read: CvDocument,
  known: CvIdentity,
): CvDocument => ({
  ...read,
  identity: Object.fromEntries(
    Object.entries(read.identity).map(([field, value]) => [
      field,
      known[field as keyof CvIdentity].trim() || value,
    ]),
  ) as unknown as CvIdentity,
});

/** « Bonjour Awa » : le premier mot du nom. */
export const firstNameOf = ({ identity }: CvDocument): string =>
  identity.fullName.trim().split(/\s+/)[0] ?? "";
