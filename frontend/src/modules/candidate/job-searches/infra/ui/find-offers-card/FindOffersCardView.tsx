import { ChevronRightIcon, SearchIcon } from "lucide-react";
import type { ReactNode } from "react";
import { Link } from "react-router-dom";

import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useCreditPrice } from "@/modules/candidate/credits/infra/ui/credit-price/useCreditPrice";

import { useFindOffersCard } from "./useFindOffersCard";

/** UC-096 : la carte d'entrée ; `children` la suit seulement quand elle s'affiche. */
export function FindOffersCardView({
  tailoredCvId = null,
  children,
}: {
  /** La recherche part de ce CV adapté ; sinon du CV global. */
  tailoredCvId?: string | null;
  children?: ReactNode;
}) {
  const { formatMessage } = useI18n();
  const creditPrice = useCreditPrice();
  const card = useFindOffersCard(tailoredCvId);
  if (!card.isShown) return null;

  return (
    <>
      <Link
        to={card.href}
        className="flex min-h-18 items-center gap-3 rounded-[1.125rem] bg-highlight px-3.5 py-4 text-highlight-foreground shadow-sm outline-none focus-visible:ring-3 focus-visible:ring-ring/40"
      >
        <SearchIcon className="size-7 shrink-0" aria-hidden="true" />
        <span className="flex min-w-0 flex-1 flex-col">
          <span className="text-lg leading-tight font-semibold">
            {formatMessage({ id: "jobSearches.card.title" })}
          </span>
          <span className="text-sm">
            {formatMessage({
              id: "jobSearches.card.body",
              values: {
                count: card.price.offers,
                price: creditPrice(card.price.credits).label,
              },
            })}
          </span>
        </span>
        <ChevronRightIcon className="size-5 shrink-0" aria-hidden="true" />
      </Link>
      {children}
    </>
  );
}
