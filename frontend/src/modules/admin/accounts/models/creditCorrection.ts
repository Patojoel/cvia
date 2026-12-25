import type { CorrectionReason, SupportAccount } from "./SupportAccount";

/** Bornes de la fiche UC-076 (R2, R4). */
export const CORRECTION_MIN = 1;
export const CORRECTION_MAX = 100;
export const COMMENT_MIN = 10;
export const COMMENT_MAX = 500;

export interface CorrectionDraft {
  direction: "add" | "remove";
  amount: string;
  reason: CorrectionReason | "";
  comment: string;
  /** Id du paiement ou de la tâche corrigée ; vide tant que rien n'est choisi. */
  sourceId: string;
}

export const EMPTY_CORRECTION: CorrectionDraft = {
  direction: "add",
  amount: "",
  reason: "",
  comment: "",
  sourceId: "",
};

export type SourceKind = "payment" | "task";

/** Ce que le motif oblige à choisir dans la fiche, ou `null`. */
export function sourceKindOf(
  reason: CorrectionDraft["reason"],
): SourceKind | null {
  if (reason === "uncredited_payment") return "payment";
  return reason === "task_refund" ? "task" : null;
}

/** Un autre motif vise autre chose : le choix précédent est oublié. */
export function editCorrection(
  draft: CorrectionDraft,
  change: Partial<CorrectionDraft>,
): CorrectionDraft {
  const next = { ...draft, ...change };
  return next.reason === draft.reason ? next : { ...next, sourceId: "" };
}

/** Un 409 sur un motif à source : ce paiement ou cette tâche l'a déjà été. */
export function correctionRefusal(
  error: { status?: number; code?: string },
  reason: CorrectionDraft["reason"],
): "paymentCorrected" | "taskCorrected" | null {
  const kind = sourceKindOf(reason);
  const otherConflict =
    error.code === "CONCURRENCY_CONFLICT" ||
    error.code === "IDEMPOTENCY_KEY_REUSED";
  if (!kind || error.status !== 409 || otherConflict) return null;
  return kind === "payment" ? "paymentCorrected" : "taskCorrected";
}

export type AmountIssue = "range" | "balance";
export type CommentIssue = "length" | "personalData";

export interface CorrectionIssues {
  amount?: AmountIssue;
  reason?: "required";
  comment?: CommentIssue;
  source?: "required";
}

/**
 * Comme le serveur : une adresse, ou huit chiffres sans lettre entre eux,
 * ressemblent à une personne.
 */
const PERSONAL_DATA = /[@\uFF20]|\p{Nd}(?:[^\p{L}\p{Nd}]*\p{Nd}){7}/u;

/** Le montant signé, ou `null` s'il n'est pas un entier de 1 à 100. */
export function signedAmount(draft: CorrectionDraft): number | null {
  const text = draft.amount.trim();
  if (!/^\d+$/.test(text)) return null;
  const value = Number(text);
  if (value < CORRECTION_MIN || value > CORRECTION_MAX) return null;
  return draft.direction === "add" ? value : -value;
}

/** Le solde après la correction, ou `null` si le montant n'est pas lisible. */
export function balanceAfter(
  draft: CorrectionDraft,
  available: number,
): number | null {
  const amount = signedAmount(draft);
  return amount === null ? null : available + amount;
}

export function correctionIssues(
  draft: CorrectionDraft,
  available: number,
): CorrectionIssues {
  const issues: CorrectionIssues = {};
  const after = balanceAfter(draft, available);
  if (after === null) issues.amount = "range";
  else if (after < 0) issues.amount = "balance";

  if (!draft.reason) issues.reason = "required";
  if (sourceKindOf(draft.reason) && !draft.sourceId) issues.source = "required";

  const comment = draft.comment.trim();
  // Les espaces ne comptent pas dans le minimum : dix espaces ne disent rien.
  const written = comment.replace(/\s/g, "").length;
  if (written < COMMENT_MIN || comment.length > COMMENT_MAX)
    issues.comment = "length";
  else if (PERSONAL_DATA.test(comment)) issues.comment = "personalData";

  return issues;
}

/** UC-076 R6, R7 : pourquoi ce compte ne peut pas être corrigé, ou `null`. */
export function correctionBlocker(
  sheet: SupportAccount,
  userId: string,
  adminId: string | undefined,
): "ownAccount" | "deletion" | null {
  if (adminId && adminId.toLowerCase() === userId.toLowerCase())
    return "ownAccount";
  return sheet.account.deletionRequestedAt ? "deletion" : null;
}
