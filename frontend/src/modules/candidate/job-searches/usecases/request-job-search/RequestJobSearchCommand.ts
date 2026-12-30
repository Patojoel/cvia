import type { JobSearchLanguage } from "../../models/JobSearch";

/** UC-096 : chercher des offres. L'id de la recherche vient du front (UUID v7). */
export interface RequestJobSearchCommand {
  searchId: string;
  /** La même clé renvoyée ne débite qu'une fois. */
  idempotencyKey: string;
  job: string;
  /** Vide : partout dans le monde, à distance seulement. */
  countryCode: string;
  /** Vide : tout le pays. */
  town: string;
  /** UC-112 R1 : 10 ou 20. */
  offers: number;
  isRemote: boolean;
  /** Les deux ou aucun ; sans dates, les 30 derniers jours. */
  from: string | null;
  to: string | null;
  language: JobSearchLanguage;
  tailoredCvId: string | null;
}
