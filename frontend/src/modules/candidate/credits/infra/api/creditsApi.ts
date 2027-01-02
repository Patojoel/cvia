import { api, gatewayQuery } from "@/app/store/api";
import type { Paging } from "@/shared/utils/pagination";

import type { GetMyCreditPacksResponse } from "../../usecases/get-my-credit-packs/GetMyCreditPacksResponse";
import type { GetMyCreditsResponse } from "../../usecases/get-my-credits/GetMyCreditsResponse";
import type { GetMyPaymentResponse } from "../../usecases/get-my-payment/GetMyPaymentResponse";
import type { GetMyPaymentMethodsResponse } from "../../usecases/get-my-payment-methods/GetMyPaymentMethodsResponse";
import type { ListMyCreditEntriesResponse } from "../../usecases/list-my-credit-entries/ListMyCreditEntriesResponse";

export const creditsApi = api.injectEndpoints({
  endpoints: (build) => ({
    getMyCredits: build.query<GetMyCreditsResponse, void>({
      queryFn: gatewayQuery(({ candidate }, _arg, signal) =>
        candidate.credits.creditsReadGateway.getMyCredits(signal),
      ),
      providesTags: [{ type: "Credits", id: "MINE" }],
    }),
    listMyCreditEntries: build.query<ListMyCreditEntriesResponse, Paging>({
      queryFn: gatewayQuery(({ candidate }, paging, signal) =>
        candidate.credits.creditsReadGateway.listMyCreditEntries(
          paging,
          signal,
        ),
      ),
      providesTags: [{ type: "Credits", id: "MINE" }],
    }),
    getMyCreditPacks: build.query<GetMyCreditPacksResponse, void>({
      queryFn: gatewayQuery(({ candidate }, _arg, signal) =>
        candidate.credits.creditsReadGateway.listMyCreditPacks(signal),
      ),
      providesTags: [{ type: "CreditPacks", id: "MINE" }],
      // Donnée de référence du pays : elle change rarement.
      keepUnusedDataFor: 3600,
    }),
    getMyPaymentMethods: build.query<GetMyPaymentMethodsResponse, void>({
      queryFn: gatewayQuery(({ candidate }, _arg, signal) =>
        candidate.credits.creditsReadGateway.listMyPaymentMethods(signal),
      ),
      providesTags: [{ type: "PaymentMethods", id: "MINE" }],
      // Donnée de référence du pays : elle change rarement.
      keepUnusedDataFor: 3600,
    }),
    getMyPayment: build.query<GetMyPaymentResponse, string>({
      queryFn: gatewayQuery(({ candidate }, paymentId, signal) =>
        candidate.credits.creditsReadGateway.getMyPayment(paymentId, signal),
      ),
      providesTags: (_result, _error, paymentId) => [
        { type: "Payments", id: paymentId },
      ],
    }),
  }),
});

export const {
  useGetMyCreditsQuery,
  useListMyCreditEntriesQuery,
  useGetMyCreditPacksQuery,
  useGetMyPaymentMethodsQuery,
  useGetMyPaymentQuery,
} = creditsApi;
