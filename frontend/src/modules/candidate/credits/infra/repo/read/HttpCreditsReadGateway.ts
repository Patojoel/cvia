import { HttpProvider } from "@/infrastructure/http/HttpProvider";
import type { Paging } from "@/shared/utils/pagination";

import type { CreditsReadGateway } from "../../../gateway/read/CreditsReadGateway";
import type { GetMyCreditPacksResponse } from "../../../usecases/get-my-credit-packs/GetMyCreditPacksResponse";
import type { GetMyCreditsResponse } from "../../../usecases/get-my-credits/GetMyCreditsResponse";
import type { GetMyPaymentResponse } from "../../../usecases/get-my-payment/GetMyPaymentResponse";
import type { GetMyPaymentMethodsResponse } from "../../../usecases/get-my-payment-methods/GetMyPaymentMethodsResponse";
import type { ListMyCreditEntriesResponse } from "../../../usecases/list-my-credit-entries/ListMyCreditEntriesResponse";
import { creditsApiRoutes } from "../api-routes/credits-api-routes";
import {
  CreditsFactory,
  type CreditEntriesApiDto,
  type CreditPacksApiDto,
  type MyCreditsApiDto,
  type PaymentApiDto,
  type PaymentMethodsApiDto,
} from "../factory/CreditsFactory";

export class HttpCreditsReadGateway
  extends HttpProvider
  implements CreditsReadGateway
{
  async getMyCredits(signal?: AbortSignal): Promise<GetMyCreditsResponse> {
    const body = await this.getWithResult<MyCreditsApiDto>({
      url: creditsApiRoutes.myCredits,
      signal,
    });
    return CreditsFactory.fromApi(body);
  }

  async listMyCreditEntries(
    paging: Paging,
    signal?: AbortSignal,
  ): Promise<ListMyCreditEntriesResponse> {
    const body = await this.getWithResult<CreditEntriesApiDto>({
      url: creditsApiRoutes.myCreditEntries(paging),
      signal,
    });
    return CreditsFactory.entriesFromApi(body);
  }

  async listMyCreditPacks(
    signal?: AbortSignal,
  ): Promise<GetMyCreditPacksResponse> {
    const body = await this.getWithResult<CreditPacksApiDto>({
      url: creditsApiRoutes.myCreditPacks,
      signal,
    });
    return CreditsFactory.packsFromApi(body);
  }

  async listMyPaymentMethods(
    signal?: AbortSignal,
  ): Promise<GetMyPaymentMethodsResponse> {
    const body = await this.getWithResult<PaymentMethodsApiDto>({
      url: creditsApiRoutes.myPaymentMethods,
      signal,
    });
    return CreditsFactory.paymentMethodsFromApi(body);
  }

  async getMyPayment(
    paymentId: string,
    signal?: AbortSignal,
  ): Promise<GetMyPaymentResponse> {
    const body = await this.getWithResult<PaymentApiDto>({
      url: creditsApiRoutes.myPayment(paymentId),
      signal,
    });
    return CreditsFactory.paymentFromApi(body);
  }
}
