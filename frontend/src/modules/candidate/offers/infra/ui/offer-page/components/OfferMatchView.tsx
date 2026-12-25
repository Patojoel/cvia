import { FilePlusIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { BlockLoader } from "@/components/feedback/Loaders";
import { Busy } from "@/components/feedback/Busy";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button, buttonVariants } from "@/components/ui/button";
import { PillList } from "@/components/ui/pill";
import { Progress } from "@/components/ui/progress";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { scoreTone } from "../../../../../cvs/models/TailoredCv";
import { useOfferMatch } from "./useOfferMatch";

/** UC-054 : le score de correspondance, gratuit, avec ce qui est présent et ce qui manque. */
export function OfferMatchView({ offerId }: { offerId: string }) {
  const { formatMessage } = useI18n();
  const view = useOfferMatch(offerId);

  if (view.isLoading)
    return <BlockLoader label={formatMessage({ id: "loading.match" })} />;

  if (view.noGlobalCv)
    return (
      <Alert className="surface border-0 p-3">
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
      <Alert variant="destructive" className="surface border-0 p-3">
        <AlertDescription className="flex flex-col gap-3">
          {view.errorMessage}
          <Button
            variant="outline"
            onClick={view.retry}
            pendingLabel={
              view.isRetrying && formatMessage({ id: "loading.retry" })
            }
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
      className="surface flex flex-col gap-2.5 p-3 md:p-4"
    >
      <div className="flex items-center justify-between gap-3">
        <h2 className="text-[0.9375rem] font-medium">
          {formatMessage({ id: "offers.match.title" })}
        </h2>
        <p className="shrink-0 text-2xl font-semibold whitespace-nowrap tabular-nums">
          {formatMessage({
            id: "offers.match.score",
            values: { score: match.score },
          })}
        </p>
      </div>
      <Progress
        value={match.score}
        tone={scoreTone(match.score)}
        aria-label={formatMessage({ id: "offers.match.title" })}
      />
      <p className="text-[0.8125rem] text-muted-foreground">
        {formatMessage({ id: `offers.match.level.${view.level ?? "low"}` })}
      </p>

      {match.present.length > 0 && (
        <div className="flex flex-col gap-1.5">
          <h3 className="text-[0.8125rem] font-semibold">
            {formatMessage({ id: "offers.match.present" })}
          </h3>
          <PillList items={match.present} tone="success" />
        </div>
      )}
      {match.missing.length > 0 && (
        <div className="flex flex-col gap-1.5">
          <h3 className="text-[0.8125rem] font-semibold">
            {formatMessage({ id: "offers.match.missing" })}
          </h3>
          <PillList items={match.missing} />
          <p className="text-xs text-muted-foreground">
            {formatMessage({ id: "offers.match.missingHint" })}
          </p>
        </div>
      )}
    </Busy>
  );
}
