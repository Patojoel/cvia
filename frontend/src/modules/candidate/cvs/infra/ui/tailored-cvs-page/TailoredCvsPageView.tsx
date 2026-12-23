import { ChevronRightIcon, PlusIcon } from "lucide-react";
import { Link } from "react-router-dom";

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
import { QueryError } from "@/components/ui/query-error";
import { Skeleton } from "@/components/ui/skeleton";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import {
  useTailoredCvsPage,
  type TailoredCvsPageBehavior,
} from "./useTailoredCvsPage";

/** Mes CV : un CV adapté par offre, en cartes. Le CV global a son propre onglet. */
export function TailoredCvsPageView() {
  const { formatMessage } = useI18n();
  const page = useTailoredCvsPage();

  if (page.isInitialLoading) {
    return (
      <section className="grid grid-cols-1 gap-3 sm:grid-cols-2">
        <Skeleton className="h-28 rounded-xl" />
        <Skeleton className="h-28 rounded-xl" />
      </section>
    );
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

  if (page.cards.length > 0) return <Cards page={page} />;

  return (
    <section className="flex flex-col gap-3">
      <Empty className="rounded-xl border bg-card px-4 py-6">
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
    </section>
  );
}

/** UC-061 R1 : une carte par CV adapté, son titre, sa date et son score. */
function Cards({ page }: { page: TailoredCvsPageBehavior }) {
  const { formatMessage } = useI18n();
  return (
    <section className="flex flex-col gap-3">
      <ul className="grid grid-cols-1 gap-3 sm:grid-cols-2">
        {page.cards.map((card) => (
          <li key={card.id}>
            <Link
              to={card.href}
              className="flex min-h-14 items-center gap-3 rounded-xl border bg-card p-4 hover:bg-muted"
            >
              <span className="flex min-w-0 flex-1 flex-col gap-0.5">
                <span className="truncate font-medium">{card.title}</span>
                <span className="text-sm text-muted-foreground">
                  {formatMessage({
                    id: `cvs.tailored.card.${card.status}`,
                    values: { date: card.createdOn, score: card.score ?? 0 },
                  })}
                </span>
              </span>
              <ChevronRightIcon
                className="size-5 text-muted-foreground"
                aria-hidden="true"
              />
            </Link>
          </li>
        ))}
      </ul>
      <Link
        to={page.newOfferHref}
        className={buttonVariants({ size: "lg", variant: "outline" })}
      >
        <PlusIcon aria-hidden="true" />
        {formatMessage({ id: "cvs.tailored.newOffer" })}
      </Link>
    </section>
  );
}
