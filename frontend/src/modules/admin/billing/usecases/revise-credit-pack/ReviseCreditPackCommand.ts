export interface ReviseCreditPackCommand {
  countryCode: string;
  packId: string;
  nameFr: string;
  nameEn: string;
  credits: number;
  priceMinor: number;
  position: number;
  version: number;
}
