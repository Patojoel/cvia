/** UC-074 : un numéro complet, un e-mail complet ou un identifiant, jamais une partie. */
export type AccountQuery =
  | { kind: "phone"; phoneNumber: string; countryCode: string | null }
  | { kind: "email"; email: string }
  | { kind: "id"; userId: string };

export type AccountQueryIssue =
  "empty" | "phoneIncomplete" | "emailIncomplete" | "countryMissing";

const UUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;
const EMAIL = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
/** Plus court que tout numéro complet : « 699 » est refusé avant l'envoi (R1). */
const MIN_PHONE_DIGITS = 8;

/** Reconnaît ce que l'admin a saisi ; le serveur reste juge du numéro. */
export function parseAccountQuery(
  text: string,
  countryCode: string | null,
): { query: AccountQuery } | { issue: AccountQueryIssue } {
  const value = text.trim();
  if (!value) return { issue: "empty" };
  if (UUID.test(value)) return { query: { kind: "id", userId: value } };
  if (value.includes("@"))
    return EMAIL.test(value)
      ? { query: { kind: "email", email: value } }
      : { issue: "emailIncomplete" };

  const compact = value.replace(/[\s.\-()]/g, "");
  if (!/^\+?\d+$/.test(compact) || compact.length < MIN_PHONE_DIGITS)
    return { issue: "phoneIncomplete" };

  const international = compact.startsWith("+");
  if (!international && !countryCode) return { issue: "countryMissing" };
  return {
    query: {
      kind: "phone",
      phoneNumber: compact,
      countryCode: international ? null : countryCode,
    },
  };
}
