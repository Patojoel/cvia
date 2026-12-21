import type { CreditsWriteGateway } from "../../gateway/write/CreditsWriteGateway";
import type { StartPaymentCommand } from "../../usecases/start-payment/StartPaymentCommand";
import type { StartPaymentResponse } from "../../usecases/start-payment/StartPaymentResponse";

/** Fake écrit à la main : il garde les commandes reçues (pas de mock de module, CLAUDE.md). */
export class FakeCreditsWriteGateway implements CreditsWriteGateway {
  started: StartPaymentCommand[] = [];
  startAnswer: (command: StartPaymentCommand) => Promise<StartPaymentResponse> =
    async () => ({
      paymentId: "pay-1",
      credits: 30,
      amountMinor: 2500,
      currency: "XAF",
    });

  async startPayment(
    command: StartPaymentCommand,
  ): Promise<StartPaymentResponse> {
    this.started.push(command);
    return this.startAnswer(command);
  }
}
