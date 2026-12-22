/** UC-034 : le fichier choisi ; une nouvelle clé par fichier choisi. */
export interface StartCvImportCommand {
  idempotencyKey: string;
  file: Blob;
  fileName: string;
}
