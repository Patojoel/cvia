import { useI18n } from "@/lib/i18n/hooks/useI18n";

import {
  actorOf,
  isAuditAction,
  isAuditField,
  type AuditEntry,
} from "../../../models/AuditEntry";

/** Une ligne du journal : quoi, sur quoi, avant et après, par qui, à quelle heure. */
export function AuditRow({
  entry,
  myId,
}: {
  entry: AuditEntry;
  myId: string | undefined;
}) {
  const { formatMessage, formatDate } = useI18n();
  const actor = actorOf(entry.actorId, myId);
  const emptyValue = formatMessage({ id: "admin.journal.noValue" });
  // Un identifiant complet n'apporte rien : ses huit premiers caractères suffisent.
  const short = (value: string) => {
    if (value === "true") return formatMessage({ id: "admin.journal.yes" });
    if (value === "false") return formatMessage({ id: "admin.journal.no" });
    return value.length === 36 ? value.slice(0, 8) : value;
  };

  return (
    <li className="flex flex-col gap-0.5 px-3 py-2 not-last:border-b">
      <span className="text-sm font-medium">
        {isAuditAction(entry.action)
          ? formatMessage({ id: `admin.action.${entry.action}` })
          : entry.action}
      </span>
      <span className="text-xs break-words">
        {formatMessage({
          id: "admin.journal.target",
          values: { target: short(entry.targetId) },
        })}
      </span>
      {entry.changes.map((change) => (
        <span key={change.field} className="text-xs break-words">
          {formatMessage({
            id:
              change.before === null
                ? "admin.journal.set"
                : "admin.journal.changed",
            values: {
              field: isAuditField(change.field)
                ? formatMessage({ id: `admin.field.${change.field}` })
                : change.field,
              before: short(change.before ?? emptyValue),
              after: short(change.after ?? emptyValue),
            },
          })}
        </span>
      ))}
      {entry.reason && (
        <span className="text-xs break-words text-muted-foreground">
          {entry.reason}
        </span>
      )}
      <span className="text-xs text-muted-foreground">
        {formatMessage({
          id: `admin.journal.by.${actor}`,
          values: {
            id: entry.actorId ? short(entry.actorId) : "",
            time: formatDate(entry.occurredAt, {
              hour: "2-digit",
              minute: "2-digit",
            }),
          },
        })}
      </span>
    </li>
  );
}
