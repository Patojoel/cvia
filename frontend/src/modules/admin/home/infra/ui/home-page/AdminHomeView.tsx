import { ArrowLeftRightIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { APP_ROUTES } from "@/app/router/appRoutes";
import { AppShellHero } from "@/components/app-shell";
import { BlockLoader } from "@/components/feedback/Loaders";
import { QueryError } from "@/components/ui/query-error";
import { Tile, TileGrid } from "@/components/ui/tile-grid";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { AccountSearchForm } from "../../../../accounts/infra/ui/components/AccountSearchForm";
import { AuditRow } from "../../../../audit/infra/ui/components/AuditRow";
import { ADMIN_SECTIONS } from "../../../../navigation/adminSections";
import { adminPaths } from "../../../../routes/adminRoutes";
import { useAdminHome, type AdminHomeBehavior } from "./useAdminHome";

/** A01 : l'accueil de l'administration. */
export function AdminHomeView() {
  const { formatMessage } = useI18n();
  const home = useAdminHome();

  return (
    <section className="flex flex-1 flex-col gap-3 md:gap-4">
      <AppShellHero className="text-header-foreground md:flex-row md:items-start md:justify-between">
        <div>
          <h2 className="text-xl font-semibold max-md:sr-only md:text-2xl">
            {formatMessage({ id: "admin.home.title" })}
          </h2>
          {home.countryName && (
            <p className="text-sm md:text-muted-foreground">
              {home.countryName}
            </p>
          )}
        </div>
        <div className="md:w-110">
          <AccountSearchForm form={home.form} />
        </div>
      </AppShellHero>

      <TileGrid className="md:grid-cols-[repeat(auto-fit,minmax(12rem,1fr))] md:gap-3 md:bg-transparent md:p-0 md:shadow-none">
        {ADMIN_SECTIONS.map((section) => (
          <Tile
            key={section.id}
            icon={section.icon}
            tone={section.tone}
            className={tileClassName}
            label={formatMessage({ id: section.titleId })}
            detail={home.details[section.id]}
            render={<Link to={section.href} />}
          />
        ))}
        <Tile
          icon={ArrowLeftRightIcon}
          tone="blue"
          className={tileClassName}
          label={formatMessage({ id: "admin.nav.candidate" })}
          detail={formatMessage({ id: "admin.home.candidate" })}
          render={<Link to={APP_ROUTES.candidate} />}
        />
      </TileGrid>

      <LastActions home={home} />
    </section>
  );
}

const tileClassName =
  "min-h-28 md:min-h-40 md:surface md:items-start md:justify-end md:p-4 md:text-left md:text-base md:hover:bg-muted md:[&_svg]:mb-auto md:[&_svg]:size-9.5";

function LastActions({ home }: { home: AdminHomeBehavior }) {
  const { formatMessage } = useI18n();
  const { last } = home;

  if (last.isLoading)
    return (
      <BlockLoader label={formatMessage({ id: "admin.loading.journal" })} />
    );
  if (last.isError)
    return <QueryError error={last.error} onRetry={last.retry} />;

  return (
    <section className="flex flex-col gap-1">
      <div className="flex items-center justify-between">
        <h2 className="text-base font-semibold">
          {formatMessage({ id: "admin.home.lastActions" })}
        </h2>
        <Link
          to={adminPaths.journal}
          className="-mr-2 inline-flex min-h-11 items-center px-2 text-sm font-medium text-primary"
        >
          {formatMessage({ id: "admin.home.openJournal" })}
        </Link>
      </div>
      {last.entries.length === 0 ? (
        <p className="surface p-3 text-sm">
          {formatMessage({ id: "admin.journal.empty" })}
        </p>
      ) : (
        <ul className="surface">
          {last.entries.map((entry) => (
            <AuditRow key={entry.id} entry={entry} myId={home.myId} />
          ))}
        </ul>
      )}
    </section>
  );
}
