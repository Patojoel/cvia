import { invalidateWhen } from "@/app/store/invalidate-when";
import { invalidateOnConflict } from "@/modules/admin/config/invalidateOnConflict";

import { addPackAsync } from "../../usecases/add-credit-pack/AddCreditPackAsync";
import { revisePackAsync } from "../../usecases/revise-credit-pack/ReviseCreditPackAsync";
import { featurePackAsync } from "../../usecases/feature-credit-pack/FeatureCreditPackAsync";
import { setPackSaleAsync } from "../../usecases/set-credit-pack-sale/SetCreditPackSaleAsync";
import { setPaymentMethodOpenAsync } from "../../usecases/set-payment-method-open/SetPaymentMethodOpenAsync";
import { setWelcomeBonusAsync } from "../../usecases/set-welcome-bonus/SetWelcomeBonusAsync";
import { setDefaultLanguageAsync } from "../../usecases/set-default-language/SetDefaultLanguageAsync";
import { setUsdRateAsync } from "../../usecases/set-usd-rate/SetUsdRateAsync";

/** Les réglages d'un pays partagent leur version : tout se relit ensemble. */
const SETTINGS = [
  "AdminCountries" as const,
  "AdminPacks" as const,
  "AdminPaymentMethods" as const,
];

/** Ce que l'admin change se voit aussi dans son espace candidat, et au journal. */
const CHANGED = [
  ...SETTINGS,
  { type: "AdminAudit" as const, id: "LIST" },
  { type: "CreditPacks" as const, id: "MINE" },
  { type: "PaymentMethods" as const, id: "MINE" },
  { type: "Countries" as const, id: "ACTIVE" },
];

const WRITES = [
  addPackAsync,
  revisePackAsync,
  featurePackAsync,
  setPackSaleAsync,
  setPaymentMethodOpenAsync,
  setWelcomeBonusAsync,
  setDefaultLanguageAsync,
  setUsdRateAsync,
];

export const adminBillingCacheInvalidations = WRITES.flatMap((write) => [
  invalidateWhen<void>(write, CHANGED),
  // RC5 : modifié entre-temps, les valeurs à jour sont relues.
  invalidateOnConflict(write, SETTINGS),
]);
