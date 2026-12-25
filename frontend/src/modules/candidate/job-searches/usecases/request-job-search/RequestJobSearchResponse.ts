export interface RequestJobSearchResponse {
  searchId: string;
  /** R10 : la même recherche de moins de 24 heures, rouverte sans crédit. */
  isReused: boolean;
  credits: number;
}
