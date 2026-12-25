import { ChevronRightIcon, UserIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { AppShellHero } from "@/components/app-shell";
import { BlockLoader } from "@/components/feedback/Loaders";
import { NotFoundIllustration } from "@/components/illustrations";
import { ListGroup, listRowClassName } from "@/components/ui/list-group";
import { Pill } from "@/components/ui/pill";
import { QueryError } from "@/components/ui/query-error";
import { useCountryName } from "@/lib/i18n/hooks/useCountryName";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { adminErrorMessage } from "../../../../components/adminErrorMessage";
import { adminPaths } from "../../../../routes/adminRoutes";
import { shortId, type FoundAccount } from "../../../models/SupportAccount";
import { AccountSearchForm } from "../components/AccountSearchForm";
import { useAccountSearch } from "./useAccountSearch";

/** A02 : retrouver un compte par son numéro, son e-mail ou son identifiant. */
export function AccountSearchView() {
  const { formatMessage } = useI18n();
  const page = useAccountSearch();

  return (
    <section className="mx-auto flex w-full max-w-2xl flex-1 flex-col gap-3">
      <AppShellHero className="text-header-foreground">
        <AccountSearchForm form={page.form} />
      </AppShellHero>

      {page.isSearching ? (
        <BlockLoader label={formatMessage({ id: "admin.loading.search" })} />
      ) : page.isError && page.error ? (
        page.error.kind === "business" ? (
          <p role="alert" className="surface p-3 text-destructive">
            {adminErrorMessage(page.error, formatMessage)}
          </p>
        ) : (
          <QueryError error={page.error} onRetry={page.retry} />
        )
      ) : page.accounts?.length === 0 ? (
        <div role="status" className="flex flex-col items-center gap-2 p-4">
          <NotFoundIllustration />
          <h2 className="text-lg">
            {formatMessage({ id: "admin.search.none" })}
          </h2>
          <p className="max-w-sm text-center text-sm text-muted-foreground">
            {formatMessage({ id: "admin.search.noneHint" })}
          </p>
        </div>
      ) : page.accounts ? (
        <>
          <ListGroup title={formatMessage({ id: "admin.search.found" })}>
            {page.accounts.map((account) => (
              <AccountRow key={account.userId} account={account} />
            ))}
          </ListGroup>
          <p className="px-1 text-[0.8125rem] text-muted-foreground">
            {formatMessage({ id: "admin.search.logged" })}
          </p>
        </>
      ) : null}
    </section>
  );
}

function AccountRow({ account }: { account: FoundAccount }) {
  const { formatMessage, formatDate } = useI18n();
  const countryName = useCountryName();

  return (
    <li className="not-last:border-b">
      <Link
        to={adminPaths.account(account.userId)}
        className={listRowClassName}
      >
        <UserIcon
          aria-hidden="true"
          className="size-5 shrink-0 text-tile-blue"
        />
        <span className="flex min-w-0 flex-1 flex-col items-start gap-0.5">
          <span className="text-sm font-medium">
            {formatMessage({
              id: "admin.account.name",
              values: { id: shortId(account.userId) },
            })}
          </span>
          <span className="text-xs text-muted-foreground">
            {[
              countryName(account.countryCode),
              formatMessage({
                id: `admin.language.${account.uiLanguage === "en" ? "en" : "fr"}`,
              }),
              account.registeredAt &&
                formatMessage({
                  id: "admin.account.registeredOn",
                  values: { date: formatDate(account.registeredAt) },
                }),
            ]
              .filter(Boolean)
              .join(" · ")}
          </span>
          {account.deletionRequestedAt ? (
            <Pill tone="danger" className="whitespace-normal">
              {formatMessage({
                id: "admin.account.deletionSince",
                values: { date: formatDate(account.deletionRequestedAt) },
              })}
            </Pill>
          ) : null}
        </span>
        <ChevronRightIcon
          aria-hidden="true"
          className="size-5 shrink-0 text-muted-foreground"
        />
      </Link>
    </li>
  );
}
