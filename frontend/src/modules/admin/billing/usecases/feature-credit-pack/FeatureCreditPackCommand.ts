export interface FeatureCreditPackCommand {
  countryCode: string;
  /** `null` : aucun pack mis en avant. */
  packId: string | null;
  version: number;
}
