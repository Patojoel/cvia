import type { ReactNode } from "react";

import { PageLoader } from "@/components/feedback/Loaders";
import { QueryError } from "@/components/ui/query-error";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type { Portfolio } from "../../../models/Portfolio";
import type { MySiteBehavior } from "../useMySite";

/** Le premier chargement et l'erreur, communs aux écrans du site. */
export function MySiteState({
  mine,
  children,
}: {
  mine: MySiteBehavior;
  children: (portfolio: Portfolio) => ReactNode;
}) {
  const { formatMessage } = useI18n();
  if (mine.isLoading)
    return <PageLoader label={formatMessage({ id: "loading.portfolio" })} />;
  if (mine.isError || !mine.portfolio)
    return (
      <QueryError
        error={mine.error}
        onRetry={mine.retry}
        isRetrying={mine.isFetching}
      />
    );
  return children(mine.portfolio);
}
