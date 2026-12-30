import { useState } from "react";

import { useCountryName } from "@/lib/i18n/hooks/useCountryName";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useLanguage } from "@/lib/i18n/hooks/useLanguage";

import { countryGroups, sortByName } from "../../../models/Countries";
import type { JobSearchOptions } from "../../../models/JobSearch";
import {
  effectiveCountry,
  pickCountry,
  setRemote,
  townList,
  type SearchChoices,
} from "../../../models/SearchChoices";
import { useListCitiesQuery } from "../../api/jobSearchesApi";
import { searchChoicesStorage } from "../../storage/searchChoicesStorage";

/** La valeur de « Partout » et de « Toutes les villes » dans les listes. */
export const EVERYWHERE = "*";

const NONE: string[] = [];

/** UC-112 R3 à R5 : le pays, la ville et « à distance », gardés sur le téléphone. */
export function useSearchPlace(options: JobSearchOptions | undefined) {
  // 1. Outils
  const { formatMessage } = useI18n();
  const { locale } = useLanguage();
  const countryName = useCountryName();

  // 3. État local
  const [choices, setChoices] = useState(searchChoicesStorage.read);
  const [isCountryOpen, setCountryOpen] = useState(false);
  const [isTownOpen, setTownOpen] = useState(false);

  // 5. Dérivées (la liste des villes dépend du pays retenu)
  const accountCountry = options?.countryCode ?? "";
  const countryCode = effectiveCountry(choices, accountCountry);
  const isWorld = countryCode === "";

  // 4. Lectures
  const citiesQuery = useListCitiesQuery(countryCode, {
    skip: isWorld || !options,
  });
  const cities = citiesQuery.isError ? NONE : (citiesQuery.currentData ?? NONE);

  // 6. Actions
  const change = (next: SearchChoices) => {
    setChoices(next);
    searchChoicesStorage.write(next);
  };

  const worldwide = formatMessage({ id: "jobSearches.place.worldwide" });
  const allTowns = formatMessage({ id: "jobSearches.form.allTowns" });

  // 7. Contrat
  return {
    countryCode,
    town: isWorld ? "" : choices.town,
    isRemote: choices.isRemote,
    offers: choices.offers,
    setOffers: (offers: number) => change({ ...choices, offers }),
    setRemote: (isRemote: boolean) => change(setRemote(choices, isRemote)),
    countryLabel: isWorld ? worldwide : countryName(countryCode),
    isCountryOpen,
    setCountryOpen,
    countryValue: isWorld ? EVERYWHERE : countryCode,
    countryGroups: [
      ...(choices.isRemote
        ? [
            {
              key: "world",
              items: [{ value: EVERYWHERE, label: worldwide }],
            },
          ]
        : []),
      ...countryGroups(accountCountry).map((group) => ({
        key: group.key,
        label: formatMessage({ id: `jobSearches.countries.${group.key}` }),
        items: sortByName(group.codes, countryName, locale).map((code) => ({
          value: code,
          label: countryName(code),
        })),
      })),
    ],
    pickCountry: (value: string) => {
      change(
        pickCountry(choices, value === EVERYWHERE ? "" : value, accountCountry),
      );
      setCountryOpen(false);
    },
    hasTown: !isWorld,
    townLabel: choices.town || allTowns,
    isTownOpen,
    setTownOpen,
    townValue: choices.town || EVERYWHERE,
    towns: townList(
      options?.towns ?? NONE,
      cities,
      countryCode === accountCountry,
    ),
    allTowns,
    isLoadingCities: citiesQuery.isFetching && cities.length === 0,
    hasNoCityList: citiesQuery.isError,
    pickTown: (value: string) => {
      change({ ...choices, town: value === EVERYWHERE ? "" : value });
      setTownOpen(false);
    },
    writeTown: (town: string) => change({ ...choices, town }),
  };
}

export type SearchPlaceBehavior = ReturnType<typeof useSearchPlace>;
