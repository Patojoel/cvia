import type { LetterTone } from "../../models/CoverLetter";

/** UC-062 : la lettre d'un CV adapté prêt, dans un ton ; une nouvelle clé par demande. */
export interface RequestCoverLetterCommand {
  tailoredCvId: string;
  tone: LetterTone;
  idempotencyKey: string;
}
