import type {
  ImprovableSection,
  ImprovementTone,
} from "../../models/cvImprovement";

/** UC-047 : 1 crédit pour une section, 2 pour plusieurs ; la clé est gardée pour les renvois. */
export interface RequestCvImprovementCommand {
  sections: ImprovableSection[];
  tone: ImprovementTone;
  instruction: string;
  language: "fr" | "en";
  idempotencyKey: string;
  /** UC-064 R2 : la consigne porte sur ce CV adapté (1 crédit, quelle que soit la portée). */
  tailoredCvId?: string;
}
