import { describe, expect, it } from "vitest";

import { createTestStore } from "@/shared/test-utils/createTestStore";

import { creditsApi } from "../../../credits/infra/api/creditsApi";
import { FakeCreditsReadGateway } from "../../../credits/tests/unit/FakeCreditsReadGateway";
import { TailoredCvsFactory } from "../../infra/repo/factory/TailoredCvsFactory";
import { emptyCvDocument, type CvDocument } from "../../models/CvDocument";
import { tailoredCvBadge } from "../../models/TailoredCv";
import {
  canAffordTranslation,
  cvLanguageOf,
  inOfferLanguageFirst,
  translationTargets,
} from "../../models/translation";
import { requestCvTranslationAsync } from "../../usecases/request-cv-translation/RequestCvTranslationAsync";
import { FakeTailoredCvsWriteGateway } from "./FakeTailoredCvsGateways";

const written = (summary: string, missions: string[] = []): CvDocument => ({
  ...emptyCvDocument(),
  summary,
  experiences: missions.length
    ? [
        {
          title: "",
          company: "",
          city: "",
          start: "",
          end: "",
          missions,
        },
      ]
    : [],
});

const flush = () => new Promise((resolve) => setTimeout(resolve, 0));

describe("Traduire un CV (UC-097)", () => {
  it("reconnaît la langue d'un CV à ses petits mots, comme l'API", () => {
    expect(
      cvLanguageOf(written("Comptable avec des années dans la paie")),
    ).toBe("fr");
    expect(cvLanguageOf(written("", ["Handled the books for the team"]))).toBe(
      "en",
    );
    expect(cvLanguageOf(written("Comptable"))).toBeNull();
  });

  it("propose la langue que le CV n'a pas, les deux si on ne sait pas", () => {
    expect(translationTargets("fr")).toEqual(["en"]);
    expect(translationTargets("en")).toEqual(["fr"]);
    expect(translationTargets(null)).toEqual(["en", "fr"]);
  });

  it("demande 2 crédits", () => {
    expect(canAffordTranslation(2)).toBe(true);
    expect(canAffordTranslation(1)).toBe(false);
    expect(canAffordTranslation(undefined)).toBe(false);
  });

  it("met d'abord le CV dans la langue de l'offre", () => {
    const cards = [
      { id: "en", language: "en" as const },
      { id: "fr", language: "fr" as const },
    ];
    expect(inOfferLanguageFirst(cards, "fr").map((c) => c.id)).toEqual([
      "fr",
      "en",
    ]);
  });

  it("lit une traduction du CV global : sans offre, avec sa langue", () => {
    const card = TailoredCvsFactory.cardFromApi({
      id: "cv-2",
      offerId: null,
      title: "Comptable (EN)",
      status: "ready",
      scoreAfter: null,
      createdAt: "2026-12-25T08:00:00Z",
      language: "en",
      isTranslation: true,
    });

    expect(card).toMatchObject({
      offerId: null,
      language: "en",
      isTranslation: true,
    });
    expect(tailoredCvBadge(card)).toEqual({
      kind: "language",
      tone: "neutral",
      language: "en",
    });
  });

  it("envoie la demande puis relit le solde", async () => {
    const write = new FakeTailoredCvsWriteGateway();
    const credits = new FakeCreditsReadGateway();
    const { store, dispatch } = createTestStore({
      candidate: {
        cvs: { tailoredCvsWriteGateway: write },
        credits: { creditsReadGateway: credits },
      },
    });
    let reads = 0;
    const read = credits.getMyCredits.bind(credits);
    credits.getMyCredits = () => {
      reads++;
      return read();
    };
    const subscription = store.dispatch(
      creditsApi.endpoints.getMyCredits.initiate(),
    );
    await subscription;

    await dispatch(
      requestCvTranslationAsync({
        translationId: "cv-2",
        sourceCvId: null,
        language: "en",
        idempotencyKey: "key-1",
      }),
    ).unwrap();
    await flush();

    expect(write.translations).toHaveLength(1);
    expect(reads).toBe(2);
    subscription.unsubscribe();
  });
});
