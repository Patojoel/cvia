import { ChevronRightIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { Button } from "@/components/ui/button";
import { QueryError } from "@/components/ui/query-error";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { useRecentSearches } from "./useRecentSearches";

/** Rien tant qu'aucune recherche n'existe. */
export function RecentSearchesView() {
  const { formatMessage } = useI18n();
  const recent = useRecentSearches();

  if (recent.isError)
    return (
      <QueryError
        error={recent.error}
        onRetry={recent.retry}
        isRetrying={recent.isRetrying}
      />
    );
  if (recent.rows.length === 0) return null;

  return (
    <section aria-labelledby="recent-searches" className="surface px-3 py-1">
      <h2 id="recent-searches" className="pt-2 text-base font-semibold">
        {formatMessage({ id: "jobSearches.recent.heading" })}
      </h2>
      <ul>
        {recent.rows.map((row) => (
          <li key={row.id} className="not-last:border-b">
            <Link
              to={row.href}
              className="flex min-h-13 items-center gap-3 py-2"
            >
              <span className="flex min-w-0 flex-1 flex-col">
                <span className="truncate text-[0.9375rem] font-medium">
                  {row.title}
                </span>
                <span className="text-[0.8125rem] text-muted-foreground">
                  {row.detail}
                </span>
              </span>
              <ChevronRightIcon
                className="size-5 shrink-0 text-muted-foreground"
                aria-hidden="true"
              />
            </Link>
          </li>
        ))}
      </ul>
      {recent.hiddenCount > 0 && (
        <Button
          variant="ghost"
          className="w-full text-primary"
          onClick={recent.showAll}
        >
          {formatMessage({
            id: "jobSearches.recent.more",
            values: { count: recent.hiddenCount },
          })}
        </Button>
      )}
    </section>
  );
}
