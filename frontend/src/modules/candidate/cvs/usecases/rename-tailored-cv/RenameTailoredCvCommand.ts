/** UC-061 R2 : le nouveau titre et la version lue. */
export interface RenameTailoredCvCommand {
  tailoredCvId: string;
  version: number;
  title: string;
}
