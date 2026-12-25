import type { components } from "@/shared/api/openapi";

import type { CountryPacks } from "../../../models/AdminCreditPack";
import type {
  CountryPaymentMethods,
  CountrySettings,
} from "../../../models/CountrySettings";
import type { AddCreditPackCommand } from "../../../usecases/add-credit-pack/AddCreditPackCommand";
import type { FeatureCreditPackCommand } from "../../../usecases/feature-credit-pack/FeatureCreditPackCommand";
import type { ReviseCreditPackCommand } from "../../../usecases/revise-credit-pack/ReviseCreditPackCommand";
import type { SetCreditPackSaleCommand } from "../../../usecases/set-credit-pack-sale/SetCreditPackSaleCommand";
import type { SetDefaultLanguageCommand } from "../../../usecases/set-default-language/SetDefaultLanguageCommand";
import type { SetPaymentMethodOpenCommand } from "../../../usecases/set-payment-method-open/SetPaymentMethodOpenCommand";
import type { SetUsdRateCommand } from "../../../usecases/set-usd-rate/SetUsdRateCommand";
import type { SetWelcomeBonusCommand } from "../../../usecases/set-welcome-bonus/SetWelcomeBonusCommand";

type Schemas = components["schemas"];

export type CountrySettingsApiDto = Schemas["CountrySettingsReadModel"];
export type CountryPacksApiDto = Schemas["CountryCreditPacksReadModel"];
export type CountryMethodsApiDto = Schemas["CountryPaymentMethodsReadModel"];

/** Seul endroit des conversions du module. */
export const BillingFactory = {
  fromCountriesApi(dto: CountrySettingsApiDto): CountrySettings[] {
    return dto.countries.map((country) => ({
      ...country,
      defaultLanguage: country.defaultLanguage === "en" ? "en" : "fr",
      rateVersion: country.rateVersion ?? 0,
    }));
  },

  fromPacksApi(dto: CountryPacksApiDto): CountryPacks {
    return {
      currency: dto.currency,
      version: dto.version,
      featuredPackId: dto.featuredPackId,
      packs: dto.packs.map((pack) => ({ ...pack })),
    };
  },

  fromMethodsApi(dto: CountryMethodsApiDto): CountryPaymentMethods {
    return {
      version: dto.version,
      methods: [...dto.methods]
        .sort((a, b) => a.position - b.position)
        .map(({ method, provider, isOpen }) => ({ method, provider, isOpen })),
    };
  },

  toAddPackApi({
    id,
    nameFr,
    nameEn,
    credits,
    priceMinor,
    version,
  }: AddCreditPackCommand): Schemas["AddCreditPackRequest"] {
    return { id, nameFr, nameEn, credits, priceMinor, version };
  },

  toRevisePackApi({
    nameFr,
    nameEn,
    credits,
    priceMinor,
    position,
    version,
  }: ReviseCreditPackCommand): Schemas["ReviseCreditPackRequest"] {
    return { nameFr, nameEn, credits, priceMinor, position, version };
  },

  toFeaturePackApi({
    packId,
    version,
  }: FeatureCreditPackCommand): Schemas["FeatureCreditPackRequest"] {
    return { packId, version };
  },

  toPackSaleApi({
    onSale,
    confirmCloseTopUp,
    version,
  }: SetCreditPackSaleCommand): Schemas["SetCreditPackSaleRequest"] {
    return { onSale, confirmCloseTopUp, version };
  },

  toPaymentMethodApi({
    isOpen,
    confirmCloseTopUp,
    version,
  }: SetPaymentMethodOpenCommand): Schemas["SetPaymentMethodRequest"] {
    return { isOpen, confirmCloseTopUp, version };
  },

  toWelcomeBonusApi({
    credits,
    version,
  }: SetWelcomeBonusCommand): Schemas["SetWelcomeBonusRequest"] {
    return { credits, version };
  },

  toDefaultLanguageApi({
    language,
    version,
  }: SetDefaultLanguageCommand): Schemas["SetDefaultLanguageRequest"] {
    return { language, version };
  },

  toUsdRateApi({
    minorPerUsd,
    version,
  }: SetUsdRateCommand): Schemas["SetUsdRateRequest"] {
    return { minorPerUsd, version };
  },
};
