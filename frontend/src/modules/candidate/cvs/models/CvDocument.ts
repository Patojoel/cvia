import { cleanLinks } from "./cvLinks";

/** Le contenu d'un CV, section par section (CVG-01). Une section passée est une liste vide. */
export interface CvIdentity {
  fullName: string;
  headline: string;
  city: string;
  phone: string;
  email: string;
  /** UC-045 : « 1998-04-12 » ou vide ; avec la nationalité et la situation familiale, montrée seulement par le format Afrique francophone. */
  birthDate: string;
  nationality: string;
  maritalStatus: string;
}

/** Un poste ; `start` et `end` : « 2022 » ou « 2022-01 », une fin vide = poste actuel. */
export interface CvExperience {
  title: string;
  company: string;
  city: string;
  start: string;
  end: string;
  missions: string[];
}

export interface CvEducation {
  degree: string;
  school: string;
  city: string;
  year: string;
}

export interface CvLanguage {
  name: string;
  level: string;
}

export interface CvProject {
  name: string;
  description: string;
}

export interface CvVolunteering {
  role: string;
  organization: string;
  description: string;
}

/** UC-045 : une personne qui peut recommander le candidat (format Afrique anglophone). */
export interface CvReferee {
  name: string;
  role: string;
  organization: string;
  contact: string;
}

/** UC-108 : un lien professionnel ; `onCv` : montré sur les CV, sinon seulement sur le portfolio. */
export interface CvLink {
  url: string;
  onCv: boolean;
}

export interface CvDocument {
  identity: CvIdentity;
  summary: string;
  experiences: CvExperience[];
  educations: CvEducation[];
  skills: string[];
  languages: CvLanguage[];
  projects: CvProject[];
  volunteering: CvVolunteering[];
  interests: string[];
  referees: CvReferee[];
  links: CvLink[];
}

export const emptyCvDocument = (): CvDocument => ({
  identity: {
    fullName: "",
    headline: "",
    city: "",
    phone: "",
    email: "",
    birthDate: "",
    nationality: "",
    maritalStatus: "",
  },
  summary: "",
  experiences: [],
  educations: [],
  skills: [],
  languages: [],
  projects: [],
  volunteering: [],
  interests: [],
  referees: [],
  links: [],
});

export const emptyExperience = (): CvExperience => ({
  title: "",
  company: "",
  city: "",
  start: "",
  end: "",
  missions: [],
});
export const emptyEducation = (): CvEducation => ({
  degree: "",
  school: "",
  city: "",
  year: "",
});
export const emptyLanguage = (): CvLanguage => ({ name: "", level: "" });
export const emptyProject = (): CvProject => ({ name: "", description: "" });
export const emptyReferee = (): CvReferee => ({
  name: "",
  role: "",
  organization: "",
  contact: "",
});
export const emptyVolunteering = (): CvVolunteering => ({
  role: "",
  organization: "",
  description: "",
});

/** Les missions s'écrivent une par ligne : le texte garde les lignes en cours de saisie. */
export const missionsToText = (missions: readonly string[]): string =>
  missions.join("\n");
export const textToMissions = (text: string): string[] =>
  text.length === 0 ? [] : text.split("\n");

/** Ajoute une étiquette (compétence, centre d'intérêt) sans doublon ni vide. */
export const addTag = (tags: readonly string[], value: string): string[] => {
  const tag = value.trim();
  if (!tag) return [...tags];
  const exists = tags.some((t) => t.toLowerCase() === tag.toLowerCase());
  return exists ? [...tags] : [...tags, tag];
};

const trimmed = <T extends object>(item: T): T =>
  Object.fromEntries(
    Object.entries(item).map(([key, value]) => [
      key,
      typeof value === "string" ? value.trim() : value,
    ]),
  ) as T;

const isFilled = (item: object): boolean =>
  Object.values(item).some((value) =>
    Array.isArray(value)
      ? value.length > 0
      : typeof value === "string" && value.trim().length > 0,
  );

/**
 * Le document tel qu'il part à l'API : textes sans espaces autour, lignes
 * vides retirées, entrées entièrement vides retirées.
 */
export const cleanCvDocument = (document: CvDocument): CvDocument => ({
  identity: trimmed(document.identity),
  summary: document.summary.trim(),
  experiences: document.experiences
    .map((e) => ({
      ...trimmed(e),
      missions: e.missions.map((m) => m.trim()).filter(Boolean),
    }))
    .filter(isFilled),
  educations: document.educations.map(trimmed).filter(isFilled),
  skills: document.skills.map((s) => s.trim()).filter(Boolean),
  languages: document.languages.map(trimmed).filter(isFilled),
  projects: document.projects.map(trimmed).filter(isFilled),
  volunteering: document.volunteering.map(trimmed).filter(isFilled),
  interests: document.interests.map((s) => s.trim()).filter(Boolean),
  referees: document.referees.map(trimmed).filter(isFilled),
  links: cleanLinks(document.links),
});

/** Un mois ou une année (« 2022 », « 2022-01 ») ; vide accepté. */
export const isValidPeriod = (value: string): boolean =>
  value.trim() === "" || /^[0-9]{4}(-(0[1-9]|1[0-2]))?$/.test(value.trim());

/** UC-045 : une date de naissance « AAAA-MM-JJ » ; vide accepté. */
export const isValidBirthDate = (value: string): boolean =>
  value.trim() === "" ||
  /^(19|20)[0-9]{2}-(0[1-9]|1[0-2])-(0[1-9]|[12][0-9]|3[01])$/.test(
    value.trim(),
  );
