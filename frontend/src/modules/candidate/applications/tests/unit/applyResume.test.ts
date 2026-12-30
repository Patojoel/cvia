import { afterEach, describe, expect, it, vi } from "vitest";

import { createTestStore } from "@/shared/test-utils/createTestStore";
import { logOutAsync } from "@/modules/auth/usecases/log-out/LogOutAsync";

import {
  applyDraftKey,
  clearAllApplyDrafts,
} from "../../infra/storage/applyDraftStorage";
import { cvStepState, filesStatus } from "../../models/applyFlow";
import { readApplyResume, withApplyResume } from "../../models/applyResume";

class FakeStorage {
  items = new Map<string, string>();
  get length() {
    return this.items.size;
  }
  key = (index: number) => [...this.items.keys()][index] ?? null;
  getItem = (key: string) => this.items.get(key) ?? null;
  setItem = (key: string, value: string) => void this.items.set(key, value);
  removeItem = (key: string) => void this.items.delete(key);
}

const filled = () => {
  const storage = new FakeStorage();
  storage.setItem(applyDraftKey("offer-1", null), "{}");
  storage.setItem(applyDraftKey("offer-2", "cv-2"), "{}");
  storage.setItem("cv-ia:autre", "1");
  return storage;
};

describe("Étape CV sur un réseau instable", () => {
  const read = {
    hasDocument: true,
    hasDocumentFailed: false,
    hasLayout: true,
    hasLayoutFailed: false,
  };

  it("laisse confirmer dès que le CV est lu, même sans aperçu", () => {
    expect(cvStepState(read)).toEqual({ view: "preview", canConfirm: true });
    expect(cvStepState({ ...read, hasLayout: false })).toEqual({
      view: "loading",
      canConfirm: true,
    });
    expect(
      cvStepState({ ...read, hasLayout: false, hasLayoutFailed: true }),
    ).toEqual({ view: "error", canConfirm: true });
  });

  it("montre l'erreur, sans confirmer, quand le CV n'est pas lu", () => {
    expect(
      cvStepState({ ...read, hasDocument: false, hasDocumentFailed: true }),
    ).toEqual({ view: "error", canConfirm: false });
    expect(cvStepState({ ...read, hasDocument: false })).toEqual({
      view: "loading",
      canConfirm: false,
    });
  });

  it("dit que les fichiers ont échoué quand la mise en page ne se lit pas", () => {
    const none = { isReady: false, hasFailed: false, hasLayoutFailed: false };
    expect(filesStatus(none)).toBe("loading");
    expect(filesStatus({ ...none, hasLayoutFailed: true })).toBe("failed");
    expect(filesStatus({ ...none, hasFailed: true })).toBe("failed");
    expect(filesStatus({ ...none, isReady: true, hasLayoutFailed: true })).toBe(
      "ready",
    );
  });
});

describe("Reprendre ma candidature", () => {
  const resume = {
    offerId: "offer-1",
    tailoredCvId: "cv-1",
    step: "letter" as const,
  };

  it("se relaie dans l'adresse d'un écran, et se relit", () => {
    const href = withApplyResume("/app/cvs/tailored/cv-1/letter", resume);
    expect(href).toBe(
      "/app/cvs/tailored/cv-1/letter?apply=letter&applyOffer=offer-1&applyCv=cv-1",
    );
    expect(readApplyResume(new URLSearchParams(href.split("?")[1]))).toEqual(
      resume,
    );
  });

  it("garde le CV global et les autres paramètres", () => {
    const href = withApplyResume("/app/cv/edit?a=1", {
      ...resume,
      tailoredCvId: null,
      step: "cv",
    });
    expect(href).toBe(
      "/app/cv/edit?a=1&apply=cv&applyOffer=offer-1&applyCv=global",
    );
    expect(
      readApplyResume(new URLSearchParams(href.split("?")[1]))?.tailoredCvId,
    ).toBeNull();
  });

  it("ne change rien quand on ne vient pas du parcours", () => {
    expect(withApplyResume("/app/cv", null)).toBe("/app/cv");
    expect(readApplyResume(new URLSearchParams(""))).toBeNull();
    expect(
      readApplyResume(
        new URLSearchParams("apply=autre&applyOffer=o&applyCv=c"),
      ),
    ).toBeNull();
    expect(readApplyResume(new URLSearchParams("apply=cv"))).toBeNull();
  });
});

describe("Brouillons et déconnexion", () => {
  afterEach(() => vi.unstubAllGlobals());

  it("efface tous les brouillons de candidature, et eux seuls", () => {
    const storage = filled();
    clearAllApplyDrafts(storage);
    expect([...storage.items.keys()]).toEqual(["cv-ia:autre"]);
  });

  it("les efface à la déconnexion (le destinataire et le message)", async () => {
    const storage = filled();
    vi.stubGlobal("sessionStorage", storage);
    const { dispatch } = createTestStore();
    await dispatch(logOutAsync()).unwrap();
    expect([...storage.items.keys()]).toEqual(["cv-ia:autre"]);
  });
});
