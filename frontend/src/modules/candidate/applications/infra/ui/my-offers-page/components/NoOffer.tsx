import { SearchIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { SendApplicationIllustration } from "@/components/illustrations";
import { buttonVariants } from "@/components/ui/button";
import {
  Empty,
  EmptyContent,
  EmptyDescription,
  EmptyHeader,
  EmptyMedia,
  EmptyTitle,
} from "@/components/ui/empty";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type { MyOffersPageBehavior } from "../useMyOffersPage";

/** Tableau vide : chercher, ou donner l'offre qu'on a déjà. */
export function NoOffer({ page }: { page: MyOffersPageBehavior }) {
  const { formatMessage } = useI18n();
  return (
    <Empty className="surface px-4 py-8">
      <EmptyHeader>
        <EmptyMedia>
          <SendApplicationIllustration />
        </EmptyMedia>
        <EmptyTitle>{formatMessage({ id: "myOffers.empty.title" })}</EmptyTitle>
        <EmptyDescription>
          {formatMessage({ id: "myOffers.empty.text" })}
        </EmptyDescription>
      </EmptyHeader>
      <EmptyContent>
        <Link
          to={page.searchHref}
          className={buttonVariants({ size: "lg", className: "w-full" })}
        >
          <SearchIcon aria-hidden="true" />
          {formatMessage({ id: "myOffers.empty.search" })}
        </Link>
        <Link
          to={page.addHref}
          className={buttonVariants({
            variant: "ghost",
            className: "w-full text-primary",
          })}
        >
          {formatMessage({ id: "myOffers.empty.add" })}
        </Link>
      </EmptyContent>
    </Empty>
  );
}
