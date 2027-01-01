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
  /** Un nombre proposé par le compte (UC-121 R3) ; on ne paie que ce qui est donné. */
  offers: number;
  /** UC-121 R8 : notre base n'a rien, on cherche ailleurs. */
  isElsewhere: boolean;
  isRemote: boolean;
  /** Les deux ou aucun ; sans dates, les 30 derniers jours. */
  from: string | null;
  to: string | null;
  language: JobSearchLanguage;
  tailoredCvId: string | null;
}
