import { api, gatewayQuery } from "@/app/store/api";

import type { CountryPacks } from "../../models/AdminCreditPack";
import type {
  CountryPaymentMethods,
  CountrySettings,
} from "../../models/CountrySettings";

export const adminBillingApi = api.injectEndpoints({
  endpoints: (build) => ({
    listCountrySettings: build.query<CountrySettings[], void>({
      queryFn: gatewayQuery(({ admin }, _arg, signal) =>
        admin.billing.billingReadGateway.listCountrySettings(signal),
      ),
      providesTags: ["AdminCountries"],
    }),
    getCountryPacks: build.query<CountryPacks, string>({
      queryFn: gatewayQuery(({ admin }, countryCode, signal) =>
        admin.billing.billingReadGateway.getCountryPacks(countryCode, signal),
      ),
      providesTags: ["AdminPacks"],
    }),
    getCountryPaymentMethods: build.query<CountryPaymentMethods, string>({
      queryFn: gatewayQuery(({ admin }, countryCode, signal) =>
        admin.billing.billingReadGateway.getCountryPaymentMethods(
          countryCode,
          signal,
        ),
      ),
      providesTags: ["AdminPaymentMethods"],
    }),
  }),
});

export const {
  useListCountrySettingsQuery,
  useGetCountryPacksQuery,
  useGetCountryPaymentMethodsQuery,
} = adminBillingApi;
