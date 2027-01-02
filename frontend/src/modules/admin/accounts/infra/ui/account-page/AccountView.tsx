import { PencilLineIcon } from "lucide-react";
import { Link } from "react-router-dom";

import {
  AppShellActionBar,
  AppShellHeaderTitle,
  AppShellHero,
} from "@/components/app-shell";
import { Busy } from "@/components/feedback/Busy";
import { PageLoader } from "@/components/feedback/Loaders";
import { Button, buttonVariants } from "@/components/ui/button";
import { Pill } from "@/components/ui/pill";
import { QueryError } from "@/components/ui/query-error";
import { useCountryName } from "@/lib/i18n/hooks/useCountryName";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { adminPaths } from "../../../../routes/adminRoutes";
import { shortId, type SupportAccount } from "../../../models/SupportAccount";
import { AccountHistory } from "./components/AccountHistory";
import { useAccountPage } from "./useAccountPage";

/** A03 : la fiche de support, puis la correction du solde. */
export function AccountView() {
  const { formatMessage } = useI18n();
  const page = useAccountPage();

  return (
    <section className="mx-auto flex w-full max-w-2xl flex-1 flex-col gap-3">
      <AppShellHeaderTitle>
        {formatMessage({
          id: "admin.account.name",
          values: { id: shortId(page.userId) },
        })}
      </AppShellHeaderTitle>
      <AppShellHero overlap={!!page.sheet} />

      {page.isInitialLoading ? (
        <PageLoader label={formatMessage({ id: "admin.loading.account" })} />
      ) : page.isError ? (
        <QueryError
          error={page.error}
          onRetry={page.retry}
          isRetrying={page.isRetrying}
        />
      ) : page.sheet ? (
        <Busy busy={page.isRefetching} className="flex flex-col gap-3">
          <Identity sheet={page.sheet} userId={page.userId} />
          <AccountHistory sheet={page.sheet} />
          <p className="px-1 text-[0.8125rem] text-muted-foreground">
            {formatMessage({ id: "admin.sheet.noContent" })}
          </p>
        </Busy>
      ) : null}

      {page.sheet && (
        <AppShellActionBar>
          {page.blocker ? (
            <>
              <p
                id="correction-blocked"
                className="mb-2 text-sm text-muted-foreground"
              >
                {formatMessage({ id: `admin.correction.${page.blocker}` })}
              </p>
              <Button
                size="lg"
                className="w-full md:w-auto"
                disabled
                aria-describedby="correction-blocked"
              >
                <PencilLineIcon aria-hidden="true" />
                {formatMessage({ id: "admin.correction.title" })}
              </Button>
            </>
          ) : (
            <Link
              to={adminPaths.correction(page.userId)}
              className={buttonVariants({
                size: "lg",
                className: "w-full md:w-auto",
              })}
            >
              <PencilLineIcon aria-hidden="true" />
              {formatMessage({ id: "admin.correction.title" })}
            </Link>
          )}
        </AppShellActionBar>
      )}
    </section>
  );
}

function Identity({
  sheet,
  userId,
}: {
  sheet: SupportAccount;
  userId: string;
}) {
  const { formatMessage, formatDate, formatNumber } = useI18n();
  const countryName = useCountryName();
  const { account, balance } = sheet;
  const signIns = [
    account.hasVerifiedPhone && "admin.sheet.signIn.phone",
    account.hasGoogle && "admin.sheet.signIn.google",
    account.hasVerifiedEmail && "admin.sheet.signIn.email",
  ] as const;

  const rows = [
    {
      label: "admin.sheet.signIn",
      value:
        signIns
          .flatMap((id) => (id ? [formatMessage({ id })] : []))
          .join(", ") || formatMessage({ id: "admin.sheet.none" }),
    },
    {
      label: "admin.sheet.countryLanguage",
      value: `${countryName(account.countryCode)} · ${formatMessage({
        id: `admin.language.${account.uiLanguage === "en" ? "en" : "fr"}`,
      })}`,
    },
    {
      label: "admin.sheet.registered",
      value: account.registeredAt ? formatDate(account.registeredAt) : "",
    },
    { label: "admin.sheet.id", value: userId },
  ] as const;

  return (
    <>
      <div className="surface flex flex-col gap-2 p-3">
        <div className="flex flex-wrap items-center gap-1.5">
          <Pill tone={account.deletionRequestedAt ? "danger" : "success"}>
            {account.deletionRequestedAt
              ? formatMessage({
                  id: "admin.account.deletionSince",
                  values: { date: formatDate(account.deletionRequestedAt) },
                })
              : formatMessage({ id: "admin.sheet.active" })}
          </Pill>
          {account.isAdmin && (
            <Pill tone="info">
              {formatMessage({ id: "admin.sheet.admin" })}
            </Pill>
          )}
        </div>
        <dl className="flex flex-col gap-1.5 text-sm">
          {rows.map((row) => (
            <div key={row.label} className="flex justify-between gap-3">
              <dt className="shrink-0 text-muted-foreground">
                {formatMessage({ id: row.label })}
              </dt>
              <dd className="min-w-0 text-right font-medium break-words">
                {row.value}
              </dd>
            </div>
          ))}
        </dl>
      </div>

      <div className="surface p-3">
        <h2 className="text-sm text-muted-foreground">
          {formatMessage({ id: "admin.sheet.balance" })}
        </h2>
        <p className="text-2xl font-semibold tabular-nums">
          {formatMessage({
            id: "admin.credits",
            values: { count: balance.available },
          })}
        </p>
        {balance.offered > 0 && (
          <p className="text-sm text-muted-foreground">
            {formatMessage({
              id: balance.nextOfferedExpiry
                ? "admin.sheet.offeredUntil"
                : "admin.sheet.offered",
              values: {
                count: formatNumber(balance.offered),
                date: balance.nextOfferedExpiry
                  ? formatDate(balance.nextOfferedExpiry)
                  : "",
              },
            })}
          </p>
        )}
      </div>
    </>
  );
}
