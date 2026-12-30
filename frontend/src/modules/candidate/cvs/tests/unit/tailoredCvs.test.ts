import { describe, expect, it } from "vitest";

import { createTestStore } from "@/shared/test-utils/createTestStore";

import { tailoredCvsApi } from "../../infra/api/tailoredCvsApi";
import { emptyCvDocument } from "../../models/CvDocument";
import {
  canAffordTailor,
  hasCvForOffer,
  isTailoredTitleValid,
  TAILORED_POLL_MS,
  tailoredPollingInterval,
  type TailoredCv,
  type TailoredCvCard,
  latestTailoredCvs,
  scoreTone,
  tailoredCvBadge,
} from "../../models/TailoredCv";
import { deleteTailoredCvAsync } from "../../usecases/delete-tailored-cv/DeleteTailoredCvAsync";
import { renameTailoredCvAsync } from "../../usecases/rename-tailored-cv/RenameTailoredCvAsync";
import { requestTailoredCvAsync } from "../../usecases/request-tailored-cv/RequestTailoredCvAsync";
import {
  FakeTailoredCvsReadGateway,
  FakeTailoredCvsWriteGateway,
} from "./FakeTailoredCvsGateways";

const tailored = (overrides: Partial<TailoredCv> = {}): TailoredCv => ({
  id: "cv-1",
  offerId: "offer-1",
  isTranslation: false,
  title: "Comptable · Sotrac",
  status: "ready",
  errorCode: null,
  document: emptyCvDocument(),
  language: "fr",
  steps: [],
  original: null,
  changes: [],
  askedLinks: [],
  version: 1,
  createdAt: "2026-12-23T08:00:00Z",
  ...overrides,
});

const card = (overrides: Partial<TailoredCvCard> = {}): TailoredCvCard => ({
  id: "cv-1",
  offerId: "offer-1",
  language: "fr",
  isTranslation: false,
  title: "Comptable · Sotrac",
  status: "ready",
  scoreAfter: 75,
  createdAt: "2026-12-23T08:00:00Z",
  ...overrides,
});

const flush = () => new Promise((resolve) => setTimeout(resolve, 0));

function setup() {
  const read = new FakeTailoredCvsReadGateway();
  const write = new FakeTailoredCvsWriteGateway();
  const { store, dispatch } = createTestStore({
    candidate: {
      cvs: { tailoredCvsReadGateway: read, tailoredCvsWriteGateway: write },
    },
  });
  return { store, dispatch, read, write };
}

describe("CV adapté : règles (UC-060, UC-061)", () => {
  it("se relit toutes les 2 s tant qu'il est en génération, plus après", () => {
    expect(tailoredPollingInterval(undefined)).toBe(TAILORED_POLL_MS);
    expect(tailoredPollingInterval(tailored({ status: "generating" }))).toBe(
      TAILORED_POLL_MS,
    );
    expect(tailoredPollingInterval(tailored())).toBe(0);
    expect(tailoredPollingInterval(tailored({ status: "failed" }))).toBe(0);
  });

  it("R10 : annonce un CV déjà fait pour la même offre", () => {
    expect(hasCvForOffer([card()], "offer-1")).toBe(true);
    expect(hasCvForOffer([card()], "offer-2")).toBe(false);
    expect(hasCvForOffer(undefined, "offer-1")).toBe(false);
  });

  it("R1 : 3 crédits au moins pour générer", () => {
    expect(canAffordTailor(3)).toBe(true);
    expect(canAffordTailor(2)).toBe(false);
    expect(canAffordTailor(undefined)).toBe(false);
  });

  it("UC-061 R2 : un nom de 1 à 60 caractères, bords ignorés", () => {
    expect(isTailoredTitleValid("  Comptable  ")).toBe(true);
    expect(isTailoredTitleValid("   ")).toBe(false);
    expect(isTailoredTitleValid("a".repeat(60))).toBe(true);
    expect(isTailoredTitleValid("a".repeat(61))).toBe(false);
  });
});

describe("CV adapté : lectures et écritures", () => {
  it("lit un CV adapté, et refuse celui qui n'existe pas", async () => {
    const { store, dispatch, read } = setup();
    read.cvs.set("cv-1", tailored());

    await dispatch(tailoredCvsApi.endpoints.getMyTailoredCv.initiate("cv-1"));
    await dispatch(tailoredCvsApi.endpoints.getMyTailoredCv.initiate("cv-x"));

    const state = store.getState();
    expect(
      tailoredCvsApi.endpoints.getMyTailoredCv.select("cv-1")(state).data
        ?.title,
    ).toBe("Comptable · Sotrac");
    expect(
      tailoredCvsApi.endpoints.getMyTailoredCv.select("cv-x")(state).error,
    ).toMatchObject({ kind: "notFound", code: "TAILORED_CV_NOT_FOUND" });
  });

  it("une demande envoie l'offre, la langue et la clé, puis relit la liste", async () => {
    const { dispatch, read, write } = setup();
    const list = dispatch(
      tailoredCvsApi.endpoints.listMyTailoredCvs.initiate(),
    );
    await list;
    expect(read.calls.list).toBe(1);

    const response = await dispatch(
      requestTailoredCvAsync({
        tailoredCvId: "cv-2",
        offerId: "offer-1",
        language: "en",
        idempotencyKey: "key-1",
      }),
    ).unwrap();
    await flush();

    expect(response.tailoredCvId).toBe("cv-2");
    expect(write.requests[0]).toMatchObject({
      offerId: "offer-1",
      language: "en",
      idempotencyKey: "key-1",
    });
    expect(read.calls.list).toBe(2);
    list.unsubscribe();
  });

  it("renommer envoie la version lue et relit le CV", async () => {
    const { dispatch, read, write } = setup();
    read.cvs.set("cv-1", tailored({ version: 4 }));
    const sub = dispatch(
      tailoredCvsApi.endpoints.getMyTailoredCv.initiate("cv-1"),
    );
    await sub;
    const before = read.calls.cv;

    await dispatch(
      renameTailoredCvAsync({
        tailoredCvId: "cv-1",
        version: 4,
        title: "Banque",
      }),
    ).unwrap();
    await flush();

    expect(write.renames[0]).toEqual({
      tailoredCvId: "cv-1",
      version: 4,
      title: "Banque",
    });
    expect(read.calls.cv).toBeGreaterThan(before);
    sub.unsubscribe();
  });

  it("supprimer relit la liste de Mes CV", async () => {
    const { dispatch, read, write } = setup();
    read.cards = [card()];
    const list = dispatch(
      tailoredCvsApi.endpoints.listMyTailoredCvs.initiate(),
    );
    await list;

    await dispatch(deleteTailoredCvAsync({ tailoredCvId: "cv-1" })).unwrap();
    await flush();

    expect(write.deletions).toEqual([{ tailoredCvId: "cv-1" }]);
    expect(read.calls.list).toBe(2);
    list.unsubscribe();
  });
});

describe("Étiquette et récents des CV adaptés", () => {
  const card = (id: string, day: string): TailoredCvCard => ({
    id,
    offerId: `offer-${id}`,
    language: "fr",
    isTranslation: false,
    title: id,
    status: "ready",
    scoreAfter: 80,
    createdAt: `2026-12-${day}T10:00:00Z`,
  });

  it("UC-094 R9 : un CV prêt sans score dit « à venir », jamais 0", () => {
    const pending = {
      status: "ready",
      scoreAfter: null,
      offerId: "offer-1",
      language: "fr",
    } as const;

    expect(tailoredCvBadge(pending)).toEqual({
      kind: "pending",
      tone: "neutral",
    });
  });

  it("dit la préparation, l'échec ou le score", () => {
    const base = {
      scoreAfter: 84,
      offerId: "offer-1",
      language: "fr",
    } as const;

    expect(tailoredCvBadge({ ...base, status: "generating" })).toEqual({
      kind: "generating",
      tone: "info",
    });
    expect(tailoredCvBadge({ ...base, status: "failed" })).toEqual({
      kind: "failed",
      tone: "danger",
    });
    expect(tailoredCvBadge({ ...base, status: "ready" })).toEqual({
      kind: "score",
      tone: "success",
      score: 84,
    });
  });

  it("met en vert un score de 70 ou plus, en orange en dessous", () => {
    expect(scoreTone(70)).toBe("success");
    expect(scoreTone(69)).toBe("warning");
  });

  it("garde les 3 CV adaptés les plus récents, quel que soit l'ordre reçu", () => {
    const cards = [
      card("a", "15"),
      card("b", "20"),
      card("c", "12"),
      card("d", "17"),
    ];

    expect(latestTailoredCvs(cards).map(({ id }) => id)).toEqual([
      "b",
      "d",
      "a",
    ]);
    expect(latestTailoredCvs(undefined)).toEqual([]);
  });
});
