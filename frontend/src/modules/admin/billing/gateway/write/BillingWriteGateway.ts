import type { AddCreditPackCommand } from "../../usecases/add-credit-pack/AddCreditPackCommand";
import type { ReviseCreditPackCommand } from "../../usecases/revise-credit-pack/ReviseCreditPackCommand";
import type { FeatureCreditPackCommand } from "../../usecases/feature-credit-pack/FeatureCreditPackCommand";
import type { SetCreditPackSaleCommand } from "../../usecases/set-credit-pack-sale/SetCreditPackSaleCommand";
import type { SetPaymentMethodOpenCommand } from "../../usecases/set-payment-method-open/SetPaymentMethodOpenCommand";
import type { SetWelcomeBonusCommand } from "../../usecases/set-welcome-bonus/SetWelcomeBonusCommand";
import type { SetDefaultLanguageCommand } from "../../usecases/set-default-language/SetDefaultLanguageCommand";
import type { SetUsdRateCommand } from "../../usecases/set-usd-rate/SetUsdRateCommand";

export interface BillingWriteGateway {
  addPack(command: AddCreditPackCommand): Promise<void>;
  revisePack(command: ReviseCreditPackCommand): Promise<void>;
  featurePack(command: FeatureCreditPackCommand): Promise<void>;
  setPackSale(command: SetCreditPackSaleCommand): Promise<void>;
  setPaymentMethodOpen(command: SetPaymentMethodOpenCommand): Promise<void>;
  setWelcomeBonus(command: SetWelcomeBonusCommand): Promise<void>;
  setDefaultLanguage(command: SetDefaultLanguageCommand): Promise<void>;
  setUsdRate(command: SetUsdRateCommand): Promise<void>;
}
