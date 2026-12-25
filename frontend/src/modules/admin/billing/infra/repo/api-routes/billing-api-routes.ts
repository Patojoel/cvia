const country = (code: string) => `admin/countries/${encodeURIComponent(code)}`;
const packs = (code: string) => `${country(code)}/credit-packs`;

export const BILLING_API_ROUTES = {
  countries: "admin/countries",
  packs,
  pack: (code: string, packId: string) =>
    `${packs(code)}/${encodeURIComponent(packId)}`,
  packSale: (code: string, packId: string) =>
    `${packs(code)}/${encodeURIComponent(packId)}/sale`,
  featuredPack: (code: string) => `${country(code)}/featured-pack`,
  paymentMethods: (code: string) => `${country(code)}/payment-methods`,
  paymentMethod: (code: string, method: string) =>
    `${country(code)}/payment-methods/${encodeURIComponent(method)}`,
  welcomeBonus: (code: string) => `${country(code)}/welcome-bonus`,
  defaultLanguage: (code: string) => `${country(code)}/default-language`,
  usdRate: (currency: string) =>
    `admin/currencies/${encodeURIComponent(currency)}/usd-rate`,
};
