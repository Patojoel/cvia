import {
  BellIcon,
  BriefcaseIcon,
  CameraIcon,
  FilesIcon,
  FileTextIcon,
  GiftIcon,
  LayoutTemplateIcon,
  SendIcon,
  TextIcon,
} from "lucide-react";
import { lazy, Suspense } from "react";
import { Link } from "react-router-dom";

import { BlockLoader } from "@/components/feedback/Loaders";
import { AppShellHeaderAction, AppShellHero } from "@/components/app-shell";
import { QueryError } from "@/components/ui/query-error";
import { useSidebar } from "@/components/ui/sidebar";
import { Tile, TileGrid } from "@/components/ui/tile-grid";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { FindOffersCardView } from "@/modules/candidate/job-searches/infra/ui/find-offers-card/FindOffersCardView";
import { ServiceStatusNotice } from "@/modules/system/status/infra/ui/service-status/ServiceStatusNotice";
import { cn } from "@/shared/lib/utils";

import { TopUpCardView } from "../../../../credits/infra/ui/top-up/TopUpCardView";
import { WaitingCreditsView } from "../../../../credits/infra/ui/waiting-credits/WaitingCreditsView";
import { TailoredCvPill } from "../../../../cvs/infra/ui/components/TailoredCvPill";
import { candidatePaths } from "../../../../routes/candidateRoutes";
import { FirstCvCard } from "./components/FirstCvCard";
import { HomeCreditsPill, WelcomeBonus } from "./components/HomeCredits";
import { HomeOfferLink } from "./components/HomeOfferLink";
import { HomeSteps } from "./components/HomeSteps";
import { PhoneReminder } from "./components/PhoneReminder";
import { useHomePage, type HomePageBehavior } from "./useHomePage";

// L'aperçu du CV ne se charge que sur ordinateur, seul écran à le montrer.
const HomeGlobalCvCard = lazy(async () => ({
  default: (await import("./components/HomeGlobalCvCard")).HomeGlobalCvCard,
}));

/**
 * Accueil (PRD E04) : l'offre à coller, les actions en tuiles, les derniers CV
 * adaptés, puis le mode d'emploi.
 */
export function HomePageView() {
  const { formatMessage } = useI18n();
  const { isMobile } = useSidebar();
  const home = useHomePage();
  const showCvCard = !isMobile && home.globalCv !== null;

  return (
    <section className="flex flex-1 flex-col gap-3 md:gap-4">
      <AppShellHeaderAction>
        <HomeCreditsPill />
      </AppShellHeaderAction>
      <AppShellHero className="md:flex-row md:items-center md:justify-between">
        <h1 className="text-xl font-semibold md:text-2xl">
          {formatMessage({ id: "pages.home.heroTitle" })}
        </h1>
        <HomeOfferLink />
      </AppShellHero>

      <ServiceStatusNotice />
      <WaitingCreditsView />
      <PhoneReminder />
      <WelcomeBonus />

      {home.firstCvProgress !== null && (
        <FirstCvCard progress={home.firstCvProgress} />
      )}

      <FindOffersCardView />

      <Tiles home={home} />

      <TopUpCardView />

      <div
        className={
          showCvCard ? "grid items-start gap-4 lg:grid-cols-2" : "contents"
        }
      >
        <LatestCvs latest={home.latest} />
        {showCvCard && home.globalCv && (
          <Suspense
            fallback={
              <BlockLoader label={formatMessage({ id: "loading.cv" })} />
            }
          >
            <HomeGlobalCvCard
              globalCv={home.globalCv}
              score={home.globalScore}
            />
          </Suspense>
        )}
      </div>

      {!home.latest.isLoading && <HomeSteps defaultOpen={home.isNewcomer} />}
    </section>
  );
}

/** Une grille compacte sur téléphone ; une carte par action sur ordinateur. */
const tileClassName =
  "min-h-28 md:min-h-40 md:surface md:items-start md:justify-end md:p-4 md:text-left md:text-base md:hover:bg-muted md:[&_svg]:mb-auto md:[&_svg]:size-9.5";

function Tiles({ home }: { home: HomePageBehavior }) {
  const { formatMessage } = useI18n();
  return (
    <TileGrid className="md:gap-3 md:bg-transparent md:p-0 md:shadow-none lg:grid-cols-5">
      <Tile
        icon={FileTextIcon}
        tone="blue"
        // Neuf tuiles : trois lignes de trois sur téléphone, deux lignes pleines de cinq sur ordinateur.
        className={cn(tileClassName, "lg:col-span-2")}
        label={formatMessage({ id: "nav.globalCv" })}
        detail={home.globalCvDetail}
        render={<Link to={candidatePaths.globalCv} />}
      />
      <Tile
        icon={FilesIcon}
        tone="orange"
        className={tileClassName}
        label={formatMessage({ id: "nav.cvs" })}
        detail={home.cvsDetail}
        render={<Link to={candidatePaths.cvs} />}
      />
      <Tile
        icon={LayoutTemplateIcon}
        tone="pink"
        className={tileClassName}
        label={formatMessage({ id: "cvs.overview.tile.layout" })}
        detail={formatMessage({ id: "cvs.overview.tile.layoutHint" })}
        render={<Link to={home.layoutHref} />}
      />
      <Tile
        icon={CameraIcon}
        tone="teal"
        className={tileClassName}
        label={formatMessage({ id: "pages.offer.capture.tab" })}
        detail={formatMessage({ id: "pages.home.tiles.capture" })}
        render={<Link to={candidatePaths.newOfferFrom("capture")} />}
      />
      <Tile
        icon={TextIcon}
        tone="purple"
        className={tileClassName}
        label={formatMessage({ id: "pages.offer.text.tab" })}
        detail={formatMessage({ id: "pages.home.tiles.text" })}
        render={<Link to={candidatePaths.newOfferFrom("text")} />}
      />
      <Tile
        icon={SendIcon}
        tone="green"
        className={tileClassName}
        label={formatMessage({ id: "nav.myOffers" })}
        detail={home.applicationsDetail}
        render={<Link to={candidatePaths.applications} />}
      />
      <Tile
        icon={BriefcaseIcon}
        tone="gold"
        className={tileClassName}
        label={formatMessage({ id: "portfolio.title" })}
        detail={formatMessage({ id: "portfolio.tileHint" })}
        render={<Link to={candidatePaths.portfolio} />}
      />
      <Tile
        icon={BellIcon}
        tone="red"
        className={tileClassName}
        label={formatMessage({ id: "pages.home.tiles.alerts" })}
        detail={formatMessage({ id: "pages.home.tiles.alertsHint" })}
        render={<Link to={candidatePaths.alerts} />}
      />
      <Tile
        icon={GiftIcon}
        tone="green"
        className={tileClassName}
        label={formatMessage({ id: "pages.home.tiles.referral" })}
        detail={formatMessage({ id: "pages.home.tiles.referralHint" })}
        render={<Link to={candidatePaths.referral} />}
      />
    </TileGrid>
  );
}

function LatestCvs({ latest }: { latest: HomePageBehavior["latest"] }) {
  const { formatMessage } = useI18n();

  if (latest.isLoading)
    return <BlockLoader label={formatMessage({ id: "loading.cvs" })} />;
  if (latest.isError)
    return (
      <QueryError
        error={latest.error}
        onRetry={latest.retry}
        isRetrying={latest.isRetrying}
      />
    );
  if (latest.rows.length === 0) return null;

  return (
    <section
      aria-labelledby="latest-cvs-title"
      className="flex flex-col gap-1 md:surface md:p-4 md:pb-1"
    >
      <div className="flex items-center justify-between">
        <h2 id="latest-cvs-title" className="text-base font-semibold">
          {formatMessage({ id: "pages.home.latest.title" })}
        </h2>
        <Link
          to={candidatePaths.cvs}
          className="-mr-2 inline-flex min-h-11 items-center px-2 text-sm font-medium text-primary"
        >
          {formatMessage({ id: "pages.home.latest.all" })}
        </Link>
      </div>
      <ul className="max-md:surface">
        {latest.rows.map((row) => (
          <li key={row.id} className="not-last:border-b">
            <Link
              to={row.href}
              className="flex min-h-13 items-center gap-3 px-3 py-2 md:px-0"
            >
              <span className="flex min-w-0 flex-1 flex-col">
                <span className="truncate text-[0.9375rem] font-medium">
                  {row.title}
                </span>
                <span className="text-[0.8125rem] text-muted-foreground">
                  {row.createdOn}
                </span>
              </span>
              <TailoredCvPill badge={row.badge} />
            </Link>
          </li>
        ))}
      </ul>
    </section>
  );
}
