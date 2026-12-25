import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type { BillingReadGateway } from "../../../gateway/read/BillingReadGateway";
import { BILLING_API_ROUTES } from "../api-routes/billing-api-routes";
import {
  BillingFactory,
  type CountryMethodsApiDto,
  type CountryPacksApiDto,
  type CountrySettingsApiDto,
} from "../factory/BillingFactory";

export class HttpBillingReadGateway
  extends HttpProvider
  implements BillingReadGateway
{
  async listCountrySettings(signal?: AbortSignal) {
    const dto = await this.getWithResult<CountrySettingsApiDto>({
      url: BILLING_API_ROUTES.countries,
      signal,
    });
    return BillingFactory.fromCountriesApi(dto);
  }

  async getCountryPacks(countryCode: string, signal?: AbortSignal) {
    const dto = await this.getWithResult<CountryPacksApiDto>({
      url: BILLING_API_ROUTES.packs(countryCode),
      signal,
    });
    return BillingFactory.fromPacksApi(dto);
  }

  async getCountryPaymentMethods(countryCode: string, signal?: AbortSignal) {
    const dto = await this.getWithResult<CountryMethodsApiDto>({
      url: BILLING_API_ROUTES.paymentMethods(countryCode),
      signal,
    });
    return BillingFactory.fromMethodsApi(dto);
  }
}
