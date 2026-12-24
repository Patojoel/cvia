/** UC-091 R4 : la note, avec la version lue (conflit si elle a changé). */
export interface WriteApplicationNoteCommand {
  applicationId: string;
  version: number;
  note: string;
}
