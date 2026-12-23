import { describe, expect, it } from "vitest";

import { createTestStore } from "@/shared/test-utils/createTestStore";

import { tailoredCvsApi } from "../../infra/api/tailoredCvsApi";
import {
  isLetterBodyValid,
  LETTER_MAX,
  letterPollingInterval,
  tailorCost,
  whatsAppShareUrl,
  type CoverLetter,
} from "../../models/CoverLetter";
import { emptyCvDocument, type CvDocument } from "../../models/CvDocument";
import {
  canRestoreVersion,
  versionReasonOf,
  type CvVersion,
} from "../../models/CvVersion";
import { addToGlobal, globalAdditions } from "../../models/globalAdditions";
import { editTailoredCvAsync } from "../../usecases/edit-tailored-cv/EditTailoredCvAsync";
import { requestCoverLetterAsync } from "../../usecases/request-cover-letter/RequestCoverLetterAsync";
import { updateTailoredCvsAsync } from "../../usecases/update-tailored-cvs/UpdateTailoredCvsAsync";
import {
  FakeTailoredCvsReadGateway,
  FakeTailoredCvsWriteGateway,
} from "./FakeTailoredCvsGateways";

const letter = (overrides: Partial<CoverLetter> = {}): CoverLetter => ({
  tailoredCvId: "cv-1",
  status: "ready",
  errorCode: null,
  tone: "formal",
  language: "fr",
  body: "Madame, Monsieur,",
  version: 1,
  updatedAt: "2026-12-23T08:00:00Z",
  ...overrides,
});

const version = (id: string): CvVersion => ({
  id,
  reason: "edited",
  tone: "",
  createdAt: "2026-12-23T08:00:00Z",
});

const cv = (overrides: Partial<CvDocument> = {}): CvDocument => ({
  ...emptyCvDocument(),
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

describe("Lettre de motivation : règles (UC-062)", () => {
  it("R2 : 3 crédits pour le CV seul, 4 avec la lettre", () => {
    expect(tailorCost(false)).toBe(3);
    expect(tailorCost(true)).toBe(4);
  });

  it("R7 : le texte retouché fait de 1 à 5 000 caractères", () => {
    expect(isLetterBodyValid("Madame,")).toBe(true);
    expect(isLetterBodyValid("   ")).toBe(false);
    expect(isLetterBodyValid("a".repeat(LETTER_MAX))).toBe(true);
    expect(isLetterBodyValid("a".repeat(LETTER_MAX + 1))).toBe(false);
  });

  it("se relit tant qu'elle s'écrit, plus après", () => {
    expect(letterPollingInterval(letter({ status: "writing" }))).toBe(2000);
    expect(letterPollingInterval(letter())).toBe(0);
    expect(letterPollingInterval(undefined)).toBe(0);
  });

  it("R6 : le lien WhatsApp encode le texte", () => {
    expect(whatsAppShareUrl("Bonjour & merci")).toBe(
      "https://wa.me/?text=Bonjour%20%26%20merci",
    );
  });
});

describe("Versions (UC-065)", () => {
  it("R3 : on revient à toute version sauf l'actuelle, en haut de liste", () => {
    const versions = [version("v3"), version("v2"), version("v1")];
    expect(canRestoreVersion(versions, "v3")).toBe(false);
    expect(canRestoreVersion(versions, "v1")).toBe(true);
    expect(canRestoreVersion([version("v1")], "v1")).toBe(false);
  });

  it("une raison inconnue de l'API se lit « modifiée »", () => {
    expect(versionReasonOf("restored")).toBe("restored");
    expect(versionReasonOf("merged")).toBe("edited");
  });
});

describe("Remonter au CV global (UC-066)", () => {
  const global = cv({
    skills: ["Sage"],
    experiences: [
      {
        title: "Comptable",
        company: "Sotrac",
        city: "Douala",
        start: "2022",
        end: "",
        missions: [],
      },
    ],
  });
  const tailored = cv({
    skills: ["sage", "Fiscalité"],
    experiences: [
      ...global.experiences,
      {
        title: "Stagiaire",
        company: "Orange",
        city: "Yaoundé",
        start: "2021",
        end: "2021",
        missions: [],
      },
    ],
    interests: ["Football"],
  });

  it("R1 : propose seulement ce qui manque, casse et accents ignorés", () => {
    expect(globalAdditions(global, tailored)).toEqual([
      {
        key: "experiences:orange|2021",
        section: "experiences",
        label: "Stagiaire, Orange",
      },
      { key: "skills:fiscalite", section: "skills", label: "Fiscalité" },
      { key: "interests:football", section: "interests", label: "Football" },
    ]);
  });

  it("R2 : ajoute les seuls éléments cochés, à la fin de leur section", () => {
    const next = addToGlobal(global, tailored, ["skills:fiscalite"]);
    expect(next.skills).toEqual(["Sage", "Fiscalité"]);
    expect(next.experiences).toHaveLength(1);
    expect(next.interests).toEqual([]);
  });

  it("rien de coché : le CV global ne change pas", () => {
    expect(addToGlobal(global, tailored, [])).toBe(global);
  });
});

describe("Lettre, versions et mises à jour : lectures et écritures", () => {
  it("lit la lettre d'un CV adapté", async () => {
    const { store, read } = setup();
    read.letters.set("cv-1", letter());

    await store.dispatch(
      tailoredCvsApi.endpoints.getMyCoverLetter.initiate("cv-1"),
    );

    const state = tailoredCvsApi.endpoints.getMyCoverLetter.select("cv-1")(
      store.getState(),
    );
    expect(state.data?.body).toBe("Madame, Monsieur,");
    expect(read.calls.letter).toBe(1);
  });

  it("sans lettre demandée, la lecture répond « introuvable »", async () => {
    const { store } = setup();

    await store.dispatch(
      tailoredCvsApi.endpoints.getMyCoverLetter.initiate("cv-1"),
    );

    const state = tailoredCvsApi.endpoints.getMyCoverLetter.select("cv-1")(
      store.getState(),
    );
    expect(state.error).toMatchObject({ kind: "notFound" });
  });

  it("demande une lettre dans le ton choisi, avec sa clé d'idempotence", async () => {
    const { dispatch, write } = setup();

    const response = await dispatch(
      requestCoverLetterAsync({
        tailoredCvId: "cv-1",
        tone: "modern",
        idempotencyKey: "key-1",
      }),
    ).unwrap();

    expect(response.credits).toBe(2);
    expect(write.letters).toEqual([
      { tailoredCvId: "cv-1", tone: "modern", idempotencyKey: "key-1" },
    ]);
  });

  it("enregistrer un CV adapté renvoie sa nouvelle version", async () => {
    const { dispatch, write } = setup();

    const response = await dispatch(
      editTailoredCvAsync({
        tailoredCvId: "cv-1",
        version: 2,
        document: emptyCvDocument(),
      }),
    ).unwrap();

    expect(response.version).toBe(3);
    expect(write.edits).toHaveLength(1);
  });

  it("met à jour les CV adaptés cochés, puis relit la liste à proposer", async () => {
    const { store, dispatch, read, write } = setup();
    const query = store.dispatch(
      tailoredCvsApi.endpoints.listMyTailoredCvUpdates.initiate(),
    );
    await query;

    const response = await dispatch(
      updateTailoredCvsAsync({ tailoredCvIds: ["cv-1", "cv-2"] }),
    ).unwrap();
    await flush();

    expect(response.updated).toBe(2);
    expect(write.updates).toEqual([{ tailoredCvIds: ["cv-1", "cv-2"] }]);
    expect(read.calls.updates).toBe(2);
    query.unsubscribe();
  });
});
