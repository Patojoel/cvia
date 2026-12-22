import { PlusIcon } from "lucide-react";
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

import { useTailoredCvsPage } from "./useTailoredCvsPage";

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
