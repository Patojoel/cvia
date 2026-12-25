import { HttpProvider } from "@/infrastructure/http/HttpProvider";

import type { BillingWriteGateway } from "../../../gateway/write/BillingWriteGateway";
import type { AddCreditPackCommand } from "../../../usecases/add-credit-pack/AddCreditPackCommand";
import type { FeatureCreditPackCommand } from "../../../usecases/feature-credit-pack/FeatureCreditPackCommand";
import type { ReviseCreditPackCommand } from "../../../usecases/revise-credit-pack/ReviseCreditPackCommand";
import type { SetCreditPackSaleCommand } from "../../../usecases/set-credit-pack-sale/SetCreditPackSaleCommand";
import type { SetDefaultLanguageCommand } from "../../../usecases/set-default-language/SetDefaultLanguageCommand";
import type { SetPaymentMethodOpenCommand } from "../../../usecases/set-payment-method-open/SetPaymentMethodOpenCommand";
import type { SetUsdRateCommand } from "../../../usecases/set-usd-rate/SetUsdRateCommand";
import type { SetWelcomeBonusCommand } from "../../../usecases/set-welcome-bonus/SetWelcomeBonusCommand";
import { BILLING_API_ROUTES } from "../api-routes/billing-api-routes";
import { BillingFactory } from "../factory/BillingFactory";

export class HttpBillingWriteGateway
  extends HttpProvider
  implements BillingWriteGateway
{
  addPack(command: AddCreditPackCommand) {
    return this.postWithResult<void>({
      url: BILLING_API_ROUTES.packs(command.countryCode),
      command: BillingFactory.toAddPackApi(command),
    });
  }

  revisePack(command: ReviseCreditPackCommand) {
    return this.putWithResult<void>({
      url: BILLING_API_ROUTES.pack(command.countryCode, command.packId),
      command: BillingFactory.toRevisePackApi(command),
    });
  }

  featurePack(command: FeatureCreditPackCommand) {
    return this.putWithResult<void>({
      url: BILLING_API_ROUTES.featuredPack(command.countryCode),
      command: BillingFactory.toFeaturePackApi(command),
    });
  }

  setPackSale(command: SetCreditPackSaleCommand) {
    return this.putWithResult<void>({
      url: BILLING_API_ROUTES.packSale(command.countryCode, command.packId),
      command: BillingFactory.toPackSaleApi(command),
    });
  }

  setPaymentMethodOpen(command: SetPaymentMethodOpenCommand) {
    return this.putWithResult<void>({
      url: BILLING_API_ROUTES.paymentMethod(
        command.countryCode,
        command.method,
      ),
      command: BillingFactory.toPaymentMethodApi(command),
    });
  }

  setWelcomeBonus(command: SetWelcomeBonusCommand) {
    return this.putWithResult<void>({
      url: BILLING_API_ROUTES.welcomeBonus(command.countryCode),
      command: BillingFactory.toWelcomeBonusApi(command),
    });
  }

  setDefaultLanguage(command: SetDefaultLanguageCommand) {
    return this.putWithResult<void>({
      url: BILLING_API_ROUTES.defaultLanguage(command.countryCode),
      command: BillingFactory.toDefaultLanguageApi(command),
    });
  }

  setUsdRate(command: SetUsdRateCommand) {
    return this.putWithResult<void>({
      url: BILLING_API_ROUTES.usdRate(command.currency),
      command: BillingFactory.toUsdRateApi(command),
    });
  }
}
