/** UC-062 R7 : le texte retouché à la main et la version lue. */
export interface EditCoverLetterCommand {
  tailoredCvId: string;
  version: number;
  body: string;
}
