import type { Paging } from "@/shared/utils/pagination";

/** Genres d'action du journal (liste fermée du serveur, UC-073). */
export const AUDIT_ACTIONS = [
  "admin_role.granted",
  "admin_role.revoked",
  "support_view.opened",
  "credits.adjusted",
  "credit_pack.added",
  "credit_pack.revised",
  "credit_pack.featured",
  "credit_pack.put_on_sale",
  "credit_pack.withdrawn",
  "payment_method.opened",
  "payment_method.closed",
  "country.welcome_bonus_set",
  "country.default_language_set",
  "currency.usd_rate_set",
  "prompt.version_activated",
  "job_sources.imported",
  "job_posting.removed",
  "job_source.changed",
  "job_source.step",
] as const;

export type AuditAction = (typeof AUDIT_ACTIONS)[number];

export const AUDIT_FIELDS = [
  "is_admin",
  "amount",
  "reason",
  "available",
  "name_fr",
  "name_en",
  "credits",
  "price_minor",
  "position",
  "featured_pack_id",
  "is_on_sale",
  "is_open",
  "welcome_bonus_credits",
  "default_language",
  "minor_per_usd",
  "version",
  "added",
  "known",
  "withoutAddress",
  "step",
  "listUrl",
  "mode",
  "platform",
  "linkFilter",
  "requestBody",
  "robots",
  "crawlDelay",
  "terms",
  "reviewedOn",
  "reviewer",
  "note",
  "title",
] as const;

export interface AuditChange {
  field: string;
  before: string | null;
  after: string | null;
}

export interface AuditEntry {
  id: string;
  occurredAt: string;
  /** `null` : l'exploitant, hors application. */
  actorId: string | null;
  action: string;
  targetId: string;
  reason: string | null;
  changes: AuditChange[];
}

export interface AuditPage {
  entries: AuditEntry[];
  page: number;
  total: number;
}

export interface AuditFilter extends Paging {
  action: AuditAction | null;
}

export const isAuditAction = (value: string): value is AuditAction =>
  (AUDIT_ACTIONS as readonly string[]).includes(value);

/** Le filtre gardé dans l'adresse ; inconnu ou absent : toutes les actions. */
export const readActionFilter = (value: string | null): AuditAction | null =>
  value !== null && isAuditAction(value) ? value : null;

export const isAuditField = (
  value: string,
): value is (typeof AUDIT_FIELDS)[number] =>
  (AUDIT_FIELDS as readonly string[]).includes(value);

/** Qui a agi : l'admin connecté, l'exploitant ou un autre admin. */
export const actorOf = (
  actorId: string | null,
  myId: string | undefined,
): "you" | "operator" | "other" => {
  if (actorId === null) return "operator";
  return actorId === myId ? "you" : "other";
};

/** Un identifiant complet n'apporte rien : ses huit premiers caractères suffisent. */
export const shortId = (value: string): string =>
  /^[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}$/i.test(value)
    ? value.slice(0, 8)
    : value;

/** Les lignes (déjà de la plus récente à la plus ancienne) rangées par jour local. */
export function groupByDay(entries: readonly AuditEntry[]) {
  const days: { day: string; entries: AuditEntry[] }[] = [];
  for (const entry of entries) {
    const day = new Date(entry.occurredAt).toDateString();
    const last = days.at(-1);
    if (last?.day === day) last.entries.push(entry);
    else days.push({ day, entries: [entry] });
  }
  return days;
}
