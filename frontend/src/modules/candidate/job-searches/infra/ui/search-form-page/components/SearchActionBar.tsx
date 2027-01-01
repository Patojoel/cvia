import { GlobeIcon, ListIcon, SearchIcon } from "lucide-react";
import type { ReactNode } from "react";
import { Link } from "react-router-dom";

import { AppShellActionBar } from "@/components/app-shell";
import { Button, buttonVariants } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { CreditPrice } from "@/modules/candidate/credits/infra/ui/credit-price/CreditPrice";
import { TopUpAction } from "@/modules/candidate/credits/infra/ui/top-up/TopUpAction";

import { MaxPrice } from "../../components/MaxPrice";
import type { SearchFormPageBehavior } from "../useSearchFormPage";

const WIDE = "w-full md:w-auto md:px-8";

/** Une seule action, avec son prix ; rien à acheter : pas de barre. */
export function SearchActionBar({ page }: { page: SearchFormPageBehavior }) {
  const { formatMessage } = useI18n();
  const { purchase, ready } = page;

  if (ready.phase === "known" && ready.previousHref)
    return (
      <Bar>
        <Link
          to={ready.previousHref}
          className={buttonVariants({ size: "lg", className: WIDE })}
        >
          <ListIcon aria-hidden="true" />
          {formatMessage({ id: "jobSearches.form.reopen" })}
        </Link>
        {purchase && page.missing === 0 && page.limitMessage === null && (
          <Buy page={page} variant="ghost" />
        )}
      </Bar>
    );

  // Rien à acheter ici : les onglets restent, le candidat change ses choix.
  if (ready.phase !== null && purchase === null) return null;

  if (page.limitMessage)
    return (
      <Bar>
        <Hint>{page.limitMessage}</Hint>
      </Bar>
    );

  if (page.missing > 0)
    return (
      <Bar>
        <Hint>
          {formatMessage({
            id: "jobSearches.form.missing",
            values: { count: page.missing },
          })}
        </Hint>
        <TopUpAction className={WIDE} aria-describedby={HINT_ID} />
      </Bar>
    );

  return (
    <Bar>
      <Buy page={page} />
      <Hint isQuiet>
        {formatMessage({
          id: !ready.hasJob
            ? "jobSearches.form.needsJob"
            : purchase?.kind === "most"
              ? "jobSearches.form.payFound"
              : "jobSearches.form.freeCount",
        })}
      </Hint>
    </Bar>
  );
}

const HINT_ID = "search-hint";

function Bar({ children }: { children: ReactNode }) {
  return (
    <AppShellActionBar>
      <div className="flex w-full flex-col items-center gap-1 md:items-end">
        {children}
      </div>
    </AppShellActionBar>
  );
}

function Hint({
  isQuiet = false,
  children,
}: {
  isQuiet?: boolean;
  children: ReactNode;
}) {
  return (
    <p
      id={HINT_ID}
      className={
        isQuiet
          ? "text-center text-xs text-muted-foreground"
          : "text-center text-sm"
      }
    >
      {children}
    </p>
  );
}

function Buy({
  page,
  variant = "default",
}: {
  page: SearchFormPageBehavior;
  variant?: "default" | "ghost";
}) {
  const { formatMessage } = useI18n();
  const { purchase, ready } = page;
  const isExact = purchase === null || purchase.kind === "exact";

  return (
    <Button
      size="lg"
      variant={variant}
      className={variant === "ghost" ? `${WIDE} text-primary` : WIDE}
      disabled={!page.canSubmit}
      pendingLabel={
        page.sending &&
        formatMessage({
          id: isExact ? "loading.readyOffers" : "loading.jobSearchSend",
        })
      }
      aria-describedby={variant === "ghost" ? undefined : HINT_ID}
      onClick={page.submit}
    >
      {isExact ? (
        <SearchIcon aria-hidden="true" />
      ) : (
        <GlobeIcon aria-hidden="true" />
      )}
      {isExact
        ? formatMessage({
            id:
              purchase === null
                ? "jobSearches.form.see"
                : purchase.offers === ready.offers
                  ? "jobSearches.form.seeAll"
                  : "jobSearches.form.seeSome",
            values: { count: purchase?.offers ?? 0 },
          })
        : formatMessage({
            id: purchase.isElsewhere
              ? "jobSearches.form.elsewhere"
              : "jobSearches.form.submit",
          })}
      {purchase &&
        (isExact ? (
          <CreditPrice cost={purchase.credits} />
        ) : (
          <MaxPrice cost={purchase.credits} />
        ))}
    </Button>
  );
}
