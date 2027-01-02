import { BriefcaseIcon, FileTextIcon, PlusIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { PageLoader } from "@/components/feedback/Loaders";
import { AppShellHero } from "@/components/app-shell";
import { TailorCvIllustration } from "@/components/illustrations";
import { buttonVariants } from "@/components/ui/button";
import {
  Empty,
  EmptyContent,
  EmptyDescription,
  EmptyHeader,
  EmptyMedia,
  EmptyTitle,
} from "@/components/ui/empty";
import { Paged } from "@/components/ui/pagination";
import { Pill } from "@/components/ui/pill";
import { QueryError } from "@/components/ui/query-error";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import { candidatePaths } from "../../../../routes/candidateRoutes";

import { TailoredCvPill } from "../components/TailoredCvPill";
import { MiniPaper } from "./components/MiniPaper";
import {
  useTailoredCvsPage,
  type TailoredCvsPageBehavior,
} from "./useTailoredCvsPage";

const cardClassName =
  "surface flex h-full items-center gap-3 p-3 outline-none hover:bg-muted focus-visible:ring-3 focus-visible:ring-ring/40";

/** Mes CV : les CV adaptés et les traductions, en cartes, sous le CV global dont ils partent. */
export function TailoredCvsPageView() {
  const { formatMessage } = useI18n();
  const page = useTailoredCvsPage();

  if (page.isInitialLoading) {
    return <PageLoader label={formatMessage({ id: "loading.cvs" })} />;
  }

  if (page.isError) {
    return (
      <QueryError
        error={page.error}
        onRetry={page.retry}
        isRetrying={page.isRetrying}
      />
    );
  }

  return (
    <section className="flex flex-col gap-3">
      <AppShellHero
        overlap={page.globalScore !== null || page.cards.length === 0}
      />
      {page.globalScore && (
        <GlobalCvCard href={page.globalCvHref} score={page.globalScore} />
      )}
      {page.cards.length > 0 ? <Cards page={page} /> : <NoCard page={page} />}
      <PortfolioCard />
    </section>
  );
}

type Page = { page: TailoredCvsPageBehavior };

/** UC-101 : le portfolio se range avec les CV. */
function PortfolioCard() {
  const { formatMessage } = useI18n();
  return (
    <Link
      to={candidatePaths.portfolio}
      className={cn(cardClassName, "min-h-18")}
    >
      <BriefcaseIcon
        className="size-7.5 shrink-0 text-tile-teal"
        strokeWidth={1.8}
        aria-hidden="true"
      />
      <span className="flex min-w-0 flex-1 flex-col">
        <span className="font-semibold">
          {formatMessage({ id: "portfolio.title" })}
        </span>
        <span className="text-[0.8125rem] text-muted-foreground">
          {formatMessage({ id: "portfolio.cardHint" })}
        </span>
      </span>
    </Link>
  );
}

/** La base de tous les CV adaptés, toujours en tête. */
function GlobalCvCard({
  href,
  score,
}: {
  href: string;
  score: NonNullable<TailoredCvsPageBehavior["globalScore"]>;
}) {
  const { formatMessage } = useI18n();
  return (
    <Link to={href} className={cn(cardClassName, "min-h-18")}>
      <FileTextIcon
        className="size-7.5 shrink-0 text-tile-blue"
        strokeWidth={1.8}
        aria-hidden="true"
      />
      <span className="flex min-w-0 flex-1 flex-col">
        <span className="font-semibold">
          {formatMessage({ id: "nav.globalCv" })}
        </span>
        <span className="text-[0.8125rem] text-muted-foreground">
          {formatMessage({ id: "cvs.tailored.globalHint" })}
        </span>
      </span>
      <Pill tone={score.tone}>
        {score.value === null
          ? formatMessage({ id: "score.soon" })
          : formatMessage({ id: "cvs.score", values: { score: score.value } })}
      </Pill>
    </Link>
  );
}

function NoCard({ page }: Page) {
  const { formatMessage } = useI18n();
  return (
    <Empty className="surface px-4 py-6">
      <EmptyHeader>
        <EmptyMedia>
          <TailorCvIllustration />
        </EmptyMedia>
        <EmptyTitle>
          {formatMessage({
            id: page.hasGlobalCv
              ? "cvs.tailored.emptyTitle"
              : "cvs.tailored.needGlobalTitle",
          })}
        </EmptyTitle>
        <EmptyDescription>
          {formatMessage({
            id: page.hasGlobalCv
              ? "cvs.tailored.emptyText"
              : "cvs.tailored.needGlobalText",
          })}
        </EmptyDescription>
      </EmptyHeader>
      <EmptyContent>
        <Link
          to={page.hasGlobalCv ? page.newOfferHref : page.globalCvHref}
          className={buttonVariants({ size: "lg", className: "w-full" })}
        >
          <PlusIcon aria-hidden="true" />
          {formatMessage({
            id: page.hasGlobalCv
              ? "cvs.tailored.newOffer"
              : "cvs.tailored.createGlobal",
          })}
        </Link>
      </EmptyContent>
    </Empty>
  );
}

/** UC-061 R1 : une carte par CV adapté, son titre, sa date et son score. */
function Cards({ page }: Page) {
  const { formatMessage } = useI18n();
  return (
    <>
      <h2 className="text-base font-semibold">
        {formatMessage({ id: "cvs.tailored.listTitle" })}
      </h2>
      <Paged pagination={page.pagination} className="flex flex-col gap-3">
        <ul className="grid grid-cols-1 gap-3 sm:grid-cols-2">
          {page.cards.map((card) => (
            <li key={card.id}>
              <Link to={card.href} className={cn(cardClassName, "min-h-19")}>
                <MiniPaper muted={card.status !== "ready"} />
                <span className="flex min-w-0 flex-1 flex-col">
                  <span className="line-clamp-2 leading-tight font-semibold">
                    {card.title}
                  </span>
                  <span className="text-[0.8125rem] text-muted-foreground">
                    {formatMessage({
                      id:
                        card.status === "ready" && card.translatedTo
                          ? `cvs.translation.card.${card.translatedTo}`
                          : `cvs.tailored.card.${card.status}`,
                      values: { date: card.createdOn },
                    })}
                  </span>
                </span>
                <TailoredCvPill badge={card.badge} />
              </Link>
            </li>
          ))}
        </ul>
      </Paged>
      <Link
        to={page.newOfferHref}
        className={buttonVariants({
          size: "lg",
          variant: "outline",
          className: "md:self-start",
        })}
      >
        <PlusIcon aria-hidden="true" />
        {formatMessage({ id: "cvs.tailored.newOffer" })}
      </Link>
    </>
  );
}
