import {
  announceWhen,
  type SuccessAnnouncement,
} from "@/app/store/announce-when";

import { addPackAsync } from "../../usecases/add-credit-pack/AddCreditPackAsync";
import { featurePackAsync } from "../../usecases/feature-credit-pack/FeatureCreditPackAsync";
import { revisePackAsync } from "../../usecases/revise-credit-pack/ReviseCreditPackAsync";
import { setDefaultLanguageAsync } from "../../usecases/set-default-language/SetDefaultLanguageAsync";
import { setPackSaleAsync } from "../../usecases/set-credit-pack-sale/SetCreditPackSaleAsync";
import { setPaymentMethodOpenAsync } from "../../usecases/set-payment-method-open/SetPaymentMethodOpenAsync";
import { setUsdRateAsync } from "../../usecases/set-usd-rate/SetUsdRateAsync";
import { setWelcomeBonusAsync } from "../../usecases/set-welcome-bonus/SetWelcomeBonusAsync";

/** Ce que chaque écriture réussie annonce ; les autres ne disent rien. */
export const adminBillingSuccesses: readonly SuccessAnnouncement[] = [
  announceWhen(addPackAsync, "success.packCreated"),
  announceWhen(featurePackAsync, ({ packId }) =>
    packId ? "success.packFeatured" : "success.packUnfeatured",
  ),
  announceWhen(revisePackAsync, "success.packSaved"),
  announceWhen(setDefaultLanguageAsync, "success.defaultLanguageSaved"),
  announceWhen(setPackSaleAsync, ({ onSale }) =>
    onSale ? "success.packOnSale" : "success.packWithdrawn",
  ),
  announceWhen(setPaymentMethodOpenAsync, ({ isOpen }) =>
    isOpen ? "success.paymentMethodOpened" : "success.paymentMethodClosed",
  ),
  announceWhen(setUsdRateAsync, "success.usdRateSaved"),
  announceWhen(setWelcomeBonusAsync, "success.welcomeBonusSaved"),
];
