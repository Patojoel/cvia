import { invalidateWhen } from "@/app/store/invalidate-when";

import type { Payment } from "../../models/Payment";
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
];
