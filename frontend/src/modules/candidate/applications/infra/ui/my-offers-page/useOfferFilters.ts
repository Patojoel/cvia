import { useState } from "react";
import { useSearchParams } from "react-router-dom";

import { useCountryName } from "@/lib/i18n/hooks/useCountryName";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useLanguage } from "@/lib/i18n/hooks/useLanguage";
import type { DaySelection } from "@/shared/utils/calendar";

import { sortByName } from "../../../../job-searches/models/Countries";
import { boundsFor } from "../../../../job-searches/models/SearchPeriod";
import { usePeriodLabel } from "../../../../job-searches/infra/ui/components/usePeriodLabel";
import {
  activeFilterCount,
  boardView,
  countriesOf,
  NO_FILTERS,
  PERIOD_FILTERS,
  readFilters,
  writeFilters,
  type MyOffer,
  type OfferFilters,
} from "../../../models/MyOffer";

/** UC-113 R4 : les filtres, gardés dans l'adresse pour survivre au retour. */
export function useOfferFilters(offers: readonly MyOffer[], today: string) {
  // 1. Paramètres et outils
  const [params, setParams] = useSearchParams();
  const { formatMessage } = useI18n();
  const { locale } = useLanguage();
  const countryName = useCountryName();
  const periodLabel = usePeriodLabel();
  const filters = readFilters(params);

  // 3. État local. La ville s'écrit d'abord ici : la frappe ne saute pas.
  const [isOpen, setOpen] = useState(false);
  const [city, setCity] = useState(filters.city);

  // 4. Valeurs dérivées
  const view = boardView(offers, filters, today);
  const present = countriesOf(offers);
  if (filters.country && !present.includes(filters.country))
    present.push(filters.country);
  const bounds = boundsFor(today);
  // Une candidature gardée peut venir d'une annonce plus ancienne.
  const oldest = offers.reduce(
    (min, offer) =>
      offer.postedOn && offer.postedOn < min ? offer.postedOn : min,
    bounds.min,
  );
  const activeCount = activeFilterCount(filters);

  // 5. Actions
  const change = (next: Partial<OfferFilters>) =>
    setParams(writeFilters({ ...filters, ...next }, params), { replace: true });
  const clear = () => {
    setCity("");
    setParams(writeFilters(NO_FILTERS, params), { replace: true });
  };

  // 7. Contrat
  return {
    filters,
    offers: view.offers,
    counts: view.counts,
    activeCount,
    hasAny: activeCount > 0 || filters.step !== "all",
    chooseStep: (step: OfferFilters["step"]) => change({ step }),
    clear,
    sheet: {
      isOpen,
      open: () => {
        setCity(filters.city);
        setOpen(true);
      },
      setOpen,
      country: filters.country,
      countries: sortByName(present, countryName, locale).map((code) => ({
        code,
        name: countryName(code),
      })),
      chooseCountry: (country: string) => change({ country }),
      city,
      writeCity: (value: string) => {
        setCity(value);
        change({ city: value });
      },
      period: filters.period,
      periods: PERIOD_FILTERS.map((period) => ({
        period,
        label: formatMessage({ id: `myOffers.period.${period}` }),
      })),
      choosePeriod: (period: OfferFilters["period"]) =>
        change({ period, from: "", to: "" }),
      dates: filters.from
        ? { from: filters.from, to: filters.to || null }
        : null,
      datesText: filters.from
        ? periodLabel(filters.from, filters.to || filters.from).text
        : "",
      chooseDates: ({ from, to }: DaySelection) =>
        change({ from, to: to ?? "" }),
      bounds: { min: oldest, max: bounds.max },
      isRemote: filters.isRemote,
      setRemote: (isRemote: boolean) => change({ isRemote }),
      resultCount: view.offers.length,
      canClear: activeCount > 0,
      clear,
    },
  };
}

export type OfferFiltersBehavior = ReturnType<typeof useOfferFilters>;
