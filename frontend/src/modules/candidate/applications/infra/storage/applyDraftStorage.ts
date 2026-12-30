import type { ApplyDraft } from "../../models/applyFlow";

type Store = Pick<Storage, "getItem" | "setItem" | "removeItem">;

/** Le temps de l'onglet : le message et le destinataire ne restent pas sur l'appareil. */
const tabStorage = () => globalThis.sessionStorage;

const PREFIX = "cv-ia:apply:";

export const applyDraftKey = (
  offerId: string,
  tailoredCvId: string | null,
): string => `${PREFIX}${offerId}:${tailoredCvId ?? "global"}`;

const isDraft = (value: unknown): value is ApplyDraft => {
  const draft = value as Partial<ApplyDraft> | null;
  return (
    typeof draft?.applicationId === "string" &&
    typeof draft.sendId === "string" &&
    typeof draft.confirmed === "number" &&
    typeof draft.edits === "object" &&
    draft.edits !== null &&
    typeof draft.isJoined === "boolean"
  );
};

export const readApplyDraft = (
  key: string,
  storage?: Store,
): ApplyDraft | null => {
  try {
    const raw = (storage ?? tabStorage()).getItem(key);
    const value: unknown = raw ? JSON.parse(raw) : null;
    return isDraft(value) ? value : null;
  } catch {
    return null;
  }
};

export const writeApplyDraft = (
  key: string,
  draft: ApplyDraft,
  storage?: Store,
): void => {
  try {
    (storage ?? tabStorage()).setItem(key, JSON.stringify(draft));
  } catch {
    // Stockage refusé (navigation privée) : le parcours continue, sans reprise.
  }
};

export const clearApplyDraft = (key: string, storage?: Store): void => {
  try {
    (storage ?? tabStorage()).removeItem(key);
  } catch {
    // Rien à effacer si le stockage est refusé.
  }
};

/** À la déconnexion : aucun destinataire ni message ne reste pour le compte suivant. */
export const clearAllApplyDrafts = (
  storage?: Pick<Storage, "length" | "key" | "removeItem">,
): void => {
  try {
    const store = storage ?? tabStorage();
    // Les clés d'abord : effacer pendant le parcours décale les rangs.
    Array.from({ length: store.length }, (_, index) => store.key(index))
      .filter((key): key is string => !!key?.startsWith(PREFIX))
      .forEach((key) => store.removeItem(key));
  } catch {
    // Stockage refusé : rien n'y a été écrit.
  }
};
