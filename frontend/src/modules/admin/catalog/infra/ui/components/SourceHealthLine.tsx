import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import type { SourceHealth } from "../../../models/JobCatalog";

/** UC-122 R2 : ce que donne un site déjà lu, en une ligne ; jamais lu, rien. */
export function SourceHealthLine({
  source,
  className,
}: {
  source: SourceHealth;
  className?: string;
}) {
  const { formatMessage, formatDate } = useI18n();
  if (!source.lastReadOn && !source.failedNights) return null;

  return (
    <span className={cn("text-xs text-muted-foreground", className)}>
      {formatMessage({
        id: "admin.source.openPostings",
        values: { count: source.openPostings },
      })}{" "}
      {source.lastReadOn &&
        formatMessage({
          id: "admin.source.lastRead",
          values: {
            date: formatDate(source.lastReadOn, { dateStyle: "medium" }),
          },
        })}
      {source.failedNights > 0 && (
        <span className="block font-medium text-destructive">
          {formatMessage({
            id: "admin.source.failedNights",
            values: { count: source.failedNights },
          })}
          {source.problem &&
            ` ${formatMessage({ id: `admin.source.problem.${source.problem}` })}`}
        </span>
      )}
    </span>
  );
}
