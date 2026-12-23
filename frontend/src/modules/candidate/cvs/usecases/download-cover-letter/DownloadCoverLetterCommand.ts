/** UC-062 R6 : la lettre en PDF ou en Word, gratuite. */
export interface DownloadCoverLetterCommand {
  tailoredCvId: string;
  kind: "pdf" | "docx";
}
