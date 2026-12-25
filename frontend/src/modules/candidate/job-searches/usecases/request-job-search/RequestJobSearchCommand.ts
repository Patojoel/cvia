import type { JobSearchLanguage } from "../../models/JobSearch";

/** UC-096 : chercher des offres. L'id de la recherche vient du front (UUID v7). */
export interface RequestJobSearchCommand {
  searchId: string;
  /** La même clé renvoyée ne débite qu'une fois. */
  idempotencyKey: string;
  job: string;
  /** Vide : tout le pays. */
  town: string;
  language: JobSearchLanguage;
  tailoredCvId: string | null;
}
