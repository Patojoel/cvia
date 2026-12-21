import type { StartPaymentCommand } from "../../usecases/start-payment/StartPaymentCommand";
import type { StartPaymentResponse } from "../../usecases/start-payment/StartPaymentResponse";

/** Port d'écriture du module : `HttpCreditsWriteGateway`, ou un fake en test. */
export interface CreditsWriteGateway {
  /** UC-023 : envoie `Idempotency-Key` avec la clé de la commande. */
  startPayment(command: StartPaymentCommand): Promise<StartPaymentResponse>;
}
