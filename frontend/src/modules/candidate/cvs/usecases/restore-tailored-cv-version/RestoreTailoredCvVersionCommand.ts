/** UC-065 : revenir à une version d'un CV adapté. */
export interface RestoreTailoredCvVersionCommand {
  tailoredCvId: string;
  versionId: string;
}
