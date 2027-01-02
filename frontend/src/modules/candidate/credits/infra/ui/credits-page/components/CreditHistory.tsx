import { Busy } from "@/components/feedback/Busy";
import { BlockLoader } from "@/components/feedback/Loaders";
import { ListGroup } from "@/components/ui/list-group";
import { QueryError } from "@/components/ui/query-error";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { EntryRow } from "./EntryRow";
import { useCreditHistory } from "./useCreditHistory";

/** Les achats, les dépenses et les crédits rendus. */
export function CreditHistory() {
  const { formatMessage } = useI18n();
  const history = useCreditHistory();

  if (history.isInitialLoading)
    return (
      <BlockLoader label={formatMessage({ id: "loading.creditHistory" })} />
    );
  if (history.isError)
    return (
      <QueryError
        error={history.error}
        onRetry={history.retry}
        isRetrying={history.isRetrying}
      />
    );

  return (
    <Busy busy={history.isRefetching}>
      <ListGroup
        title={formatMessage({ id: "pages.credits.historyTitle" })}
        pagination={history.pagination}
      >
        {history.entries.length === 0 ? (
          <li className="p-3 text-sm text-muted-foreground">
            {formatMessage({ id: "pages.credits.historyEmpty" })}
          </li>
        ) : (
          history.entries.map((entry) => (
            <EntryRow key={entry.id} entry={entry} />
          ))
        )}
      </ListGroup>
    </Busy>
  );
}
