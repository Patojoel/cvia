import type { JobSearch } from "../../models/JobSearch";

export interface RequestJobSearchResponse {
  /** UC-121 R5 : prise dans notre base, elle porte déjà ses offres. */
  search: JobSearch;
  /** UC-096 R10 : la même recherche de moins de 24 heures, rouverte sans crédit. */
  isReused: boolean;
}
