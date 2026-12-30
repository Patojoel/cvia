import type { CreditsReadGateway } from "../../gateway/read/CreditsReadGateway";
import { NO_PACKS, type CreditPacks } from "../../models/CreditPack";
import type { MyCredits } from "../../models/MyCredits";
import type { Payment, PaymentMethodCode } from "../../models/Payment";

/** Fake écrit à la main (pas de mock de module, CLAUDE.md). */
export class FakeCreditsReadGateway implements CreditsReadGateway {
  calls = 0;
  packsCalls = 0;
  packsAnswer: () => Promise<CreditPacks> = async () => NO_PACKS;
  methodsAnswer: () => Promise<PaymentMethodCode[]> = async () => [];
  paymentCalls: string[] = [];
  paymentAnswer: (paymentId: string) => Promise<Payment> = async () => {
    throw new Error("Aucun paiement prévu par ce test.");
  };

  constructor(
    public answer: () => Promise<MyCredits> = async () => ({
      balance: 0,
      offered: 0,
      entries: [],
      pendingWelcomeBonus: 0,
    }),
  ) {}

  async getMyCredits(): Promise<MyCredits> {
    this.calls += 1;
    return this.answer();
  }

  async listMyCreditPacks(): Promise<CreditPacks> {
    this.packsCalls += 1;
    return this.packsAnswer();
  }

  async listMyPaymentMethods(): Promise<PaymentMethodCode[]> {
    return this.methodsAnswer();
  }

  async getMyPayment(paymentId: string): Promise<Payment> {
    this.paymentCalls.push(paymentId);
    return this.paymentAnswer(paymentId);
  }
}
