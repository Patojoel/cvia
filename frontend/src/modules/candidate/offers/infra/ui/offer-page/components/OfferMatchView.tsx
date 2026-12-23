import { CheckIcon, FilePlusIcon, XIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { Busy } from "@/components/feedback/Busy";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button, buttonVariants } from "@/components/ui/button";
import { Progress } from "@/components/ui/progress";
import { Skeleton } from "@/components/ui/skeleton";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { useOfferMatch } from "./useOfferMatch";

/** UC-054 : le score de correspondance, gratuit, avec ce qui est présent et ce qui manque. */
export function OfferMatchView({ offerId }: { offerId: string }) {
  const { formatMessage } = useI18n();
  const view = useOfferMatch(offerId);

  if (view.isLoading) return <Skeleton className="h-32 w-full rounded-xl" />;

  if (view.noGlobalCv)
    return (
      <Alert>
        <AlertDescription className="flex flex-col gap-3">
          {formatMessage({ id: "offers.match.noGlobalCv" })}
          <Link
            to={view.globalCvHref}
            className={buttonVariants({ variant: "outline" })}
          >
            <FilePlusIcon aria-hidden="true" />
            {formatMessage({ id: "offers.match.createGlobalCv" })}
          </Link>
        </AlertDescription>
      </Alert>
    );

  if (view.isError || !view.match)
    return (
      <Alert variant="destructive">
        <AlertDescription className="flex flex-col gap-3">
          {view.errorMessage}
          <Button
            variant="outline"
            onClick={view.retry}
            disabled={view.isRetrying}
          >
            {formatMessage({ id: "common.retry" })}
          </Button>
        </AlertDescription>
      </Alert>
    );

  const { match } = view;
  return (
    <Busy
      busy={view.isBusy}
      className="flex flex-col gap-3 rounded-xl border bg-card px-4 py-4"
    >
      <div className="flex items-baseline justify-between">
        <h2 className="text-base font-medium">
          {formatMessage({ id: "offers.match.title" })}
        </h2>
        <p className="text-2xl font-semibold tabular-nums">
          {formatMessage({
            id: "offers.match.score",
            values: { score: match.score },
          })}
        </p>
      </div>
      <Progress
        value={match.score}
        aria-label={formatMessage({ id: "offers.match.title" })}
      />
      <p className="text-sm text-muted-foreground">
        {formatMessage({ id: `offers.match.level.${view.level ?? "low"}` })}
      </p>

      {match.present.length > 0 && (
        <div className="flex flex-col gap-1">
          <h3 className="text-sm font-medium">
            {formatMessage({ id: "offers.match.present" })}
          </h3>
          <ul className="flex flex-wrap gap-2">
            {match.present.map((skill) => (
              <li
                key={skill}
                className="inline-flex items-center gap-1 rounded-full border px-3 py-1 text-sm"
              >
                <CheckIcon className="size-4 text-primary" aria-hidden="true" />
                {skill}
              </li>
            ))}
          </ul>
        </div>
      )}
      {match.missing.length > 0 && (
        <div className="flex flex-col gap-1">
          <h3 className="text-sm font-medium">
            {formatMessage({ id: "offers.match.missing" })}
          </h3>
          <ul className="flex flex-wrap gap-2">
            {match.missing.map((skill) => (
              <li
                key={skill}
                className="inline-flex items-center gap-1 rounded-full border border-dashed px-3 py-1 text-sm"
              >
                <XIcon
                  className="size-4 text-muted-foreground"
                  aria-hidden="true"
                />
                {skill}
              </li>
            ))}
          </ul>
          <p className="text-xs text-muted-foreground">
            {formatMessage({ id: "offers.match.missingHint" })}
          </p>
        </div>
      )}
    </Busy>
  );
}
