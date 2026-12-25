import { describe, expect, it, vi } from "vitest";

import HttpException from "@/shared/exceptions/HttpException";
import { createTestStore } from "@/shared/test-utils/createTestStore";

import { adminBillingApi } from "../../infra/api/billingApi";
import { BillingFactory } from "../../infra/repo/factory/BillingFactory";
import { addPackAsync } from "../../usecases/add-credit-pack/AddCreditPackAsync";
import { featurePackAsync } from "../../usecases/feature-credit-pack/FeatureCreditPackAsync";
import { setPaymentMethodOpenAsync } from "../../usecases/set-payment-method-open/SetPaymentMethodOpenAsync";
import { setWelcomeBonusAsync } from "../../usecases/set-welcome-bonus/SetWelcomeBonusAsync";
import {
  FakeBillingReadGateway,
  FakeBillingWriteGateway,
} from "./FakeBillingGateways";

const refusal = (status: number, code: string) =>
  new HttpException({ status, message: "", code });

async function setup() {
  const read = new FakeBillingReadGateway();
  const write = new FakeBillingWriteGateway();
  const test = createTestStore({
    admin: {
      billing: { billingReadGateway: read, billingWriteGateway: write },
    },
  });
  const reads = [
    test.dispatch(
      adminBillingApi.endpoints.listCountrySettings.initiate(undefined),
    ),
    test.dispatch(adminBillingApi.endpoints.getCountryPacks.initiate("CM")),
    test.dispatch(
      adminBillingApi.endpoints.getCountryPaymentMethods.initiate("CM"),
    ),
  ];
  await Promise.all(reads.map((request) => request.unwrap()));
  return { ...test, read, write };
}

describe("Réglages de recharge (UC-077 à UC-081)", () => {
  it("relit pays, packs et moyens après une écriture : ils partagent leur version", async () => {
    const { dispatch, read } = await setup();

    await dispatch(
      setWelcomeBonusAsync({ countryCode: "CM", credits: 10, version: 3 }),
    ).unwrap();

    await vi.waitFor(() =>
      expect(read.calls).toEqual({ countries: 2, packs: 2, methods: 2 }),
    );
  });

  it("RC5 : un « modifié entre-temps » recharge les valeurs à jour", async () => {
    const { dispatch, read, write } = await setup();
    write.failure = refusal(409, "CONCURRENCY_CONFLICT");

    await dispatch(
      featurePackAsync({ countryCode: "CM", packId: null, version: 2 }),
    );

    await vi.waitFor(() => expect(read.calls.packs).toBe(2));
  });

  it("R3 : un refus de fermeture ne relit rien et garde son code", async () => {
    const { dispatch, read, write } = await setup();
    write.failure = refusal(422, "LAST_PAYMENT_METHOD_OPEN");

    const result = await dispatch(
      setPaymentMethodOpenAsync({
        countryCode: "CM",
        method: "mtn_momo",
        isOpen: false,
        confirmCloseTopUp: false,
        version: 3,
      }),
    );

    expect(result.payload).toMatchObject({ code: "LAST_PAYMENT_METHOD_OPEN" });
    expect(read.calls.methods).toBe(1);
  });

  it("envoie au serveur les champs du contrat, pas ceux de l'adresse", async () => {
    const { dispatch, write } = await setup();
    const command = {
      countryCode: "CM",
      id: "0193f2c0-0000-7000-8000-000000000001",
      nameFr: "Pro",
      nameEn: "Pro",
      credits: 70,
      priceMinor: 5000,
      version: 3,
    };

    await dispatch(addPackAsync(command)).unwrap();

    expect(write.writes).toEqual([{ name: "addPack", command }]);
    expect(BillingFactory.toAddPackApi(command)).not.toHaveProperty(
      "countryCode",
    );
  });
});
