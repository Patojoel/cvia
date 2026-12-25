import {
  invalidateOnRefusal,
  invalidateWhen,
} from "@/app/store/invalidate-when";

import type { Payment } from "../../models/Payment";
import { startPaymentAsync } from "../../usecases/start-payment/StartPaymentAsync";
import { creditsApi } from "./creditsApi";

const MY_CREDITS = [{ type: "Credits" as const, id: "MINE" }];

/**
 * UC-023 : un paiement lu « confirmé » ajoute des crédits, le solde se relit.
 * La lecture du paiement tient lieu de commande : c'est elle qui apprend la
 * confirmation au front.
 */
export const creditsCacheInvalidations = [
  invalidateWhen<Payment>(
    { fulfilled: { match: creditsApi.endpoints.getMyPayment.matchFulfilled } },
    MY_CREDITS,
    (payment) => payment.status === "confirmed",
  ),
  // Un pack retiré de la vente ou modifié entre la liste et le paiement : les packs se relisent.
  invalidateOnRefusal(
    startPaymentAsync,
    [{ type: "CreditPacks", id: "MINE" }],
    (error) =>
      error.code === "CREDIT_PACK_UNAVAILABLE" ||
      error.code === "CREDIT_PACK_CHANGED",
  ),
];
