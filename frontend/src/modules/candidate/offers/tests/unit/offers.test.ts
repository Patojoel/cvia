import { describe, expect, it, vi } from "vitest";

import { api } from "@/app/store/api";
import HttpException from "@/shared/exceptions/HttpException";
import { createTestStore } from "@/shared/test-utils/createTestStore";

import { offersApi } from "../../infra/api/offersApi";
import {
  OffersFactory,
  type JobOfferApiDto,
} from "../../infra/repo/factory/OffersFactory";
import {
  filledSheetRows,
  isDeadlinePassed,
  matchLevel,
  offerPollingInterval,
  offerEmployer,
  OFFER_POLL_MS,
  type JobOffer,
  type JobOfferSheet,
} from "../../models/JobOffer";
import {
  linesOf,
  offerImageProblem,
  offerLinkProblem,
  offerTextProblem,
  OFFER_IMAGE_MAX_BYTES,
  OFFER_TEXT_MAX,
  canPasteBlockedOffer,
  pastedOfferText,
  sourceTabOf,
  submittedLinkOf,
} from "../../models/offerInput";
import { correctJobOfferSheetAsync } from "../../usecases/correct-job-offer-sheet/CorrectJobOfferSheetAsync";
import { submitJobOfferAsync } from "../../usecases/submit-job-offer/SubmitJobOfferAsync";
import { FakeOffersReadGateway } from "./FakeOffersReadGateway";
import { FakeOffersWriteGateway } from "./FakeOffersWriteGateway";

const sheet: JobOfferSheet = {
  title: "Comptable",
  company: "Sotrac",
  location: "Douala",
  contractType: "cdi",
  missions: ["Tenir la comptabilité"],
  skills: ["Sage", "Excel"],
  education: "",
  experience: "3 ans",
  language: "fr",
  deadline: "2027-01-15",
};

const offer = (overrides: Partial<JobOffer> = {}): JobOffer => ({
  id: "offer-1",
  source: "text",
  status: "ready",
  errorCode: null,
  sheet,
  version: 1,
  createdAt: "2026-12-23T09:00:00Z",
  ...overrides,
});

describe("UC-050 à UC-052 : ce que le candidat donne", () => {
  it("R1 : l'onglet Lien est ouvert par défaut, un onglet inconnu aussi", () => {
    expect(sourceTabOf(null)).toBe("link");
    expect(sourceTabOf("text")).toBe("text");
    expect(sourceTabOf("pdf")).toBe("link");
  });

  it("R2 : un texte de 100 à 15 000 caractères, espaces du bord ignorés", () => {
    expect(offerTextProblem("   ")).toBe("empty");
    expect(offerTextProblem("a".repeat(99))).toBe("tooShort");
    expect(offerTextProblem(` ${"a".repeat(100)} `)).toBeNull();
    expect(offerTextProblem("a".repeat(15_001))).toBe("tooLong");
  });

  it("R3 : une image JPG, PNG ou WEBP de 10 Mo au plus", () => {
    expect(offerImageProblem({ type: "image/png", size: 1000 })).toBeNull();
    expect(offerImageProblem({ type: "application/pdf", size: 1000 })).toBe(
      "type",
    );
    expect(
      offerImageProblem({
        type: "image/webp",
        size: OFFER_IMAGE_MAX_BYTES + 1,
      }),
    ).toBe("size");
  });

  it("R4 : une page copiée en entier est nettoyée et coupée à la limite", () => {
    expect(pastedOfferText("  Menu \r\n\n\n\n  Comptable  ")).toBe(
      "Menu\n\nComptable",
    );
    const long = pastedOfferText("a".repeat(OFFER_TEXT_MAX + 500));
    expect(offerTextProblem(long)).toBeNull();
    expect(long).toHaveLength(OFFER_TEXT_MAX);
  });

  it("R4 : le collage direct est proposé quand le site a bloqué la lecture du lien", () => {
    expect(canPasteBlockedOffer("link", "JOB_OFFER_LINK_UNREADABLE")).toBe(
      true,
    );
    expect(canPasteBlockedOffer("link", "AI_UNAVAILABLE")).toBe(false);
    expect(canPasteBlockedOffer("text", "NOT_A_JOB_OFFER")).toBe(false);
  });

  it("R4 : seul un lien web donné par le candidat peut être rouvert", () => {
    expect(submittedLinkOf({ link: "https://www.emploi.cm/offre/1" })).toBe(
      "https://www.emploi.cm/offre/1",
    );
    expect(submittedLinkOf({ link: "javascript:alert(1)" })).toBeNull();
    expect(submittedLinkOf({ link: 42 })).toBeNull();
    expect(submittedLinkOf(null)).toBeNull();
  });

  it("R4 : un lien web en http ou https, le reste refusé avant l'envoi", () => {
    expect(offerLinkProblem("")).toBe("empty");
    expect(offerLinkProblem("https://emploi.cm/offres/42")).toBeNull();
    expect(offerLinkProblem("emploi.cm/offres")).toBe("invalid");
    expect(offerLinkProblem("ftp://emploi.cm")).toBe("invalid");
    expect(offerLinkProblem("javascript:alert(1)")).toBe("invalid");
  });

  it("envoie la commande au gateway et rend l'offre à suivre", async () => {
    const write = new FakeOffersWriteGateway();
    const store = createTestStore({
      candidate: { offers: { offersWriteGateway: write } },
    });

    const response = await store
      .dispatch(
        submitJobOfferAsync({
          offerId: "offer-1",
          source: "link",
          url: "https://emploi.cm/42",
        }),
      )
      .unwrap();

    expect(response).toEqual({ offerId: "offer-1", jobId: "job-1" });
    expect(write.submitted).toHaveLength(1);
  });

  it("R6 : un refus garde son code pour que l'écran dise quoi faire", async () => {
    const write = new FakeOffersWriteGateway();
    write.submitAnswer = async () => {
      throw new HttpException({
        status: 422,
        message: "x",
        code: "JOB_OFFER_DAILY_LIMIT",
      });
    };
    const store = createTestStore({
      candidate: { offers: { offersWriteGateway: write } },
    });

    const result = await store.dispatch(
      submitJobOfferAsync({
        offerId: "offer-1",
        source: "text",
        text: "x".repeat(200),
      }),
    );

    expect(submitJobOfferAsync.rejected.match(result)).toBe(true);
    expect(result.payload).toMatchObject({ code: "JOB_OFFER_DAILY_LIMIT" });
  });
});

describe("UC-050 R7 : la lecture en tâche de fond", () => {
  it("relit l'offre tant qu'elle est en lecture, puis s'arrête", () => {
    expect(offerPollingInterval(undefined)).toBe(OFFER_POLL_MS);
    expect(
      offerPollingInterval(offer({ status: "reading", sheet: null })),
    ).toBe(OFFER_POLL_MS);
    expect(offerPollingInterval(offer())).toBe(0);
    expect(offerPollingInterval(offer({ status: "failed", sheet: null }))).toBe(
      0,
    );
  });

  it("lit l'offre par le gateway injecté", async () => {
    const read = new FakeOffersReadGateway();
    read.offers.set("offer-1", offer());
    const store = createTestStore({
      candidate: { offers: { offersReadGateway: read } },
    });

    const result = await store.dispatch(
      offersApi.endpoints.getMyJobOffer.initiate("offer-1"),
    );

    expect(result.data?.sheet?.company).toBe("Sotrac");
    expect(read.calls.offer).toBe(1);
  });

  it("convertit la réponse de l'API, et rend sûre une valeur inconnue", () => {
    const dto: JobOfferApiDto = {
      id: "offer-1",
      source: "fax",
      status: "ready",
      errorCode: null,
      sheet: {
        ...sheet,
        contractType: "portage",
        language: "de",
        missions: [],
        skills: [],
      },
      version: 2,
      createdAt: "2026-12-23T09:00:00Z",
    };

    const converted = OffersFactory.fromApi(dto);

    expect(converted.source).toBe("other");
    expect(converted.sheet?.contractType).toBe("other");
    expect(converted.sheet?.language).toBe("fr");
  });
});

describe("UC-053 : la fiche", () => {
  it("R1 : seuls les champs trouvés se montrent", () => {
    expect(filledSheetRows(sheet).map((row) => row.field)).toEqual([
      "company",
      "location",
      "contractType",
      "experience",
      "deadline",
    ]);
  });

  it("R3 : signale une date limite passée, jamais une date absente", () => {
    expect(isDeadlinePassed(sheet, "2027-01-16")).toBe(true);
    expect(isDeadlinePassed(sheet, "2027-01-15")).toBe(false);
    expect(isDeadlinePassed({ deadline: null }, "2030-01-01")).toBe(false);
  });

  it("le titre est « Poste · Entreprise », avec ce qui est connu", () => {
    expect(offerEmployer({ company: "Sotrac", location: "Douala" })).toBe(
      "Sotrac, Douala",
    );
    expect(offerEmployer({ company: " ", location: "Douala" })).toBe("Douala");
  });

  it("R2 : le formulaire garde une mission et une compétence par ligne, sans ligne vide", () => {
    const values = {
      ...OffersFactory.toFormValues(sheet),
      skills: "Sage\n\n  SAP  \n",
      deadline: "",
    };

    const command = OffersFactory.toCorrectCommand(offer(), values);

    expect(command.version).toBe(1);
    expect(command.sheet.skills).toEqual(["Sage", "SAP"]);
    expect(command.sheet.deadline).toBeNull();
    expect(linesOf(" a \n\nb")).toEqual(["a", "b"]);
  });

  it("R2, UC-054 R2 : une correction relit la fiche et le score", async () => {
    const read = new FakeOffersReadGateway();
    read.offers.set("offer-1", offer());
    read.matches.set("offer-1", {
      score: 63,
      present: ["Sage"],
      missing: ["SAP"],
    });
    const store = createTestStore({
      candidate: { offers: { offersReadGateway: read } },
    });
    store.dispatch(offersApi.endpoints.getMyJobOffer.initiate("offer-1"));
    store.dispatch(offersApi.endpoints.getMyJobOfferMatch.initiate("offer-1"));
    await vi.waitFor(() => expect(read.calls).toEqual({ offer: 1, match: 1 }));

    await store
      .dispatch(
        correctJobOfferSheetAsync(
          OffersFactory.toCorrectCommand(
            offer(),
            OffersFactory.toFormValues(sheet),
          ),
        ),
      )
      .unwrap();

    await vi.waitFor(() => expect(read.calls).toEqual({ offer: 2, match: 2 }));
  });
});

describe("UC-054 : le score de correspondance", () => {
  it("R1 : le niveau suit le score", () => {
    expect(matchLevel(84)).toBe("high");
    expect(matchLevel(63)).toBe("medium");
    expect(matchLevel(10)).toBe("low");
  });

  it("R2 : un changement du CV global relit le score", async () => {
    const read = new FakeOffersReadGateway();
    read.matches.set("offer-1", { score: 63, present: [], missing: [] });
    const store = createTestStore({
      candidate: { offers: { offersReadGateway: read } },
    });
    store.dispatch(offersApi.endpoints.getMyJobOfferMatch.initiate("offer-1"));
    await vi.waitFor(() => expect(read.calls.match).toBe(1));

    store.dispatch(api.util.invalidateTags([{ type: "GlobalCv", id: "MINE" }]));

    await vi.waitFor(() => expect(read.calls.match).toBe(2));
  });

  it("R3 : sans CV global, l'erreur porte le code qui fait proposer de le créer", async () => {
    const read = new FakeOffersReadGateway();
    read.hasGlobalCv = false;
    const store = createTestStore({
      candidate: { offers: { offersReadGateway: read } },
    });

    const result = await store.dispatch(
      offersApi.endpoints.getMyJobOfferMatch.initiate("offer-1"),
    );

    expect(result.error).toMatchObject({ code: "GLOBAL_CV_NOT_FOUND" });
  });
});
