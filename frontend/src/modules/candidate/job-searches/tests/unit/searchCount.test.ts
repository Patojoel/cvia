import { describe, expect, it } from "vitest";

import { createTestStore } from "@/shared/test-utils/createTestStore";

import { jobSearchesApi } from "../../infra/api/jobSearchesApi";
import {
  JobSearchesFactory,
  type JobSearchCountApiDto,
} from "../../infra/repo/factory/JobSearchesFactory";
import { isSearchClosed, reachedLimit } from "../../models/JobSearch";
import { priceFor } from "../../models/SearchChoices";
import { canCount, countPhase, purchaseOf } from "../../models/SearchCount";
import { longestPeriod, periodDates } from "../../models/SearchPeriod";
import { requestJobSearchAsync } from "../../usecases/request-job-search/RequestJobSearchAsync";
import {
  countOf,
  FakeJobSearchesReadGateway,
  FakeJobSearchesWriteGateway,
} from "./FakeJobSearchesGateways";

const ELSEWHERE = {
  isOpen: true,
  reopensOn: null,
  offers: 10,
  maxCredits: 5,
};
const CLOSED = {
  isOpen: false,
  reopensOn: "2027-01-24",
  offers: 0,
  maxCredits: 0,
};
const TARIFF = countOf().prices;

describe("UC-121 R1 à R4 : ce qui attend le candidat", () => {
  it("R1 : assez d'offres, ou quelques-unes", () => {
    expect(countPhase(countOf({ offers: 38 }))).toBe("enough");
    expect(countPhase(countOf({ offers: 10 }))).toBe("enough");
    expect(countPhase(countOf({ offers: 9 }))).toBe("few");
    expect(countPhase(countOf({ offers: 1 }))).toBe("few");
  });

  it("R3 : le prix de ce qui sera donné", () => {
    const fourteen = countOf({
      offers: 14,
      prices: [
        { offers: 10, credits: 5 },
        { offers: 14, credits: 7 },
      ],
    });
    expect(purchaseOf(fourteen, 10)).toMatchObject({
      offers: 10,
      credits: 5,
      kind: "exact",
      isElsewhere: false,
    });
    // Qui voulait 20 offres prend les 14.
    expect(purchaseOf(fourteen, 20)).toMatchObject({ offers: 14, credits: 7 });
    expect(
      purchaseOf(
        countOf({ offers: 6, prices: [{ offers: 6, credits: 3 }] }),
        10,
      ),
    ).toMatchObject({ offers: 6, credits: 3 });
  });

  it("R3 : le nombre gardé la dernière fois ne coûte jamais plus cher", () => {
    expect(priceFor(TARIFF, 14)).toEqual({ offers: 10, credits: 5 });
    expect(priceFor(TARIFF, 20)).toEqual({ offers: 20, credits: 10 });
  });

  it("R4 : zéro offre, rien à payer sauf chercher ailleurs", () => {
    const none = countOf({ offers: 0, prices: [], elsewhere: ELSEWHERE });
    expect(countPhase(none)).toBe("none");
    expect(purchaseOf(none, 20)).toEqual({
      offers: 10,
      credits: 5,
      kind: "most",
      isElsewhere: true,
    });
    expect(purchaseOf({ ...none, elsewhere: CLOSED }, 20)).toBeNull();
  });

  it("R13 : tout ce qui existe est déjà à lui", () => {
    const known = countOf({
      offers: 0,
      prices: [],
      previousSearchId: "hier",
      elsewhere: CLOSED,
    });
    expect(countPhase(known)).toBe("known");
    expect(purchaseOf(known, 10)).toBeNull();
  });
});

describe("UC-121 R9 et R10 : pays non prêts", () => {
  it("R9 : le nombre n'est pas connu, le prix est un maximum", () => {
    const unprepared = countOf({
      isReady: false,
      offers: 0,
      elsewhere: ELSEWHERE,
    });
    expect(countPhase(unprepared)).toBe("unprepared");
    expect(purchaseOf(unprepared, 20)).toEqual({
      offers: 20,
      credits: 10,
      kind: "most",
      isElsewhere: false,
    });
  });

  it("R10 : budget épuisé, rien ne s'achète", () => {
    const closed = countOf({ isReady: false, offers: 0, elsewhere: CLOSED });
    expect(countPhase(closed)).toBe("closed");
    expect(purchaseOf(closed, 10)).toBeNull();
  });

  it("R10 : la recherche entière ne ferme que sans aucun pays prêt", () => {
    const elsewhere = { isOpen: false, reopensOn: null };
    expect(isSearchClosed({ readyCountries: [], elsewhere })).toBe(true);
    expect(isSearchClosed({ readyCountries: ["CM"], elsewhere })).toBe(false);
    expect(
      isSearchClosed({
        readyCountries: [],
        elsewhere: { ...elsewhere, isOpen: true },
      }),
    ).toBe(false);
  });
});

describe("UC-121 : les bornes", () => {
  it("R14 : la limite atteinte se dit avant de payer", () => {
    const left = { remainingSearches: 1, remainingOffers: 4 };
    expect(reachedLimit(undefined)).toBeNull();
    expect(reachedLimit(left)).toBeNull();
    expect(reachedLimit({ ...left, remainingSearches: 0 })).toBe(
      "JOB_SEARCH_DAILY_LIMIT",
    );
    expect(reachedLimit({ ...left, remainingOffers: 0 })).toBe(
      "JOB_SEARCH_MONTHLY_LIMIT",
    );
  });

  it("UC-121 R14 : une recherche ailleurs qui dépasse les 300 offres est refusée avant de payer", () => {
    const left = { remainingSearches: 3, remainingOffers: 12 };

    expect(reachedLimit(left, { offers: 10, kind: "most" })).toBeNull();
    expect(reachedLimit(left, { offers: 20, kind: "most" })).toBe(
      "JOB_SEARCH_MONTHLY_LIMIT",
    );
    expect(reachedLimit(left, { offers: 20, kind: "exact" })).toBeNull();
  });

  it("R1 : on compte à partir de deux lettres", () => {
    expect([" ", "R", " RH "].map(canCount)).toEqual([false, false, true]);
  });

  it("R4 : aussi loin qu'on peut remonter, 60 jours", () => {
    expect(periodDates(longestPeriod("2026-12-28"), "2026-12-28")).toEqual({
      from: "2026-10-29",
      to: "2026-12-28",
    });
  });
});

describe("UC-121 R1 : la lecture du compte", () => {
  const query = {
    job: " Comptable ",
    countryCode: "CM",
    town: " Douala ",
    isRemote: false,
    from: "2026-12-01",
    to: null,
  };

  it("part sans espaces, avec les deux dates ou aucune", () => {
    expect(JobSearchesFactory.toCountApi(query)).toEqual({
      job: "Comptable",
      countryCode: "CM",
      town: "Douala",
      isRemote: false,
      from: null,
      to: null,
    });
  });

  it("relit ce que l'API compte", () => {
    const dto: JobSearchCountApiDto = countOf({ elsewhere: ELSEWHERE });
    expect(JobSearchesFactory.countFromApi(dto)).toEqual(dto);
  });

  it("ne recompte pas pour rien, mais recompte après un achat (R12)", async () => {
    const read = new FakeJobSearchesReadGateway();
    const { store, dispatch } = createTestStore({
      candidate: {
        jobSearches: {
          jobSearchesReadGateway: read,
          jobSearchesWriteGateway: new FakeJobSearchesWriteGateway(),
        },
      },
    });
    const count = () =>
      store.dispatch(jobSearchesApi.endpoints.countOffers.initiate(query));
    await count();
    await count();
    expect(read.counted).toHaveLength(1);

    await dispatch(
      requestJobSearchAsync({
        ...query,
        searchId: "s1",
        idempotencyKey: "cle-1",
        offers: 10,
        isElsewhere: false,
        language: "fr",
        tailoredCvId: null,
      }),
    ).unwrap();
    await new Promise((resolve) => setTimeout(resolve, 0));

    expect(read.counted).toHaveLength(2);
  });
});
