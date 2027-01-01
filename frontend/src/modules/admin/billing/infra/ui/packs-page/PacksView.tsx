import { ChevronRightIcon, PackageIcon, PlusIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { AppShellActionBar } from "@/components/app-shell";
import { Busy } from "@/components/feedback/Busy";
import { BlockLoader } from "@/components/feedback/Loaders";
import { CreditCoinsIllustration } from "@/components/illustrations";
import { buttonVariants } from "@/components/ui/button";
import { ListGroup, listRowClassName } from "@/components/ui/list-group";
import { Pill } from "@/components/ui/pill";
import { QueryError } from "@/components/ui/query-error";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { adminPaths } from "../../../../routes/adminRoutes";
import type { AdminCreditPack } from "../../../models/AdminCreditPack";
import { toMajorUnits } from "../../../models/money";
import { CountryPicker } from "../CountryPicker";
import { usePacksPage, type PacksPageBehavior } from "./usePacksPage";

/** A04 : les packs d'un pays. */
export function PacksView() {
  const { formatMessage } = useI18n();
  const page = usePacksPage();

  return (
    <section className="mx-auto flex w-full max-w-2xl flex-1 flex-col gap-3">
      <CountryPicker admin={page.admin} />

      {page.isLoading ? (
        <BlockLoader label={formatMessage({ id: "admin.loading.packs" })} />
      ) : page.isError ? (
        <QueryError error={page.error} onRetry={page.retry} />
      ) : page.isEmpty ? (
        <div className="flex flex-col items-center gap-2 p-4 text-center">
          <CreditCoinsIllustration />
          <p>{formatMessage({ id: "admin.packs.empty" })}</p>
        </div>
      ) : (
        <Busy busy={page.isRefetching} className="flex flex-col gap-3">
          <PackList
            title={formatMessage({ id: "admin.packs.onSale" })}
            packs={page.onSale}
            page={page}
          />
          <PackList
            title={formatMessage({ id: "admin.packs.withdrawn" })}
            packs={page.withdrawn}
            page={page}
          />
          <p className="px-1 text-[0.8125rem] text-muted-foreground">
            {formatMessage({ id: "admin.packs.rule" })}
          </p>
        </Busy>
      )}

      {page.admin.country && !page.isError && (
        <AppShellActionBar>
          <Link
            to={adminPaths.newPack(page.admin.country.code)}
            className={buttonVariants({
              size: "lg",
              className: "w-full md:w-auto",
            })}
          >
            <PlusIcon aria-hidden="true" />
            {formatMessage({ id: "admin.packs.new" })}
          </Link>
        </AppShellActionBar>
      )}
    </section>
  );
}

function PackList({
  title,
  packs,
  page,
}: {
  title: string;
  packs: AdminCreditPack[];
  page: PacksPageBehavior;
}) {
  const { formatMessage, formatNumber, language } = useI18n();
  const { country } = page.admin;
  const { currency } = page;
  if (packs.length === 0 || !country || !currency) return null;

  return (
    <ListGroup title={title}>
      {packs.map((pack) => (
        <li key={pack.id} className="not-last:border-b">
          <Link
            to={adminPaths.pack(pack.id, country.code)}
            className={listRowClassName}
          >
            <PackageIcon
              aria-hidden="true"
              className="size-5 shrink-0 text-tile-orange"
            />
            <span className="flex min-w-0 flex-1 flex-col">
              <span className="truncate text-sm font-medium">
                {language === "En" ? pack.nameEn : pack.nameFr}
              </span>
              <span className="text-xs text-muted-foreground">
                {formatMessage({
                  id: "admin.credits",
                  values: { count: pack.credits },
                })}
                {" · "}
                {formatNumber(toMajorUnits(pack.priceMinor, currency), {
                  style: "currency",
                  currency,
                })}
                {pack.id === page.featuredPackId &&
                  ` · ${formatMessage({ id: "admin.packs.featured" })}`}
              </span>
            </span>
            <Pill tone={pack.isOnSale ? "success" : "neutral"}>
              {formatMessage({
                id: pack.isOnSale
                  ? "admin.packs.status.onSale"
                  : "admin.packs.status.withdrawn",
              })}
            </Pill>
            <ChevronRightIcon
              aria-hidden="true"
              className="size-5 shrink-0 text-muted-foreground"
            />
          </Link>
        </li>
      ))}
    </ListGroup>
  );
}
