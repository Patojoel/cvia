import { describe, expect, it } from "vitest";

import { generateUuid } from "@/shared/utils/generateUuid";

import {
  applyDraftKey,
  clearApplyDraft,
  readApplyDraft,
  writeApplyDraft,
} from "../../infra/storage/applyDraftStorage";
import {
  allowedStep,
  APPLY_STEPS,
  confirmStep,
  currentGesture,
  editedMessages,
  isRecipientAsked,
  newApplyDraft,
  nextStep,
  previousStep,
  restoredMessages,
} from "../../models/applyFlow";
import type { ApplicationMessages } from "../../models/ApplicationMessage";

const proposed: ApplicationMessages = {
  email: { recipient: "rh@wouri.cm", subject: "Candidature", body: "Bonjour" },
  whatsapp: { recipient: "", subject: "", body: "Salut" },
};

class FakeStorage {
  items = new Map<string, string>();
  getItem = (key: string) => this.items.get(key) ?? null;
  setItem = (key: string, value: string) => void this.items.set(key, value);
  removeItem = (key: string) => void this.items.delete(key);
}

describe("Postuler pas à pas (UC-114)", () => {
  it("a quatre étapes, dans l'ordre CV, lettre, message, envoi (R1)", () => {
    expect(APPLY_STEPS).toEqual(["cv", "letter", "message", "send"]);
    expect(nextStep("cv")).toBe("letter");
    expect(nextStep("send")).toBeNull();
    expect(previousStep("send")).toBe("message");
    expect(previousStep("cv")).toBeNull();
  });

  it("retient l'étape validée la plus avancée, même après un retour (R1)", () => {
    expect(confirmStep(0, "cv")).toBe(1);
    expect(confirmStep(3, "cv")).toBe(3);
  });

  it("ramène une étape impossible à la bonne", () => {
    expect(allowedStep(null, 3, true)).toBe("cv");
    expect(allowedStep("nimporte", 3, true)).toBe("cv");
    expect(allowedStep("send", 0, true)).toBe("cv");
    expect(allowedStep("send", 2, true)).toBe("message");
    expect(allowedStep("letter", 3, true)).toBe("letter");
    expect(allowedStep("send", 3, true)).toBe("send");
  });

  it("n'ouvre pas l'envoi d'un message incomplet (R4)", () => {
    expect(allowedStep("send", 3, false)).toBe("message");
  });

  it("met en avant le premier geste qui reste à faire (R5)", () => {
    expect(currentGesture({ isDownloaded: false, isOpened: false })).toBe(1);
    expect(currentGesture({ isDownloaded: true, isOpened: false })).toBe(2);
    expect(currentGesture({ isDownloaded: false, isOpened: true })).toBe(1);
    expect(currentGesture({ isDownloaded: true, isOpened: true })).toBe(3);
  });

  it("demande l'adresse quand l'annonce n'en donne pas (R4)", () => {
    expect(isRecipientAsked("email", "")).toBe(true);
    expect(isRecipientAsked("email", "rh@wouri.cm")).toBe(false);
    expect(isRecipientAsked("whatsapp", "")).toBe(false);
  });

  it("ne garde que les messages retouchés, et les remet", () => {
    const current: ApplicationMessages = {
      ...proposed,
      email: { ...proposed.email, body: "Mon texte" },
    };
    const edits = editedMessages(current, proposed);
    expect(edits).toEqual({ email: current.email });
    expect(restoredMessages(proposed, edits)).toEqual(current);
  });

  it("garde le brouillon d'une offre et d'un CV, avec les mêmes ids (UC-090 R8)", () => {
    const storage = new FakeStorage();
    const key = applyDraftKey("offer-1", null);
    const saved = {
      ...newApplyDraft({
        applicationId: generateUuid(),
        sendId: generateUuid(),
      }),
      confirmed: 2,
      channel: "whatsapp" as const,
      edits: { whatsapp: { recipient: "", subject: "", body: "Bonsoir" } },
      isJoined: false,
    };
    writeApplyDraft(key, saved, storage);
    expect(readApplyDraft(key, storage)).toEqual(saved);
    expect(
      readApplyDraft(applyDraftKey("offer-1", "cv-1"), storage),
    ).toBeNull();
    clearApplyDraft(key, storage);
    expect(readApplyDraft(key, storage)).toBeNull();
  });

  it("repart de zéro si le brouillon est illisible ou le stockage refusé", () => {
    const storage = new FakeStorage();
    storage.setItem("k", "{pas du json");
    expect(readApplyDraft("k", storage)).toBeNull();
    storage.setItem("k", JSON.stringify({ confirmed: "3" }));
    expect(readApplyDraft("k", storage)).toBeNull();
    const refused = {
      getItem: () => {
        throw new Error("refusé");
      },
      setItem: () => {
        throw new Error("refusé");
      },
      removeItem: () => {
        throw new Error("refusé");
      },
    };
    expect(readApplyDraft("k", refused)).toBeNull();
    expect(() =>
      writeApplyDraft(
        "k",
        newApplyDraft({ applicationId: "a", sendId: "s" }),
        refused,
      ),
    ).not.toThrow();
  });
});
