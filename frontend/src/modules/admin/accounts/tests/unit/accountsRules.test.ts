import { describe, expect, it } from "vitest";

import { parseAccountQuery } from "../../models/accountQuery";
import {
  balanceAfter,
  correctionBlocker,
  correctionIssues,
  correctionRefusal,
  editCorrection,
  sourceKindOf,
  signedAmount,
  type CorrectionDraft,
} from "../../models/creditCorrection";
import { SHEET } from "./FakeAccountsGateways";

const DRAFT: CorrectionDraft = {
  direction: "add",
  amount: "3",
  reason: "task_refund",
  comment: "Tâche échouée deux fois.",
  sourceId: "job-1",
};

describe("Recherche d'un compte (UC-074)", () => {
  it("R1 : reconnaît un numéro national avec le pays, international, un e-mail et un identifiant", () => {
    expect(parseAccountQuery("6 99 00 00 00", "CM")).toEqual({
      query: { kind: "phone", phoneNumber: "699000000", countryCode: "CM" },
    });
    expect(parseAccountQuery("+237 699-000-000", "CM")).toEqual({
      query: { kind: "phone", phoneNumber: "+237699000000", countryCode: null },
    });
    expect(parseAccountQuery(" awa@mail.cm ", null)).toEqual({
      query: { kind: "email", email: "awa@mail.cm" },
    });
    expect(
      parseAccountQuery("0193f2c0-0000-7000-8000-000000000001", null),
    ).toEqual({
      query: { kind: "id", userId: "0193f2c0-0000-7000-8000-000000000001" },
    });
  });

  it("R1 : refuse une partie de numéro ou d'e-mail avant l'envoi", () => {
    expect(parseAccountQuery("699", "CM")).toEqual({
      issue: "phoneIncomplete",
    });
    expect(parseAccountQuery("awa@mail", "CM")).toEqual({
      issue: "emailIncomplete",
    });
    expect(parseAccountQuery("  ", "CM")).toEqual({ issue: "empty" });
    expect(parseAccountQuery("699000000", null)).toEqual({
      issue: "countryMissing",
    });
  });
});

describe("Correction du solde (UC-076)", () => {
  it("R4 : accepte 1 à 100 crédits entiers, signés selon le sens", () => {
    expect(signedAmount({ ...DRAFT, amount: "100" })).toBe(100);
    expect(signedAmount({ ...DRAFT, direction: "remove" })).toBe(-3);
    for (const amount of ["0", "101", "2,5", "-3", ""])
      expect(signedAmount({ ...DRAFT, amount })).toBeNull();
  });

  it("R3 : un retrait ne rend pas le solde négatif", () => {
    const remove: CorrectionDraft = { ...DRAFT, direction: "remove" };
    expect(correctionIssues(remove, 3)).toEqual({});
    expect(correctionIssues(remove, 2)).toEqual({ amount: "balance" });
    expect(balanceAfter(DRAFT, 14)).toBe(17);
  });

  it("R2 : motif obligatoire, commentaire de 10 à 500 caractères sans numéro", () => {
    expect(correctionIssues({ ...DRAFT, reason: "" }, 0).reason).toBe(
      "required",
    );
    expect(
      correctionIssues({ ...DRAFT, comment: "123456789" }, 0).comment,
    ).toBe("length");
    expect(correctionIssues({ ...DRAFT, comment: "abcdefghij" }, 0)).toEqual(
      {},
    );
    for (const comment of [
      "Appelé au 6 99 00 00 00.",
      "Appelé au 699/00/00/00.",
      "Écrit à awa@exemple.cm",
    ])
      expect(correctionIssues({ ...DRAFT, comment }, 0).comment).toBe(
        "personalData",
      );
    expect(
      correctionIssues({ ...DRAFT, comment: "Lot 1234 puis lot 5678." }, 0),
    ).toEqual({});
    expect(
      correctionIssues({ ...DRAFT, comment: "a b c d e f" }, 0).comment,
    ).toBe("length");
  });

  it("exige la tâche ou le paiement seulement pour les motifs qui en viennent", () => {
    expect(sourceKindOf("task_refund")).toBe("task");
    expect(sourceKindOf("uncredited_payment")).toBe("payment");
    expect(sourceKindOf("commercial_gesture")).toBeNull();
    expect(sourceKindOf("")).toBeNull();
    expect(correctionIssues({ ...DRAFT, sourceId: "" }, 0).source).toBe(
      "required",
    );
    expect(
      correctionIssues({ ...DRAFT, reason: "error_reversal", sourceId: "" }, 0),
    ).toEqual({});
  });

  it("oublie la tâche choisie quand le motif change", () => {
    expect(
      editCorrection(DRAFT, { reason: "uncredited_payment" }).sourceId,
    ).toBe("");
    expect(editCorrection(DRAFT, { amount: "4" }).sourceId).toBe("job-1");
  });

  it("dit qu'un paiement ou une tâche déjà corrigé ne se corrige pas deux fois", () => {
    const conflict = { kind: "conflict" as const, status: 409 };
    expect(correctionRefusal(conflict, "task_refund")).toBe("taskCorrected");
    expect(correctionRefusal(conflict, "uncredited_payment")).toBe(
      "paymentCorrected",
    );
    expect(correctionRefusal(conflict, "commercial_gesture")).toBeNull();
    expect(
      correctionRefusal(
        { ...conflict, code: "CONCURRENCY_CONFLICT" },
        "task_refund",
      ),
    ).toBeNull();
  });

  it("R6, R7 : ni son propre compte, ni un compte en suppression", () => {
    expect(correctionBlocker(SHEET, "abc", "def")).toBeNull();
    expect(correctionBlocker(SHEET, "ABC", "abc")).toBe("ownAccount");
    expect(
      correctionBlocker(
        {
          ...SHEET,
          account: {
            ...SHEET.account,
            deletionRequestedAt: "2026-12-20T10:00:00Z",
          },
        },
        "abc",
        "def",
      ),
    ).toBe("deletion");
  });
});
