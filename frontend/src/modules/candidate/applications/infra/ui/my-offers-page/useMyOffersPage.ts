import { useState } from "react";

import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useListPages } from "@/shared/hooks/usePaging";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import { isoDay } from "../../../../offers/models/JobOffer";
import type { MyOffer } from "../../../models/MyOffer";
import { useListMyOffersQuery } from "../../api/applicationsApi";
import { applicationsErrorMessage } from "../applicationsErrorMessage";
import { useIsWide } from "./useIsWide";
import { useOfferFilters } from "./useOfferFilters";
import { useOfferRows } from "./useOfferRows";
import { useOpenOffer } from "./useOpenOffer";
import { useRemoveOffer } from "./useRemoveOffer";

const NO_OFFERS: MyOffer[] = [];

/** UC-113 : toutes les offres, et pour chacune la seule chose à faire. */
export function useMyOffersPage() {
  // 1. Paramètres et outils
  const { formatMessage } = useI18n();
  const isWide = useIsWide();

  // 3. État local : l'heure d'ouverture date toute la page pareil.
  const [now] = useState(() => new Date());
  const [selectedId, setSelectedId] = useState<string | null>(null);

  // 4. Lectures : une tâche de fond a pu finir depuis la dernière visite.
  const query = useListMyOffersQuery(undefined, {
    refetchOnMountOrArgChange: true,
  });
  const offers = query.data ?? NO_OFFERS;

  // 5. Dérivées
  const filters = useOfferFilters(offers, isoDay(now));
  const pages = useListPages(filters.offers);
  const rowOf = useOfferRows(now);
  const opener = useOpenOffer();
  const removal = useRemoveOffer();
  const rows = pages.items.map(rowOf);
  const chosen = rows.find((row) => row.id === selectedId);
  // Sur ordinateur, le détail n'est jamais vide.
  const selected = chosen ?? (isWide ? rows[0] : undefined) ?? null;
  const error = removal.error ?? opener.error;

  // 7. Contrat rendu à la vue
  return {
    isLoading: query.isLoading,
    isError: query.isError && !query.data,
    error: query.error,
    isRetrying: query.isFetching,
    retry: () => void query.refetch(),
    isBusy: query.isFetching && !query.isLoading,
    isEmpty: !!query.data && offers.length === 0,
    isWide,
    filters,
    pagination: pages.pagination,
    rows,
    selected,
    select: (offerId: string) => setSelectedId(offerId),
    closeDetail: () => setSelectedId(null),
    openingId: opener.openingId,
    open: opener.open,
    removal: {
      ...removal,
      ask: (offerId: string) => {
        setSelectedId(null);
        removal.ask(offerId);
      },
    },
    errorMessage: error ? applicationsErrorMessage(error, formatMessage) : null,
    searchHref: candidatePaths.findOffers(),
    addHref: candidatePaths.newOffer,
  };
}

export type MyOffersPageBehavior = ReturnType<typeof useMyOffersPage>;
