import { describe, expect, it } from "vitest";

import { creditsApi } from "@/modules/candidate/credits/infra/api/creditsApi";
import { FakeCreditsReadGateway } from "@/modules/candidate/credits/tests/unit/FakeCreditsReadGateway";
import HttpException from "@/shared/exceptions/HttpException";
import { createTestStore } from "@/shared/test-utils/createTestStore";

import { jobSearchesApi } from "../../infra/api/jobSearchesApi";
import { jobSearchesErrorMessage } from "../../infra/ui/jobSearchesErrorMessage";
import {
  JobSearchesFactory,
  type FoundOfferApiDto,
  type JobSearchApiDto,
} from "../../infra/repo/factory/JobSearchesFactory";
import {
  alertSearchOf,
  chosenJob,
  chosenTown,
  daysAgo,
  groupOffers,
  httpsUrl,
  isUncompared,
  jobInSentence,
  jobSearchPollingInterval,
  missingCredits,
  ofJobInFrench,
  partialRefund,
  readyTailoredCvs,
  searchPhase,
  type FoundOffer,
  type JobSearch,
} from "../../models/JobSearch";
import { openFoundOfferAsync } from "../../usecases/open-found-offer/OpenFoundOfferAsync";
import { rankOffersAsync } from "../../usecases/rank-offers/RankOffersAsync";
import { requestJobSearchAsync } from "../../usecases/request-job-search/RequestJobSearchAsync";
import { searchElsewhereAsync } from "../../usecases/search-elsewhere/SearchElsewhereAsync";
import {
  FakeCitiesReadGateway,
  FakeJobSearchesReadGateway,
  FakeJobSearchesWriteGateway,
  NOWHERE_ELSE,
} from "./FakeJobSearchesGateways";

const offer = (overrides: Partial<FoundOffer> = {}): FoundOffer => ({
  id: "r1",
  title: "Assistant comptable",
  company: "Groupe Wouri",
  location: "Douala",
  isRemote: false,
  excerpt: "",
  isShort: false,
  url: "https://exemple.cm/a",
  isResidentsOnly: false,
  postedOn: "2026-12-20",
  level: "close",
  reason: "",
  isOpened: false,
  ...overrides,
});

const search = (overrides: Partial<JobSearch> = {}): JobSearch => ({
  id: "s1",
  job: "Aide-comptable",
  town: "Douala",
  countryCode: "CM",
  isRemote: false,
  from: null,
  to: null,
  requestedOffers: 10,
  price: 5,
  refundedCredits: 0,
  tailoredCvId: null,
  status: "ready",
  errorCode: null,
  requestedAt: "2026-12-25T08:00:00Z",
  offers: [offer()],
  ranking: "done",
  elsewhere: NOWHERE_ELSE,
  ...overrides,
});

const command = {
  searchId: "s1",
  idempotencyKey: "cle-1",
  job: "Aide-comptable",
  countryCode: "CM",
  town: "Douala",
  offers: 10,
  isElsewhere: false,
  isRemote: false,
  from: null,
  to: null,
  language: "fr" as const,
  tailoredCvId: null,
};

describe("UC-096 : ce qu'on cherche", () => {
  it("R4 : le champ libre l'emporte sur la puce, sinon le premier métier", () => {
    const jobs = ["Aide-comptable", "Caissière"];
    expect(chosenJob("  Magasinier ", "Caissière", jobs)).toBe("Magasinier");
    expect(chosenJob("", "Caissière", jobs)).toBe("Caissière");
    expect(chosenJob("", "Disparu", jobs)).toBe("Aide-comptable");
    expect(chosenJob("", null, [])).toBe("");
  });

  it("R4 : « tout le pays » reste choisi, sinon la première ville", () => {
    expect(chosenTown("", "", ["Douala"])).toBe("");
    expect(chosenTown("", null, ["Douala"])).toBe("Douala");
    expect(chosenTown("Kribi", "", ["Douala"])).toBe("Kribi");
    expect(chosenTown("", null, [])).toBe("");
  });

  it("R1 : dit ce qui manque, rien tant que le solde est inconnu", () => {
    expect(missingCredits(1, 2)).toBe(1);
    expect(missingCredits(5, 2)).toBe(0);
    expect(missingCredits(undefined, 2)).toBe(0);
  });

  it("part seulement d'un CV adapté prêt, le plus récent d'abord", () => {
    const cards = [
      { id: "a", status: "ready", createdAt: "2026-12-01" },
      { id: "b", status: "failed", createdAt: "2026-12-03" },
      { id: "c", status: "ready", createdAt: "2026-12-02" },
    ];
    expect(readyTailoredCvs(cards)?.map((cv) => cv.id)).toEqual(["c", "a"]);
    expect(readyTailoredCvs(undefined)).toBeUndefined();
  });

  it("écrit le métier dans la phrase, avec l'élision", () => {
    expect(ofJobInFrench("Aide-comptable")).toBe("d’aide-comptable");
    expect(ofJobInFrench("Caissière")).toBe("de caissière");
    expect(jobInSentence("RH généraliste")).toBe("RH généraliste");
  });
});

describe("UC-096 : les offres trouvées", () => {
  it("R6 : très proches, proches, éloignées, dans l'ordre reçu", () => {
    const groups = groupOffers([
      offer({ id: "1", level: "far" }),
      offer({ id: "2", level: "very_close" }),
      offer({ id: "3", level: "close", postedOn: "2026-12-01" }),
      offer({ id: "4", level: "close", postedOn: "2026-12-24" }),
    ]);
    expect(groups.map((group) => group.level)).toEqual([
      "very_close",
      "close",
      "far",
    ]);
    expect(groups[1]?.offers.map((found) => found.id)).toEqual(["3", "4"]);
  });

  it("sans niveau : un seul groupe, par date, les sans date à la fin", () => {
    const offers = [
      offer({ id: "1", level: null, postedOn: null }),
      offer({ id: "2", level: null, postedOn: "2026-12-10" }),
      offer({ id: "3", level: null, postedOn: "2026-12-22" }),
    ];
    const [group] = groupOffers(offers);
    expect(group?.level).toBe("unranked");
    expect(group?.offers.map((found) => found.id)).toEqual(["3", "2", "1"]);
    expect(isUncompared(search({ offers }))).toBe(true);
    expect(isUncompared(search())).toBe(false);
    // Le tri est en route, ou se relance : il a son propre message.
    expect(isUncompared(search({ offers, ranking: "running" }))).toBe(false);
    expect(isUncompared(search({ offers, ranking: "failed" }))).toBe(false);
  });

  it("R7 : l'âge d'une annonce en jours, rien sans date", () => {
    expect(daysAgo("2026-12-22", "2026-12-25")).toBe(3);
    expect(daysAgo("2026-12-26", "2026-12-25")).toBe(0);
    expect(daysAgo(null, "2026-12-25")).toBeNull();
  });

  it("n'accepte que les liens en https", () => {
    expect(httpsUrl("https://exemple.cm")).toBe("https://exemple.cm");
    expect(httpsUrl("javascript:alert(1)")).toBeNull();
    expect(httpsUrl("http://exemple.cm")).toBeNull();
  });

  it("R3 : distingue rien trouvé d'une panne", () => {
    const failed = { status: "failed" as const, offers: [] };
    expect(searchPhase({ ...failed, errorCode: "NO_JOB_FOUND" })).toBe("none");
    expect(searchPhase({ ...failed, errorCode: "AI_FAILED" })).toBe("failed");
    expect(searchPhase(search())).toBe("ready");
    expect(searchPhase(search({ status: "searching" }))).toBe("searching");
  });

  it("UC-103 : une alerte ne reprend qu'une recherche faite sur place, au pays du compte", () => {
    const search = {
      job: "Comptable",
      town: "Douala",
      countryCode: "CM",
      isRemote: false,
    };
    expect(alertSearchOf(search, "CM")).toEqual({
      job: "Comptable",
      town: "Douala",
    });
    expect(alertSearchOf(search, "SN")).toBeNull();
    expect(alertSearchOf(search, undefined)).toBeNull();
    expect(alertSearchOf({ ...search, isRemote: true }, "CM")).toBeNull();
    expect(alertSearchOf({ ...search, countryCode: "" }, "CM")).toBeNull();
  });

  it("R11 : relit toutes les 2 s tant qu'il se passe quelque chose", () => {
    expect(jobSearchPollingInterval(undefined)).toBe(2000);
    expect(jobSearchPollingInterval(search({ status: "searching" }))).toBe(
      2000,
    );
    expect(jobSearchPollingInterval(search({ ranking: "running" }))).toBe(2000);
    expect(
      jobSearchPollingInterval(
        search({ elsewhere: { ...NOWHERE_ELSE, state: "running" } }),
      ),
    ).toBe(2000);
    expect(jobSearchPollingInterval(search())).toBe(0);
    expect(jobSearchPollingInterval(search({ status: "failed" }))).toBe(0);
  });

  it("UC-112 R2 : dit ce qui est rendu ; « ailleurs » le dit à sa façon", () => {
    const less = search({ price: 1, refundedCredits: 4 });
    expect(partialRefund(less)).toEqual({
      found: 1,
      requested: 10,
      taken: 1,
      refunded: 4,
    });
    expect(partialRefund(search())).toBeNull();
    expect(
      partialRefund({
        ...less,
        elsewhere: { ...NOWHERE_ELSE, state: "done" },
      }),
    ).toBeNull();
  });
});

describe("UC-096 : la Factory", () => {
  const options = new FakeJobSearchesReadGateway().options;
  const dto: FoundOfferApiDto = {
    ...offer(),
    url: "javascript:alert(1)",
    level: "autre",
  };
  const searchDto: JobSearchApiDto = {
    ...search(),
    status: "nouveau",
    offers: [dto],
    ranking: "autre",
    elsewhere: { ...NOWHERE_ELSE, state: "autre", reopensOn: null },
  };

  it("UC-121 R10 : garde le jour où la recherche rouvre, rien s'il est inconnu", () => {
    const elsewhere = { isOpen: false, reopensOn: "2027-01-24" };
    expect(
      JobSearchesFactory.optionsFromApi({ ...options, elsewhere }).elsewhere,
    ).toEqual(elsewhere);
    expect(
      JobSearchesFactory.optionsFromApi({
        ...options,
        elsewhere: { isOpen: false, reopensOn: null },
      }).elsewhere.reopensOn,
    ).toBeNull();
  });

  it("absorbe l'inconnu et écarte un lien non https", () => {
    const result = JobSearchesFactory.fromApi(searchDto);
    expect(result.status).toBe("searching");
    expect(result.offers[0]?.level).toBeNull();
    expect(result.offers[0]?.url).toBeNull();
    // Une étape inconnue ne fait pas relire sans fin.
    expect([result.ranking, result.elsewhere.state]).toEqual(["none", "none"]);
  });

  it("UC-112 R11 : envoie le métier, le lieu, le nombre et les critères", () => {
    expect(
      JobSearchesFactory.toRequestApi({ ...command, job: " Caissière " }),
    ).toEqual({
      id: "s1",
      job: "Caissière",
      countryCode: "CM",
      town: "Douala",
      offers: 10,
      isRemote: false,
      from: null,
      to: null,
      language: "fr",
      tailoredCvId: null,
      isElsewhere: false,
    });
  });

  it("UC-112 R6 : les deux dates, ou aucune", () => {
    const sent = JobSearchesFactory.toRequestApi({
      ...command,
      from: "2026-12-01",
    });
    expect([sent.from, sent.to]).toEqual([null, null]);
  });

  it("garde seulement les noms du fichier des villes", () => {
    expect(JobSearchesFactory.citiesFromApi(["Douala", 3, null])).toEqual([
      "Douala",
    ]);
    expect(JobSearchesFactory.citiesFromApi({})).toEqual([]);
  });

  it("ajoute le CV adapté aux choix seulement s'il y en a un", () => {
    expect(
      JobSearchesFactory.toOptionsQuery({
        language: "fr",
        tailoredCvId: null,
      }),
    ).toBe("language=fr");
    expect(
      JobSearchesFactory.toOptionsQuery({
        language: "en",
        tailoredCvId: "cv-1",
      }),
    ).toBe("language=en&tailoredCvId=cv-1");
  });
});

function setup() {
  const read = new FakeJobSearchesReadGateway();
  const write = new FakeJobSearchesWriteGateway();
  const credits = new FakeCreditsReadGateway();
  const { store, dispatch } = createTestStore({
    candidate: {
      jobSearches: {
        jobSearchesReadGateway: read,
        jobSearchesWriteGateway: write,
      },
      credits: { creditsReadGateway: credits },
    },
  });
  return { read, write, credits, store, dispatch };
}

const settle = () => new Promise((resolve) => setTimeout(resolve, 0));

describe("UC-096 : les écritures et le cache", () => {
  it("envoie la demande avec sa clé d'idempotence", async () => {
    const { write, dispatch } = setup();

    const response = await dispatch(requestJobSearchAsync(command)).unwrap();

    expect(write.requests).toEqual([command]);
    expect(write.requests[0]?.idempotencyKey).toBe("cle-1");
    expect(response).toMatchObject({ search: { id: "s1" }, isReused: false });
  });

  it("R10 : rend la recherche déjà faite, sans crédit", async () => {
    const { write, dispatch } = setup();
    write.reusedSearchId = "ancienne";

    const response = await dispatch(requestJobSearchAsync(command)).unwrap();

    expect(response).toMatchObject({
      search: { id: "ancienne" },
      isReused: true,
    });
  });

  it("rend le code du refus", async () => {
    const { write, dispatch } = setup();
    write.refusal = new HttpException({
      status: 422,
      message: "Refus",
      code: "JOB_SEARCH_DAILY_LIMIT",
    });

    await expect(
      dispatch(requestJobSearchAsync(command)).unwrap(),
    ).rejects.toMatchObject({ code: "JOB_SEARCH_DAILY_LIMIT" });
  });

  it("une recherche demandée relit la liste et le solde", async () => {
    const { read, credits, store, dispatch } = setup();
    await store.dispatch(jobSearchesApi.endpoints.listMyJobSearches.initiate());
    await store.dispatch(creditsApi.endpoints.getMyCredits.initiate());
    const before = credits.calls;

    await dispatch(requestJobSearchAsync(command));
    await settle();

    expect(read.calls.list).toBe(2);
    expect(credits.calls).toBe(before + 1);
  });

  it("une recherche finie relit le solde ; en cours, non", async () => {
    const { read, credits, store } = setup();
    read.searches.set("s1", search({ status: "searching", offers: [] }));
    await store.dispatch(creditsApi.endpoints.getMyCredits.initiate());
    const before = credits.calls;
    const reading = store.dispatch(
      jobSearchesApi.endpoints.getMyJobSearch.initiate("s1"),
    );
    await reading;
    await settle();
    expect(credits.calls).toBe(before);

    read.searches.set(
      "s1",
      search({ status: "failed", errorCode: "NO_JOB_FOUND", offers: [] }),
    );
    await reading.refetch();
    await settle();

    expect(credits.calls).toBe(before + 1);
  });

  it("UC-121 R6 : le solde n'est relu qu'une fois tout arrivé", async () => {
    const { read, credits, store } = setup();
    read.searches.set("s1", search({ ranking: "running" }));
    await store.dispatch(creditsApi.endpoints.getMyCredits.initiate());
    const before = credits.calls;
    const reading = store.dispatch(
      jobSearchesApi.endpoints.getMyJobSearch.initiate("s1"),
    );
    await reading;
    await settle();
    expect(credits.calls).toBe(before);

    read.searches.set("s1", search());
    await reading.refetch();
    await settle();
    expect(credits.calls).toBe(before + 1);
  });

  it("UC-121 R8 : chercher ailleurs relit la recherche et le solde", async () => {
    const { read, write, credits, store, dispatch } = setup();
    read.searches.set("s1", search());
    await store.dispatch(creditsApi.endpoints.getMyCredits.initiate());
    await store.dispatch(
      jobSearchesApi.endpoints.getMyJobSearch.initiate("s1"),
    );
    await settle();
    const before = { credits: credits.calls, search: read.calls.search };

    await dispatch(
      searchElsewhereAsync({ searchId: "s1", idempotencyKey: "cle-2" }),
    ).unwrap();
    await settle();

    expect(write.elsewhere).toEqual([
      { searchId: "s1", idempotencyKey: "cle-2" },
    ]);
    expect(read.calls.search).toBe(before.search + 1);
    expect(credits.calls).toBeGreaterThan(before.credits);
  });

  it("UC-121 R6 : relancer le tri relit la recherche", async () => {
    const { read, write, store, dispatch } = setup();
    read.searches.set("s1", search({ ranking: "failed" }));
    await store.dispatch(
      jobSearchesApi.endpoints.getMyJobSearch.initiate("s1"),
    );

    await dispatch(
      rankOffersAsync({ searchId: "s1", idempotencyKey: "cle-3" }),
    ).unwrap();
    await settle();

    expect(write.ranked).toHaveLength(1);
    expect(read.calls.search).toBe(2);
  });

  it("R8 : une offre ouverte relit sa recherche", async () => {
    const { read, write, store, dispatch } = setup();
    read.searches.set("s1", search());
    await store.dispatch(
      jobSearchesApi.endpoints.getMyJobSearch.initiate("s1"),
    );

    const response = await dispatch(
      openFoundOfferAsync({ searchId: "s1", resultId: "r1" }),
    ).unwrap();
    await settle();

    expect(response.offerId).toBe("r1");
    expect(write.opened).toEqual([{ searchId: "s1", resultId: "r1" }]);
    expect(read.calls.search).toBe(2);
  });
});

describe("UC-112 R4 : les villes d'un pays", () => {
  it("se lisent une fois par pays", async () => {
    const cities = new FakeCitiesReadGateway();
    const { store } = createTestStore({
      candidate: { jobSearches: { citiesReadGateway: cities } },
    });
    const read = () =>
      store.dispatch(jobSearchesApi.endpoints.listCities.initiate("CM"));

    expect((await read()).data).toEqual(["Douala", "Yaoundé"]);
    await read();

    expect(cities.calls).toEqual(["CM"]);
  });
});

describe("UC-096 : les limites de recherche", () => {
  it.each([
    "JOB_SEARCH_MONTHLY_LIMIT",
    "JOB_SEARCH_EMPTY_LIMIT",
    "JOB_SEARCH_NOTHING_NEW",
    "JOB_SEARCH_BUSY",
  ])("explique le refus %s", (code) => {
    expect(
      jobSearchesErrorMessage({ kind: "server", code }, ({ id }) => id),
    ).toBe(`jobSearches.errors.${code}`);
  });
});
