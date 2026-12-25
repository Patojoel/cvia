export interface AddCreditPackCommand {
  countryCode: string;
  /** UUID v7 généré à l'ouverture du formulaire : un renvoi ne crée pas deux packs. */
  id: string;
  nameFr: string;
  nameEn: string;
  credits: number;
  priceMinor: number;
  version: number;
}
