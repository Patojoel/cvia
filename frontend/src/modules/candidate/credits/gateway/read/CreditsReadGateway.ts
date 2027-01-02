import type { Paging } from "@/shared/utils/pagination";

import type { GetMyCreditPacksResponse } from "../../usecases/get-my-credit-packs/GetMyCreditPacksResponse";
import type { GetMyCreditsResponse } from "../../usecases/get-my-credits/GetMyCreditsResponse";
import type { GetMyPaymentResponse } from "../../usecases/get-my-payment/GetMyPaymentResponse";
import type { GetMyPaymentMethodsResponse } from "../../usecases/get-my-payment-methods/GetMyPaymentMethodsResponse";
import type { ListMyCreditEntriesResponse } from "../../usecases/list-my-credit-entries/ListMyCreditEntriesResponse";

/** Port de lecture du module : implémenté par `HttpCreditsReadGateway`, ou par un fake en test. */
export interface CreditsReadGateway {
  getMyCredits(signal?: AbortSignal): Promise<GetMyCreditsResponse>;
  /** UC-021 R9 : l'historique, page par page. */
  listMyCreditEntries(
    paging: Paging,
    signal?: AbortSignal,
  ): Promise<ListMyCreditEntriesResponse>;
  /** UC-022 : les packs du pays du compte. */
  listMyCreditPacks(signal?: AbortSignal): Promise<GetMyCreditPacksResponse>;
  /** UC-023 R4 : les moyens de paiement du pays du compte. */
  listMyPaymentMethods(
    signal?: AbortSignal,
  ): Promise<GetMyPaymentMethodsResponse>;
  /** UC-023 : un paiement du compte et son statut déduit. */
  getMyPayment(
    paymentId: string,
    signal?: AbortSignal,
  ): Promise<GetMyPaymentResponse>;
}
