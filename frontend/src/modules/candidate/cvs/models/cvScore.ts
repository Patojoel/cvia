import type { CvDocument } from "./CvDocument";
import type { CvSection } from "./CvSections";
import {
  improvementCost,
  isImprovableFilled,
  tipSection,
  type ImprovableSection,
} from "./cvImprovement";
import type { ScoreTip } from "./GlobalCv";

/** UC-035 : le score d'un CV complet. */
export const MAX_SCORE = 100;

export interface CvScore {
  value: number;
  tips: ScoreTip[];
}

/** Les conseils s'affichent tant que le CV n'a pas le score maximal. */
export const needsAdvice = (score: CvScore): boolean =>
  score.value < MAX_SCORE && score.tips.length > 0;

/** La section de l'éditeur où suivre un conseil ; `null` pour un conseil général. */
export const tipEditorSection = (tip: ScoreTip): CvSection | null => {
  switch (tip) {
    case "COMPLETE_IDENTITY":
      return "identity";
    case "ADD_SUMMARY":
    case "LENGTHEN_SUMMARY":
      return "summary";
    case "ADD_EXPERIENCE":
    case "DETAIL_MISSIONS":
    case "QUANTIFY_ACHIEVEMENT":
      return "experiences";
    case "ADD_EDUCATION":
      return "educations";
    case "ADD_SKILLS":
      return "skills";
    case "ADD_LANGUAGE_LEVEL":
      return "languages";
    case "ADD_PROJECT":
      return "projects";
    default:
      return null;
  }
};

/** Un conseil, et ce qu'on peut faire pour le suivre. */
export interface TipAdvice {
  tip: ScoreTip;
  /** Ouvrir l'éditeur sur cette section (gratuit). */
  editSection: CvSection | null;
  /** Laisser l'IA réécrire cette section (UC-047), si elle a déjà du texte. */
  improve: { section: ImprovableSection; credits: number } | null;
}

export const scoreAdvice = (
  score: CvScore,
  document: CvDocument,
): TipAdvice[] =>
  score.tips.map((tip) => {
    const section = tipSection(tip);
    return {
      tip,
      editSection: tipEditorSection(tip),
      improve:
        section && isImprovableFilled(document, section)
          ? { section, credits: improvementCost([section]) }
          : null,
    };
  });
