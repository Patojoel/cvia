import { describe, expect, it, vi } from "vitest";

import { createTestStore } from "@/shared/test-utils/createTestStore";
import HttpException from "@/shared/exceptions/HttpException";

import { cvsApi } from "../../infra/api/cvsApi";
import { tailoredCvsApi } from "../../infra/api/tailoredCvsApi";
import { CvsFactory } from "../../infra/repo/factory/CvsFactory";
import { TailoredCvsFactory } from "../../infra/repo/factory/TailoredCvsFactory";
import {
  demandMark,
  offerReview,
  scorePhase,
  scorePollingInterval,
  shouldRequestScore,
  sortedParts,
  tailoringReview,
  weakSections,
  yearsAndMonths,
  SCORE_POLL_MS,
  type OfferScore,
  type ScoreDemand,
} from "../../models/scores";
import { editGlobalCvAsync } from "../../usecases/edit-global-cv/EditGlobalCvAsync";
import { requestGlobalCvScoreAsync } from "../../usecases/request-global-cv-score/RequestGlobalCvScoreAsync";
import { requestTailoredCvScoreAsync } from "../../usecases/request-tailored-cv-score/RequestTailoredCvScoreAsync";
import { emptyCvDocument } from "../../models/CvDocument";
import { FakeCvsReadGateway } from "./FakeCvsReadGateway";
import { FakeCvsWriteGateway } from "./FakeCvsWriteGateway";
import {
  FakeTailoredCvsReadGateway,
  FakeTailoredCvsWriteGateway,
} from "./FakeTailoredCvsGateways";

const demand = (overrides: Partial<ScoreDemand> = {}): ScoreDemand => ({
  label: "Excel",
  isEssential: false,
  level: "absent",
  proof: "",
  foundIn: null,
  ...overrides,
});

const score = (overrides: Partial<OfferScore> = {}): OfferScore => ({
  value: 64,
  parts: [
    { code: "demands", points: 34, max: 70 },
    { code: "experience", points: 20, max: 20 },
    { code: "diploma", points: 5, max: 10 },
  ],
  demands: [
    demand({ level: "partial", foundIn: "skills", proof: "Excel" }),
    demand({
      label: "Sage",
      isEssential: true,
      level: "proven",
      proof: "Factures clients sur Sage",
      foundIn: "experience",
    }),
    demand({ label: "Paie" }),
  ],
  experience: { askedYears: 2, months: 30 },
  diploma: { askedLevel: 2, askedField: "comptabilité", proof: "BTS" },
  ...overrides,
});

const settle = () => new Promise((resolve) => setTimeout(resolve, 0));

describe("UC-094, UC-095 : quand demander et relire le score", () => {
  it("se demande quand il manque ou que le CV a changé, pas après un échec", () => {
    expect(shouldRequestScore("none")).toBe(true);
    expect(shouldRequestScore("outdated")).toBe(true);
    expect(shouldRequestScore("computing")).toBe(false);
    expect(shouldRequestScore("ready")).toBe(false);
    expect(shouldRequestScore("failed")).toBe(false);
  });

  it("se relit toutes les 2 s seulement pendant le calcul", () => {
    expect(scorePollingInterval("computing")).toBe(SCORE_POLL_MS);
    expect(scorePollingInterval("ready")).toBe(0);
    expect(scorePollingInterval(undefined)).toBe(0);
  });

  it("R9 : échec, limite du jour, calcul en cours ou prêt", () => {
    const base = { refusalCode: null, hasError: false };
    expect(scorePhase({ ...base, status: "ready" })).toBe("ready");
    expect(scorePhase({ ...base, status: "outdated" })).toBe("computing");
    expect(scorePhase({ ...base, status: "failed" })).toBe("unavailable");
    expect(
      scorePhase({
        ...base,
        status: "outdated",
        refusalCode: "CV_SCORE_DAILY_LIMIT",
      }),
    ).toBe("limit");
    expect(scorePhase({ ...base, status: undefined, hasError: true })).toBe(
      "unavailable",
    );
  });
});

describe("UC-094 : ce que le CV prouve", () => {
  it("R3 : une compétence listée est « seulement citée », ailleurs « en partie »", () => {
    expect(demandMark({ level: "partial", foundIn: "skills" })).toBe("listed");
    expect(demandMark({ level: "partial", foundIn: "summary" })).toBe("listed");
    expect(demandMark({ level: "partial", foundIn: "experience" })).toBe(
      "partial",
    );
  });

  it("sépare ce qui est à renforcer de ce qui est prouvé, essentiel d'abord", () => {
    const review = offerReview(score());

    expect(review.proven.map((row) => row.key)).toEqual([
      "demand:Sage",
      "experience",
    ]);
    // La demande absente reste dans « à préciser » ; le diplôme à moitié est à renforcer.
    expect(review.toStrengthen.map((row) => row.key)).toEqual([
      "demand:Excel",
      "diploma",
    ]);
  });

  it("R7 : ce qui a monté après l'adaptation, et ce qui bloque encore", () => {
    const after = score({
      demands: [
        demand({
          level: "proven",
          foundIn: "experience",
          proof: "Excel chaque jour",
        }),
        demand({
          label: "Sage",
          level: "proven",
          foundIn: "experience",
        }),
        demand({ label: "Paie" }),
      ],
    });

    const { gains, blockers } = tailoringReview(score(), after);

    expect(gains.map((row) => row.key)).toEqual(["demand:Excel"]);
    expect(blockers.map((row) => row.key)).toEqual(["demand:Paie", "diploma"]);
    expect(tailoringReview(null, null)).toEqual({ gains: [], blockers: [] });
  });

  it("les mois d'expérience se disent en années et mois", () => {
    expect(yearsAndMonths(30)).toEqual({ years: 2, months: 6 });
  });

  it("un niveau et un statut inconnus de l'API deviennent des valeurs sûres", () => {
    const read = TailoredCvsFactory.scoreFromApi({
      status: "nouveau",
      lastValue: null,
      before: null,
      after: {
        value: 10,
        parts: [{ code: "autre", points: 1, max: 1 }],
        demands: [
          {
            label: "Sage",
            foundIn: "",
            foundAt: "",
            question: "",
            statement: "",
            helpStatement: "",
            level: "peut-être",
          },
        ],
        experience: null,
        diploma: null,
      },
    });

    expect(read.status).toBe("failed");
    expect(read.after?.parts).toEqual([]);
    expect(read.after?.demands[0]).toMatchObject({
      level: "absent",
      foundIn: null,
    });
  });
});

describe("UC-095 : le CV global", () => {
  it("les parties qui coûtent le plus de points d'abord", () => {
    expect(
      sortedParts([
        { code: "contact", points: 10, max: 10 },
        { code: "summary", points: 6, max: 15 },
        { code: "missions", points: 8, max: 30 },
      ]).map((part) => part.code),
    ).toEqual(["missions", "summary", "contact"]);
  });

  it("R13 : les sections à ouvrir, sans doublon ; un code inconnu reste lisible", () => {
    const read = CvsFactory.globalCvScoreFromApi({
      status: "ready",
      lastValue: 59,
      value: 59,
      parts: [],
      weaknesses: [
        { code: "LINE_VAGUE", section: "experiences", text: "Les factures" },
        { code: "NO_FIGURES", section: "experiences", text: "" },
        { code: "NOUVEAU", section: "inconnue", text: "" },
      ],
    });

    expect(weakSections(read.weaknesses)).toEqual(["experiences"]);
    expect(read.weaknesses[2]).toMatchObject({ code: "other", section: null });
  });

  it("R14 : un enregistrement relit la note", async () => {
    const read = new FakeCvsReadGateway();
    const { store, dispatch } = createTestStore({
      candidate: {
        cvs: {
          cvsReadGateway: read,
          cvsWriteGateway: new FakeCvsWriteGateway(),
        },
      },
    });
    store.dispatch(cvsApi.endpoints.getMyGlobalCvScore.initiate());
    await vi.waitFor(() => expect(read.calls.score).toBe(1));

    await dispatch(
      editGlobalCvAsync({ document: emptyCvDocument(), version: 0 }),
    ).unwrap();

    await vi.waitFor(() => expect(read.calls.score).toBe(2));
  });

  it("demander la note la relit ; la limite du jour garde son code", async () => {
    const read = new FakeCvsReadGateway();
    const write = new FakeCvsWriteGateway();
    const { store, dispatch } = createTestStore({
      candidate: { cvs: { cvsReadGateway: read, cvsWriteGateway: write } },
    });
    store.dispatch(cvsApi.endpoints.getMyGlobalCvScore.initiate());
    await vi.waitFor(() => expect(read.calls.score).toBe(1));

    await dispatch(requestGlobalCvScoreAsync()).unwrap();
    await vi.waitFor(() => expect(read.calls.score).toBe(2));

    write.scoreError = new HttpException({
      status: 422,
      message: "Unprocessable",
      code: "CV_SCORE_DAILY_LIMIT",
    });
    const refused = await dispatch(requestGlobalCvScoreAsync());
    await settle();

    expect(refused.payload).toMatchObject({ code: "CV_SCORE_DAILY_LIMIT" });
    expect(read.calls.score).toBe(2);
  });
});

describe("UC-094 : le score d'un CV adapté", () => {
  it("demander le calcul relit le score ; prêt, il relit la liste des CV", async () => {
    const read = new FakeTailoredCvsReadGateway();
    const write = new FakeTailoredCvsWriteGateway();
    const { store, dispatch } = createTestStore({
      candidate: {
        cvs: {
          tailoredCvsReadGateway: read,
          tailoredCvsWriteGateway: write,
        },
      },
    });
    store.dispatch(tailoredCvsApi.endpoints.listMyTailoredCvs.initiate());
    store.dispatch(
      tailoredCvsApi.endpoints.getMyTailoredCvScore.initiate("cv-1"),
    );
    await vi.waitFor(() => expect(read.calls.score).toBe(1));

    read.scores.set("cv-1", {
      status: "ready",
      lastValue: 68,
      before: score(),
      after: score({ value: 68 }),
    });
    await dispatch(
      requestTailoredCvScoreAsync({ tailoredCvId: "cv-1" }),
    ).unwrap();

    await vi.waitFor(() => expect(read.calls.score).toBe(2));
    await vi.waitFor(() => expect(read.calls.list).toBe(2));
    expect(write.scoreRequests).toEqual([{ tailoredCvId: "cv-1" }]);
  });
});
