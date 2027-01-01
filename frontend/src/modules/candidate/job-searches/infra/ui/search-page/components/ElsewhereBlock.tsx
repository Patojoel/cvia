import { GlobeIcon } from "lucide-react";

import { ActionError } from "@/components/feedback/ActionError";
import { MascotFace } from "@/components/mascot";
import { Button } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { TopUpAction } from "@/modules/candidate/credits/infra/ui/top-up/TopUpAction";

import { MaxPrice } from "../../components/MaxPrice";
import type { SearchPageBehavior } from "../useSearchPage";

/** UC-121 R8 : ce que « ailleurs » a donné, puis ce qu'on peut encore y chercher. */
export function ElsewhereBlock({
  elsewhere,
}: {
  elsewhere: SearchPageBehavior["elsewhere"];
}) {
  const { formatMessage } = useI18n();
  const { state, offer, result } = elsewhere;

  if (state === "running")
    return (
      <section
        role="status"
        className="surface flex items-center gap-3 p-3 md:p-4"
      >
        <MascotFace />
        <span className="flex min-w-0 flex-1 flex-col">
          <span className="font-semibold">
            {formatMessage({ id: "jobSearches.elsewhere.running" })}
          </span>
          <span className="text-sm text-muted-foreground">
            {formatMessage({ id: "jobSearches.elsewhere.runningHint" })}
          </span>
        </span>
      </section>
    );

  return (
    <>
      {state !== "none" && (
        <p role="status" className="surface p-3 text-sm font-medium md:p-4">
          {formatMessage({
            id:
              state === "failed"
                ? "jobSearches.elsewhere.failed"
                : result.found > 0
                  ? "jobSearches.elsewhere.found"
                  : "jobSearches.elsewhere.nothing",
            values: result,
          })}
        </p>
      )}
      {offer && (
        <section className="surface flex flex-col items-start gap-2 p-3 md:p-4">
          <h2 className="text-base leading-tight font-semibold">
            {formatMessage({
              id: "jobSearches.elsewhere.title",
              values: { total: offer.total },
            })}
          </h2>
          <p id="elsewhere-hint" className="text-sm text-muted-foreground">
            {formatMessage({
              id: "jobSearches.elsewhere.body",
              values: { count: offer.count },
            })}
          </p>
          {offer.missing > 0 ? (
            <>
              <p className="text-sm">
                {formatMessage({
                  id: "jobSearches.form.missing",
                  values: { count: offer.missing },
                })}
              </p>
              <TopUpAction className="w-full md:w-auto" />
            </>
          ) : (
            <Button
              size="lg"
              variant="secondary"
              className="w-full md:w-auto md:px-8"
              aria-describedby="elsewhere-hint"
              pendingLabel={
                elsewhere.isSending &&
                formatMessage({ id: "loading.jobSearchSend" })
              }
              onClick={elsewhere.ask}
            >
              <GlobeIcon aria-hidden="true" />
              {formatMessage({ id: "jobSearches.form.elsewhere" })}
              <MaxPrice cost={offer.cost} />
            </Button>
          )}
        </section>
      )}
      <ActionError
        message={elsewhere.errorMessage}
        onRetry={elsewhere.retry}
        isRetrying={elsewhere.isSending}
      />
    </>
  );
}
