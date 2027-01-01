import { describe, expect, it } from "vitest";

import HttpException from "@/shared/exceptions/HttpException";
import { createTestStore } from "@/shared/test-utils/createTestStore";

import { creditsApi } from "../../infra/api/creditsApi";
import { CreditsFactory } from "../../infra/repo/factory/CreditsFactory";
import type { CreditPack } from "../../models/CreditPack";
import {
  findPack,
  isAnotherPayer,
  isPaymentAttemptSpent,
  PAYMENT_POLL_MS,
  payerNumberFrom,
  paymentPollingInterval,
  secondsLeftToApprove,
  usableMethods,
  type Payment,
} from "../../models/Payment";
import { startPaymentAsync } from "../../usecases/start-payment/StartPaymentAsync";
import type { StartPaymentCommand } from "../../usecases/start-payment/StartPaymentCommand";
import { FakeCreditsReadGateway } from "./FakeCreditsReadGateway";
import { FakeCreditsWriteGateway } from "./FakeCreditsWriteGateway";

const PAYMENT: Payment = {
  id: "pay-1",
  status: "pending",
  method: "mtn_momo",
  credits: 30,
  amountMinor: 2500,
  currency: "XAF",
  requestedAt: "2026-12-21T10:00:00Z",
  expiresAt: "2026-12-21T10:10:00Z",
};

const COMMAND: StartPaymentCommand = {
  idempotencyKey: "0193d5a0-0000-7000-8000-0000000000aa",
  packId: "0193f2c0-0000-7000-8000-000000000002",
  credits: 30,
  priceMinor: 2500,
  method: "mtn_momo",
  payerNationalNumber: "699887766",
};

const STANDARD: CreditPack = {
  id: "0193f2c0-0000-7000-8000-000000000002",
  name: "Standard",
  credits: 30,
  priceMinor: 2500,
  isFeatured: true,
};

function setup() {
  const read = new FakeCreditsReadGateway();
  const write = new FakeCreditsWriteGateway();
  const { store, dispatch } = createTestStore({
    candidate: {
      credits: { creditsReadGateway: read, creditsWriteGateway: write },
    },
  });
  return { store, dispatch, read, write };
}

describe("Recharger par Mobile Money (UC-023)", () => {
  it("R5 : le numéro payeur reprend celui du compte sans l'indicatif, et commence vide sans numéro", () => {
    expect(payerNumberFrom("+237612345678", "+237")).toBe("612345678");
    expect(payerNumberFrom(null, "+237")).toBe("");
    expect(payerNumberFrom("+221771234567", "+237")).toBe("");
  });

  it("R2 : le pack se retrouve dans la liste du pays, sinon il est introuvable", () => {
    expect(findPack([STANDARD], STANDARD.id)).toBe(STANDARD);
    expect(findPack([STANDARD], "autre")).toBeUndefined();
  });

  it("R4 : un moyen inconnu de ce front n'est pas proposé", () => {
    // UC-115 : les opérateurs d'Afrique de l'Ouest passent aussi.
    const westAfrica = ["wave", "moov_money", "free_money"] as const;
    expect(
      CreditsFactory.paymentMethodsFromApi({
        methods: [...westAfrica, "future_pay"],
      }),
    ).toEqual([...westAfrica, "other"]);
    expect(usableMethods(["mtn_momo", "other", "orange_money"])).toEqual([
      "mtn_momo",
      "orange_money",
    ]);
  });

  it("R11 : le paiement se relit toutes les 3 s tant qu'il est en attente, puis plus du tout", () => {
    expect(paymentPollingInterval(PAYMENT)).toBe(PAYMENT_POLL_MS);
    expect(paymentPollingInterval({ ...PAYMENT, status: "confirmed" })).toBe(0);
    expect(paymentPollingInterval({ ...PAYMENT, status: "expired" })).toBe(0);
    expect(paymentPollingInterval(undefined)).toBe(0);
  });

  it("UC-078 R4, R7 : le corps dit les crédits et le prix montrés ; la clé part dans l'en-tête", () => {
    expect(CreditsFactory.toStartPaymentApi(COMMAND)).toEqual({
      packId: COMMAND.packId,
      credits: 30,
      priceMinor: 2500,
      method: "mtn_momo",
      payerNationalNumber: "699887766",
    });
  });

  it("un statut inconnu de ce front vaut « échoué » : l'écran n'attend jamais pour toujours", () => {
    expect(
      CreditsFactory.paymentFromApi({ ...PAYMENT, status: "refunded" }).status,
    ).toBe("failed");
  });

  it("lance le paiement avec la commande reçue et rend l'id du paiement", async () => {
    const { dispatch, write } = setup();

    const response = await dispatch(startPaymentAsync(COMMAND)).unwrap();

    expect(write.started).toEqual([COMMAND]);
    expect(response.paymentId).toBe("pay-1");
  });

  it("un refus garde le code métier pour l'expliquer à l'écran", async () => {
    const { dispatch, write } = setup();
    write.startAnswer = () =>
      Promise.reject(
        new HttpException({
          status: 409,
          message: "",
          code: "PAYMENT_ALREADY_PENDING",
        }),
      );

    const result = await dispatch(startPaymentAsync(COMMAND));

    expect(startPaymentAsync.rejected.match(result)).toBe(true);
    expect(result.payload).toMatchObject({ code: "PAYMENT_ALREADY_PENDING" });
  });

  it("R8 : un paiement lu « confirmé » fait relire le solde", async () => {
    const { store, read } = setup();
    await store.dispatch(creditsApi.endpoints.getMyCredits.initiate());
    expect(read.calls).toBe(1);

    read.paymentAnswer = async () => ({ ...PAYMENT, status: "confirmed" });
    await store.dispatch(creditsApi.endpoints.getMyPayment.initiate("pay-1"));
    await new Promise((resolve) => setTimeout(resolve, 0));

    expect(read.paymentCalls).toEqual(["pay-1"]);
    expect(read.calls).toBe(2);
  });

  it("un paiement encore en attente ne relit pas le solde", async () => {
    const { store, read } = setup();
    await store.dispatch(creditsApi.endpoints.getMyCredits.initiate());

    read.paymentAnswer = async () => PAYMENT;
    await store.dispatch(creditsApi.endpoints.getMyPayment.initiate("pay-1"));
    await new Promise((resolve) => setTimeout(resolve, 0));

    expect(read.calls).toBe(1);
  });

  it("I1 : après une panne du fournisseur, la tentative est terminée et la suivante prend une nouvelle clé", () => {
    expect(
      isPaymentAttemptSpent({
        kind: "server",
        status: 503,
        code: "PAYMENT_UNAVAILABLE",
      }),
    ).toBe(true);
    expect(isPaymentAttemptSpent({ kind: "network" })).toBe(false);
    expect(
      isPaymentAttemptSpent({
        kind: "business",
        status: 422,
        code: "PAYER_NUMBER_INVALID",
      }),
    ).toBe(false);
  });

  it("un autre numéro payeur est une autre demande, pas une autre écriture du même", () => {
    expect(isAnotherPayer("670 00 00 00", "670000000")).toBe(false);
    expect(isAnotherPayer("670000000", "690000000")).toBe(true);
  });

  it.each([
    ["un pack retiré de la vente", 422, "CREDIT_PACK_UNAVAILABLE"],
    ["un pack qui a changé (UC-078 R4)", 409, "CREDIT_PACK_CHANGED"],
  ])("%s fait relire les packs", async (_case, status, code) => {
    const { store, dispatch, read, write } = setup();
    await store.dispatch(creditsApi.endpoints.getMyCreditPacks.initiate());
    write.startAnswer = () =>
      Promise.reject(new HttpException({ status, message: "", code }));

    await dispatch(startPaymentAsync(COMMAND));
    await new Promise((resolve) => setTimeout(resolve, 0));

    expect(read.packsCalls).toBe(2);
  });

  it("un autre refus ne relit pas les packs", async () => {
    const { store, dispatch, read, write } = setup();
    await store.dispatch(creditsApi.endpoints.getMyCreditPacks.initiate());
    write.startAnswer = () =>
      Promise.reject(
        new HttpException({
          status: 409,
          message: "",
          code: "PAYMENT_ALREADY_PENDING",
        }),
      );

    await dispatch(startPaymentAsync(COMMAND));
    await new Promise((resolve) => setTimeout(resolve, 0));

    expect(read.packsCalls).toBe(1);
  });
});

describe("Le temps qui reste pour valider (UC-023 R11)", () => {
  const at = (time: string) => Date.parse(`2026-12-21T${time}Z`);

  it.each([
    ["au départ", "10:00:00", 600],
    ["après 19 secondes", "10:00:19", 581],
    ["passé l'heure", "10:12:00", 0],
    ["horloge du téléphone en retard d'une heure", "09:00:00", 600],
  ])("%s", (_case, time, seconds) => {
    expect(secondsLeftToApprove(PAYMENT, at(time))).toBe(seconds);
  });
});
