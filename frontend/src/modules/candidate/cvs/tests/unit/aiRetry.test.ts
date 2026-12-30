import { afterEach, beforeEach, describe, expect, it } from "vitest";

import { aiRequestStorage } from "../../infra/storage/aiRequestStorage";
import { aiJobRetryTarget, type AiJob } from "../../models/AiJob";
import { aiRequestCost, tailoredRetryRequest } from "../../models/aiRetry";
import { improvementFailure } from "../../models/cvImprovement";

class MemoryStorage {
  private readonly values = new Map<string, string>();
  getItem = (key: string) => this.values.get(key) ?? null;
  setItem = (key: string, value: string) => void this.values.set(key, value);
}

const original = globalThis.localStorage;
beforeEach(() => {
  globalThis.localStorage = new MemoryStorage() as unknown as Storage;
});
afterEach(() => {
  globalThis.localStorage = original;
});

const translation = {
  kind: "translation",
  sourceCvId: null,
  language: "en",
} as const;

describe("Les demandes à l'IA gardées sur l'appareil", () => {
  it("garde une demande et la relit par l'id de son résultat", () => {
    aiRequestStorage.remember("cv-1", translation);

    expect(aiRequestStorage.read("cv-1")).toEqual(translation);
    expect(aiRequestStorage.read("cv-2")).toBeNull();
  });

  it("ne garde que les 20 dernières", () => {
    for (let index = 0; index <= 20; index++)
      aiRequestStorage.remember(`cv-${index}`, translation);

    expect(aiRequestStorage.read("cv-0")).toBeNull();
    expect(aiRequestStorage.read("cv-1")).toEqual(translation);
    expect(aiRequestStorage.read("cv-20")).toEqual(translation);
  });

  it("continue sans rien garder quand le stockage est en panne", () => {
    const broken = () => {
      throw new Error("quota");
    };
    globalThis.localStorage = {
      getItem: broken,
      setItem: broken,
    } as unknown as Storage;

    expect(() => aiRequestStorage.remember("cv-1", translation)).not.toThrow();
    expect(aiRequestStorage.read("cv-1")).toBeNull();
  });
});

describe("Relancer un CV adapté ou une traduction en échec", () => {
  const adaptation = {
    kind: "tailoring",
    offerId: "offer-1",
    language: "en",
    letterTone: "modern",
  } as const;

  it("refait la demande gardée", () => {
    expect(
      tailoredRetryRequest(
        { isTranslation: false, offerId: "offer-1" },
        adaptation,
        "fr",
      ),
    ).toEqual(adaptation);
    expect(
      tailoredRetryRequest(
        { isTranslation: true, offerId: null },
        translation,
        "fr",
      ),
    ).toEqual(translation);
  });

  it("sans demande gardée, adapte à la même offre dans la langue par défaut", () => {
    expect(
      tailoredRetryRequest(
        { isTranslation: false, offerId: "offer-1" },
        null,
        "fr",
      ),
    ).toEqual({ kind: "tailoring", offerId: "offer-1", language: "fr" });
  });

  it("sans demande gardée, ne devine pas une traduction", () => {
    expect(
      tailoredRetryRequest(
        { isTranslation: true, offerId: "offer-1" },
        null,
        "fr",
      ),
    ).toBeNull();
  });

  it("annonce le prix de la demande", () => {
    expect(aiRequestCost(translation)).toBe(2);
    expect(aiRequestCost(adaptation)).toBe(4);
    expect(
      aiRequestCost({ kind: "tailoring", offerId: "o", language: "fr" }),
    ).toBe(3);
  });
});

describe("Ce que « Réessayer » refait", () => {
  const job = (kind: AiJob["kind"]): AiJob => ({
    id: "job-1",
    kind,
    status: "failed",
    errorCode: "AI_FAILED",
  });

  it("ramène à l'écran qui relance la tâche", () => {
    expect(aiJobRetryTarget(job("cv.import"))).toBe("import");
    expect(aiJobRetryTarget(job("photo.retouch"))).toBe("retouch");
    expect(aiJobRetryTarget(job("cv.compose"))).toBeNull();
    expect(aiJobRetryTarget(undefined)).toBeNull();
  });

  it("ne repaie pas une amélioration réussie dont la lecture a échoué", () => {
    expect(improvementFailure("succeeded", true)).toBe("read");
    expect(improvementFailure("failed", false)).toBe("job");
    expect(improvementFailure("pending", false)).toBeNull();
  });
});
