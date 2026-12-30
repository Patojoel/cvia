import type { CvDocument } from "./CvDocument";
import { linkKey, MAX_CV_LINKS, shownLink } from "./cvLinks";

/** UC-066 : une section du CV global où un élément du CV adapté peut remonter. */
export type AdditionSection =
  | "experiences"
  | "educations"
  | "skills"
  | "languages"
  | "projects"
  | "volunteering"
  | "interests"
  | "links";

/** UC-066 R1 : un élément du CV adapté absent du CV global, proposé avec une case à cocher. */
export interface GlobalAddition {
  key: string;
  section: AdditionSection;
  label: string;
}

/** Casse, accents et espaces ignorés, comme le backend (`TailoredCvRules.Normalize`). */
const normalize = (text: string): string =>
  text
    .normalize("NFD")
    .replace(/\p{Mn}/gu, "")
    .toLowerCase()
    .replace(/\s+/g, " ")
    .trim();

/** Une section, sans son type d'élément : ce qui manque au CV global et comment l'ajouter. */
interface SectionRule {
  section: AdditionSection;
  missing: (global: CvDocument, tailored: CvDocument) => GlobalAddition[];
  add: (
    global: CvDocument,
    tailored: CvDocument,
    chosen: ReadonlySet<string>,
  ) => CvDocument;
}

const rule = <T>(
  section: AdditionSection,
  items: (cv: CvDocument) => T[],
  identity: (item: T) => string,
  label: (item: T) => string,
  append: (cv: CvDocument, items: T[]) => CvDocument,
  /** Le nombre d'éléments que la section accepte : au-delà, rien n'est proposé. */
  max = Infinity,
): SectionRule => {
  const missingItems = (global: CvDocument, tailored: CvDocument) => {
    const known = new Set(
      items(global).map((item) => normalize(identity(item))),
    );
    const seen = new Set<string>();
    const missing = items(tailored).flatMap((item) => {
      const id = normalize(identity(item));
      if (id.replace(/\|/g, "").length === 0 || known.has(id) || seen.has(id))
        return [];
      seen.add(id);
      return [{ item, key: `${section}:${id}` }];
    });
    return missing.slice(0, Math.max(0, max - items(global).length));
  };
  return {
    section,
    missing: (global, tailored) =>
      missingItems(global, tailored).map(({ item, key }) => ({
        key,
        section,
        label: label(item),
      })),
    add: (global, tailored, chosen) => {
      const picked = missingItems(global, tailored)
        .filter(({ key }) => chosen.has(key))
        .map(({ item }) => item);
      return picked.length > 0 ? append(global, picked) : global;
    },
  };
};

const RULES: readonly SectionRule[] = [
  rule(
    "experiences",
    (cv) => cv.experiences,
    (e) => `${e.company}|${e.start}`,
    (e) => [e.title, e.company].filter(Boolean).join(", "),
    (cv, items) => ({ ...cv, experiences: [...cv.experiences, ...items] }),
  ),
  rule(
    "educations",
    (cv) => cv.educations,
    (e) => `${e.school}|${e.year}`,
    (e) => [e.degree, e.school].filter(Boolean).join(", "),
    (cv, items) => ({ ...cv, educations: [...cv.educations, ...items] }),
  ),
  rule(
    "skills",
    (cv) => cv.skills,
    (s) => s,
    (s) => s,
    (cv, items) => ({ ...cv, skills: [...cv.skills, ...items] }),
  ),
  rule(
    "languages",
    (cv) => cv.languages,
    (l) => l.name,
    (l) => [l.name, l.level].filter(Boolean).join(", "),
    (cv, items) => ({ ...cv, languages: [...cv.languages, ...items] }),
  ),
  rule(
    "projects",
    (cv) => cv.projects,
    (p) => p.name,
    (p) => p.name,
    (cv, items) => ({ ...cv, projects: [...cv.projects, ...items] }),
  ),
  rule(
    "volunteering",
    (cv) => cv.volunteering,
    (v) => `${v.role}|${v.organization}`,
    (v) => [v.role, v.organization].filter(Boolean).join(", "),
    (cv, items) => ({ ...cv, volunteering: [...cv.volunteering, ...items] }),
  ),
  rule(
    "interests",
    (cv) => cv.interests,
    (i) => i,
    (i) => i,
    (cv, items) => ({ ...cv, interests: [...cv.interests, ...items] }),
  ),
  rule(
    "links",
    (cv) => cv.links,
    (l) => linkKey(l.url),
    (l) => shownLink(l.url),
    (cv, items) => ({ ...cv, links: [...cv.links, ...items] }),
    MAX_CV_LINKS,
  ),
];

/** UC-066 R1 : ce que le CV adapté contient et que le CV global n'a pas, section par section. */
export const globalAdditions = (
  global: CvDocument,
  tailored: CvDocument,
): GlobalAddition[] => RULES.flatMap((r) => r.missing(global, tailored));

/** UC-066 R2 : le CV global avec les seuls éléments cochés, ajoutés à la fin de leur section. */
export const addToGlobal = (
  global: CvDocument,
  tailored: CvDocument,
  keys: readonly string[],
): CvDocument => {
  const chosen = new Set(keys);
  return RULES.reduce((cv, r) => r.add(cv, tailored, chosen), global);
};
