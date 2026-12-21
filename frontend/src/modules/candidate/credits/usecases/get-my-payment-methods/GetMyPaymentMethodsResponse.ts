import type { PaymentMethodCode } from "../../models/Payment";

/** Les moyens ouverts dans le pays du compte, dans l'ordre d'affichage (R4). */
export type GetMyPaymentMethodsResponse = PaymentMethodCode[];
