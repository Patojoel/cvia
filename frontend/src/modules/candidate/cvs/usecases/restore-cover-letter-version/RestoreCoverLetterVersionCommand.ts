/** UC-062 R8 : revenir à une version de la lettre. */
export interface RestoreCoverLetterVersionCommand {
  tailoredCvId: string;
  versionId: string;
}
