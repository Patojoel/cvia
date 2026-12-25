import type { CountryPacks } from "../../models/AdminCreditPack";
import type {
  CountryPaymentMethods,
  CountrySettings,
} from "../../models/CountrySettings";

export interface BillingReadGateway {
  listCountrySettings(signal?: AbortSignal): Promise<CountrySettings[]>;
  getCountryPacks(
    countryCode: string,
    signal?: AbortSignal,
  ): Promise<CountryPacks>;
  getCountryPaymentMethods(
    countryCode: string,
    signal?: AbortSignal,
  ): Promise<CountryPaymentMethods>;
}
