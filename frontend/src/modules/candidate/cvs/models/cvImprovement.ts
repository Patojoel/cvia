import type { CvDocument } from "./CvDocument";
import type { CvSection } from "./CvSections";

/** UC-047 R1 : ce que l'IA peut améliorer. Expériences et formations n'y sont jamais (R2). */
export const IMPROVABLE_SECTIONS = [
  "headline",
  "summary",
  "skills",
  "projects",
  "volunteering",
  "interests",
] as const;

export type ImprovableSection = (typeof IMPROVABLE_SECTIONS)[number];

export const IMPROVEMENT_TONES = [
  "none",
  "shorter",
  "formal",
  "impactful",
] as const;

export type ImprovementTone = (typeof IMPROVEMENT_TONES)[number];

export const MAX_IMPROVEMENT_INSTRUCTION = 200;

/** Le résultat d'une amélioration : une ou deux propositions (la seconde est offerte, R9). */
export interface CvImprovement {
  id: string;
  sections: ImprovableSection[];
  proposals: CvDocument[];
}

/** R7 : une section, 1 crédit ; plusieurs (« tout le CV »), 2 crédits. */
export const improvementCost = (
  sections: readonly ImprovableSection[],
  onTailoredCv = false,
) => (onTailoredCv || new Set(sections).size <= 1 ? 1 : 2);

const filled = (value: string) => value.trim().length > 0;

/** R10 : une section vide ne s'améliore pas. */
export const isImprovableFilled = (
  document: CvDocument,
  section: ImprovableSection,
): boolean => {
  switch (section) {
    case "headline":
      return filled(document.identity.headline);
    case "summary":
      return filled(document.summary);
    case "skills":
      return document.skills.some(filled);
    case "projects":
      return document.projects.some((p) => filled(p.description));
    case "volunteering":
      return document.volunteering.some((v) => filled(v.description));
    case "interests":
      return document.interests.some(filled);
  }
};

/** « Tout le CV » : les sections améliorables qui ont du contenu. */
export const filledImprovableSections = (
  document: CvDocument,
): ImprovableSection[] =>
  IMPROVABLE_SECTIONS.filter((section) =>
    isImprovableFilled(document, section),
  );

/** La section améliorable portée par une section de l'éditeur (identité : le poste recherché). */
export const improvableOf = (section: CvSection): ImprovableSection | null => {
  switch (section) {
    case "identity":
      return "headline";
    case "summary":
    case "skills":
    case "projects":
    case "volunteering":
    case "interests":
      return section;
    default:
      return null;
  }
};

/** Le texte d'une section, pour comparer avant et après. */
export const sectionText = (
  document: CvDocument,
  section: ImprovableSection,
): string => {
  switch (section) {
    case "headline":
      return document.identity.headline;
    case "summary":
      return document.summary;
    case "skills":
      return document.skills.join(", ");
    case "projects":
      return document.projects
        .map((p) => `${p.name} : ${p.description}`)
        .join("\n");
    case "volunteering":
      return document.volunteering
        .map((v) => `${v.role} : ${v.description}`)
        .join("\n");
    case "interests":
      return document.interests.join(", ");
  }
};

/** Les sections que la proposition change vraiment. */
export const changedImprovements = (
  document: CvDocument,
  proposal: CvDocument,
  sections: readonly ImprovableSection[],
): ImprovableSection[] =>
  sections.filter(
    (section) =>
      sectionText(document, section) !== sectionText(proposal, section),
  );

/**
 * R5, R6 : « Garder » reprend dans le CV en cours de modification seulement
 * les sections choisies ; le reste (et ce qui a été saisi depuis) ne bouge pas.
 */
export const applyImprovement = (
  document: CvDocument,
  proposal: CvDocument,
  kept: readonly ImprovableSection[],
): CvDocument =>
  kept.reduce<CvDocument>((next, section) => {
    switch (section) {
      case "headline":
        return {
          ...next,
          identity: { ...next.identity, headline: proposal.identity.headline },
        };
      case "summary":
        return { ...next, summary: proposal.summary };
      case "skills":
        return { ...next, skills: proposal.skills };
      case "projects":
        return { ...next, projects: proposal.projects };
      case "volunteering":
        return { ...next, volunteering: proposal.volunteering };
      case "interests":
        return { ...next, interests: proposal.interests };
    }
  }, document);

/** Le solde suffit-il ? Inconnu : on laisse le serveur répondre. */
export const canAffordImprovement = (
  balance: number | undefined,
  sections: readonly ImprovableSection[],
  onTailoredCv = false,
) =>
  balance === undefined || balance >= improvementCost(sections, onTailoredCv);

/**
 * La tuile « Améliorer » de l'écran du CV : toutes les sections remplies et
 * leur prix ; rien si aucune ne l'est.
 */
export const improvementOffer = (
  document: CvDocument,
): { sections: ImprovableSection[]; credits: number } | null => {
  const sections = filledImprovableSections(document);
  return sections.length === 0
    ? null
    : { sections, credits: improvementCost(sections) };
};

/** Ce que la feuille améliore : une section, ou tout le CV. */
export const improvementSubject = (
  sections: readonly ImprovableSection[],
): ImprovableSection | "wholeCv" =>
  sections.length === 1 && sections[0] ? sections[0] : "wholeCv";

export type ImprovementPhase =
  "closed" | "configure" | "waiting" | "failed" | "result";

/** L'étape de la feuille : réglage, attente de la tâche, échec, ou résultat. */
export const improvementPhase = (state: {
  opened: boolean;
  requested: boolean;
  failed: boolean;
  hasProposal: boolean;
}): ImprovementPhase => {
  if (!state.opened) return "closed";
  if (!state.requested) return "configure";
  if (state.failed) return "failed";
  return state.hasProposal ? "result" : "waiting";
};

/** Une section changée par la proposition : avant, après, gardée ou non. */
export interface ImprovementRow {
  section: ImprovableSection;
  before: string;
  after: string;
  kept: boolean;
}

/** R6 : chaque section changée, gardée par défaut sauf celles écartées. */
export const improvementRows = (
  document: CvDocument,
  proposal: CvDocument,
  sections: readonly ImprovableSection[],
  dropped: readonly ImprovableSection[],
): ImprovementRow[] =>
  changedImprovements(document, proposal, sections).map((section) => ({
    section,
    before: sectionText(document, section),
    after: sectionText(proposal, section),
    kept: !dropped.includes(section),
  }));

/** Écarter une section gardée, ou la reprendre. */
export const toggleSection = (
  dropped: readonly ImprovableSection[],
  section: ImprovableSection,
): ImprovableSection[] =>
  dropped.includes(section)
    ? dropped.filter((s) => s !== section)
    : [...dropped, section];

/**
 * UC-047 : ce qui a échoué. La tâche (crédits rendus, une nouvelle demande) ou
 * seulement la lecture de son résultat (à relire, sans repayer).
 */
export const improvementFailure = (
  jobStatus: "pending" | "succeeded" | "failed" | undefined,
  isReadFailed: boolean,
): "job" | "read" | null =>
  jobStatus === "failed" ? "job" : isReadFailed ? "read" : null;
