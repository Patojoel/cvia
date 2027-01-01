export interface ImportJobSourcesCommand {
  countryCode: string;
  file: Blob;
  fileName: string;
  /** Le fichier ne dit pas son pays : l'admin confirme que c'est le bon. */
  isCountryConfirmed: boolean;
}
