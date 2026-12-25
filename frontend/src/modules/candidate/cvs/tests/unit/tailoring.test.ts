import { describe, expect, it } from "vitest";

import { createTestStore } from "@/shared/test-utils/createTestStore";

import { cvsApi } from "../../infra/api/cvsApi";
import { tailoredCvsApi } from "../../infra/api/tailoredCvsApi";
import { TailoredCvsFactory } from "../../infra/repo/factory/TailoredCvsFactory";
import { emptyCvDocument, type CvDocument } from "../../models/CvDocument";
import {
  comparisonPollingInterval,
  foundDemands,
  isAnswerComplete,
  neverDemands,
  pendingDemands,
  questionsToAsk,
  shouldCompare,
  statementFor,
  type OfferComparison,
  type OfferDemand,
} from "../../models/OfferComparison";
import {
  countChanges,
  currentStage,
  keepOriginals,
  presentChanges,
  reasonOf,
  type TailoringChange,
} from "../../models/Tailoring";
import { answerOfferQuestionsAsync } from "../../usecases/answer-offer-questions/AnswerOfferQuestionsAsync";
import {
  FakeTailoredCvsReadGateway,
  FakeTailoredCvsWriteGateway,
} from "./FakeTailoredCvsGateways";

const demand = (overrides: Partial<OfferDemand> = {}): OfferDemand => ({
  label: "Déclarations fiscales",
  foundIn: null,
  foundAt: "",
  question: "Avez-vous déjà préparé une déclaration de TVA ?",
  statement: "Préparation des déclarations de TVA",
  helpStatement: "Participation aux déclarations de TVA",
  ...overrides,
});

const comparison = (
  overrides: Partial<OfferComparison> = {},
): OfferComparison => ({
  status: "ready",
  demands: [
    demand({
      label: "Facturation",
      foundIn: "experience",
      foundAt: "Cabinet Mbarga",
    }),
    demand(),
    demand({ label: "Paie" }),
  ],
  answers: [],
  places: ["Cabinet Mbarga"],
  isFar: false,
  score: null,
  ...overrides,
});

describe("UC-068 : l'offre comparée au CV", () => {
  it("R1 : se lance seule la première fois et après un changement, pas après un échec", () => {
    expect(shouldCompare(comparison({ status: "none" }))).toBe(true);
    expect(shouldCompare(comparison({ status: "outdated" }))).toBe(true);
    expect(shouldCompare(comparison({ status: "failed" }))).toBe(false);
    expect(shouldCompare(undefined)).toBe(false);
    expect(
      comparisonPollingInterval(comparison({ status: "comparing" })),
    ).toBeGreaterThan(0);
    expect(comparisonPollingInterval(comparison())).toBe(0);
  });

  it("R5, R6 : un oui passe dans « Déjà dans votre CV », un jamais n'est plus demandé", () => {
    const answered = comparison({
      answers: [
        {
          demand: "Déclarations fiscales",
          level: "some",
          place: "Cabinet Mbarga",
        },
        { demand: "Paie", level: "never", place: "" },
      ],
    });

    expect(foundDemands(answered).map((found) => found.label)).toEqual([
      "Facturation",
      "Déclarations fiscales",
    ]);
    expect(pendingDemands(answered)).toEqual([]);
    expect(neverDemands(answered).map((never) => never.label)).toEqual([
      "Paie",
    ]);
  });

  it("demande ce qui n'a pas de réponse, puis les « jamais » à revoir", () => {
    expect(
      questionsToAsk(comparison()).map((question) => question.label),
    ).toEqual(["Déclarations fiscales", "Paie"]);
    const allNever = comparison({
      answers: [
        { demand: "Déclarations fiscales", level: "never", place: "" },
        { demand: "Paie", level: "never", place: "" },
      ],
    });
    expect(questionsToAsk(allNever)).toHaveLength(2);
  });

  it("R3, R4 : la phrase suit le niveau, et un oui dit où", () => {
    expect(statementFor(demand(), "often")).toBe(
      "Préparation des déclarations de TVA",
    );
    expect(statementFor(demand(), "some")).toBe(
      "Participation aux déclarations de TVA",
    );
    expect(statementFor(demand(), "never")).toBe("");
    expect(isAnswerComplete(undefined)).toBe(false);
    expect(isAnswerComplete({ level: "often", place: null })).toBe(false);
    expect(isAnswerComplete({ level: "often", place: "" })).toBe(true);
    expect(isAnswerComplete({ level: "never", place: null })).toBe(true);
  });

  it("répondre relit la comparaison et le CV global", async () => {
    const read = new FakeTailoredCvsReadGateway();
    const write = new FakeTailoredCvsWriteGateway();
    const { dispatch } = createTestStore({
      candidate: {
        cvs: { tailoredCvsReadGateway: read, tailoredCvsWriteGateway: write },
      },
    });
    read.comparisons.set("offer-1", comparison());
    dispatch(tailoredCvsApi.endpoints.getMyOfferComparison.initiate("offer-1"));
    dispatch(cvsApi.endpoints.getMyGlobalCv.initiate());
    await new Promise((resolve) => setTimeout(resolve, 0));

    await dispatch(
      answerOfferQuestionsAsync({
        offerId: "offer-1",
        answers: [{ demand: "Paie", level: "never", place: "", statement: "" }],
      }),
    ).unwrap();
    await new Promise((resolve) => setTimeout(resolve, 0));

    expect(write.answers).toHaveLength(1);
    expect(read.calls.comparison).toBe(2);
  });
});

const original: CvDocument = {
  ...emptyCvDocument(),
  identity: { ...emptyCvDocument().identity, headline: "Comptable" },
  summary: "Personne sérieuse.",
  experiences: [
    {
      title: "Aide-comptable",
      company: "Cabinet Mbarga",
      city: "Douala",
      start: "2022",
      end: "",
      missions: ["je faisais les factures", "je classais les pièces"],
    },
  ],
  skills: ["Excel", "Sage"],
};

const tailored: CvDocument = {
  ...original,
  identity: { ...original.identity, headline: "Assistant comptable" },
  experiences: [
    {
      ...original.experiences[0]!,
      missions: [
        "Saisie des factures clients",
        "Participation aux déclarations de TVA",
        "Classement des pièces",
      ],
    },
  ],
  skills: ["Sage", "Excel"],
};

const change = (overrides: Partial<TailoringChange>): TailoringChange => ({
  section: "mission",
  entry: 0,
  before: [],
  after: [],
  demand: null,
  answer: null,
  ...overrides,
});

const headline = change({
  section: "headline",
  before: ["Comptable"],
  after: ["Assistant comptable"],
});
const invoices = change({
  before: ["je faisais les factures"],
  after: ["Saisie des factures clients"],
  demand: "Facturation",
});
const taxes = change({
  after: ["Participation aux déclarations de TVA"],
  answer: "some",
});
const skills = change({
  section: "skills",
  before: ["Excel", "Sage"],
  after: ["Sage", "Excel"],
});

describe("UC-069 : ce qui a changé", () => {
  it("R11 : garder l'ancien remet le texte, retirer enlève la ligne ajoutée", () => {
    const kept = keepOriginals(tailored, original, [
      headline,
      invoices,
      taxes,
      skills,
    ]);

    expect(kept.identity.headline).toBe("Comptable");
    expect(kept.experiences[0]?.missions).toEqual([
      "je faisais les factures",
      "Classement des pièces",
    ]);
    expect(kept.skills).toEqual(["Excel", "Sage"]);
    // Sans refus, rien ne bouge.
    expect(keepOriginals(tailored, original, [])).toBe(tailored);
  });

  it("un changement repris ou réécrit depuis n'est plus montré", () => {
    const all = [headline, invoices, taxes, skills];
    expect(presentChanges(tailored, all)).toHaveLength(4);
    expect(
      presentChanges(keepOriginals(tailored, original, [invoices]), all),
    ).toEqual([headline, taxes, skills]);
  });

  it("R10 : chaque changement dit pourquoi, et se compte par partie", () => {
    expect(reasonOf(invoices)).toEqual({
      kind: "demand",
      demand: "Facturation",
    });
    expect(reasonOf(taxes)).toEqual({ kind: "answer", level: "some" });
    expect(reasonOf(headline)).toEqual({ kind: "title" });
    expect(reasonOf(skills)).toEqual({ kind: "order" });
    expect(countChanges([headline, invoices, taxes, skills])).toEqual([
      { group: "top", total: 1, added: 0 },
      { group: "experience", total: 2, added: 1 },
      { group: "skills", total: 1, added: 0 },
    ]);
  });

  it("R9 : l'étape affichée suit celles qui sont finies", () => {
    expect(currentStage([])).toBe("profile");
    expect(currentStage(["profile"])).toBe("experiences");
    expect(currentStage(["profile", "experiences", "skills"])).toBe("review");
  });

  it("une valeur inconnue de l'API devient une valeur sûre", () => {
    const read = TailoredCvsFactory.comparisonFromApi({
      status: "nouveau",
      demands: [
        {
          label: "Sage",
          foundIn: "certificats",
          foundAt: "",
          question: "",
          statement: "",
          helpStatement: "",
        },
      ],
      answers: [{ demand: "Paie", level: "peut-être", place: "" }],
      places: [],
      isFar: false,
      score: null,
    });

    expect(read.status).toBe("failed");
    expect(read.demands[0]?.foundIn).toBe("summary");
    expect(read.answers).toEqual([]);
  });
});
