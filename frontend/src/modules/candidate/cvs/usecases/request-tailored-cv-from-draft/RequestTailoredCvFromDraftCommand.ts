/** UC-063 : sans CV global, les réponses du brouillon deviennent le CV global, puis le CV adapté. */
export interface RequestTailoredCvFromDraftCommand {
  tailoredCvId: string;
  offerId: string;
  language: "fr" | "en";
  idempotencyKey: string;
}
