import type { ReactNode } from "react";

import { ActionError } from "@/components/feedback/ActionError";
import { MascotFace } from "@/components/mascot";
import { Button } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { AlertEntryCard } from "@/modules/candidate/alerts/infra/ui/alert-entry/AlertEntryCard";

import type { SearchFormPageBehavior } from "../useSearchFormPage";
import { OffersChoice } from "./OffersChoice";

/** Au-delà, la liste des pays ouverts se cherche dans le choix du pays. */
const SHOWN_COUNTRIES = 4;

/** UC-121 R1, R4, R9, R10 : ce qui attend le candidat, dit gratuitement. */
export function ReadyOffers({ page }: { page: SearchFormPageBehavior }) {
  const { formatMessage } = useI18n();
  const { ready, names } = page;

  if (!ready.hasJob) return null;

  if (ready.errorMessage)
    return (
      <ActionError
        message={ready.errorMessage}
        onRetry={ready.retry}
        isRetrying={ready.isRetrying}
      />
    );

  return (
    <div aria-live="polite" className="flex flex-col gap-3">
      {ready.isCounting && (
        <p className="surface flex min-h-20 items-center gap-3 p-3 font-medium md:p-4">
          <MascotFace />
          {formatMessage({ id: "loading.jobSearchCount" })}
        </p>
      )}

      {(ready.phase === "enough" || ready.phase === "few") && (
        <>
          <Counted
            count={ready.offers}
            title={formatMessage({
              id: "jobSearches.count.ready",
              values: { ...names, count: ready.offers },
            })}
          >
            {ready.residentsOnly > 0 && (
              <p>
                {formatMessage({
                  id: "jobSearches.count.residents",
                  values: { count: ready.residentsOnly },
                })}
              </p>
            )}
            {ready.phase === "few" && ready.hasElsewhere && (
              <p>{formatMessage({ id: "jobSearches.count.thenElsewhere" })}</p>
            )}
          </Counted>
          {ready.prices.length > 1 && <OffersChoice page={page} />}
        </>
      )}

      {ready.phase === "none" && (
        <Counted
          count={0}
          title={formatMessage({
            id: "jobSearches.count.none",
            values: names,
          })}
        >
          <p>{formatMessage({ id: "jobSearches.count.nothingToPay" })}</p>
        </Counted>
      )}

      {ready.phase === "known" && (
        <Notice title={formatMessage({ id: "jobSearches.count.known" })}>
          {formatMessage({ id: "jobSearches.count.knownBody" })}
        </Notice>
      )}

      {(ready.phase === "none" || ready.phase === "known") && (
        <>
          {ready.wider.length > 0 && (
            <Chips
              title={formatMessage({ id: "jobSearches.count.widerTitle" })}
              choices={ready.wider}
            />
          )}
          {ready.alertSearch && <AlertEntryCard search={ready.alertSearch} />}
        </>
      )}

      {ready.phase === "unprepared" && (
        <>
          <Notice title={formatMessage({ id: "jobSearches.count.unknown" })}>
            {formatMessage({ id: "jobSearches.count.unknownBody" })}
          </Notice>
          <OffersChoice page={page} />
        </>
      )}

      {ready.phase === "closed" && (
        <>
          <Notice
            title={
              ready.reopensOn
                ? formatMessage({
                    id: "jobSearches.count.closedUntil",
                    values: { country: names.country, date: ready.reopensOn },
                  })
                : formatMessage({
                    id: "jobSearches.count.closed",
                    values: { country: names.country },
                  })
            }
          >
            {formatMessage({ id: "jobSearches.count.closedBody" })}
          </Notice>
          {ready.openCountries.length > 0 && (
            <Chips
              title={formatMessage({ id: "jobSearches.count.openNow" })}
              choices={ready.openCountries
                .slice(0, SHOWN_COUNTRIES)
                .map(({ code, name, pick }) => ({
                  key: code,
                  label: name,
                  pick,
                }))}
            />
          )}
        </>
      )}

      {page.purchase?.kind === "most" && (
        <p className="px-1 text-sm text-muted-foreground">
          {formatMessage({ id: "jobSearches.form.privacy" })}
        </p>
      )}
    </div>
  );
}

/** Le nombre d'abord : c'est lui qu'on attend. */
function Counted({
  count,
  title,
  children,
}: {
  count: number;
  title: string;
  children?: ReactNode;
}) {
  const { formatNumber } = useI18n();

  return (
    <section className="surface flex min-h-20 items-center gap-3 p-3 md:p-4">
      <strong className="text-[3.25rem] leading-none font-bold tracking-tight text-primary tabular-nums">
        {formatNumber(count)}
      </strong>
      <div className="flex min-w-0 flex-1 flex-col gap-0.5 text-sm text-muted-foreground">
        <h2 className="text-lg leading-tight font-semibold text-foreground wrap-anywhere">
          {title}
        </h2>
        {children}
      </div>
    </section>
  );
}

function Notice({ title, children }: { title: string; children: ReactNode }) {
  return (
    <section className="surface flex flex-col gap-1 p-3 md:p-4">
      <h2 className="text-base leading-tight font-semibold">{title}</h2>
      <p className="text-sm text-muted-foreground">{children}</p>
    </section>
  );
}

function Chips({
  title,
  choices,
}: {
  title: string;
  choices: { key: string; label: string; pick: () => void }[];
}) {
  return (
    <section className="surface flex flex-col gap-2 p-3 md:p-4">
      <h2 className="text-base leading-tight font-semibold">{title}</h2>
      <ul className="flex flex-wrap gap-2">
        {choices.map((choice) => (
          <li key={choice.key} className="max-w-full">
            <Button
              type="button"
              variant="outline"
              className="h-auto min-h-11 max-w-full whitespace-normal"
              onClick={choice.pick}
            >
              {choice.label}
            </Button>
          </li>
        ))}
      </ul>
    </section>
  );
}
