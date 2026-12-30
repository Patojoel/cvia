import { APP_ROUTES } from "@/app/router/appRoutes";

export const ADMIN_ROUTES = {
  base: APP_ROUTES.admin,
  accounts: "accounts",
  account: "accounts/:userId",
  correction: "accounts/:userId/correction",
  packs: "packs",
  newPack: "packs/new",
  pack: "packs/:packId",
  paymentMethods: "payment-methods",
  country: "country",
  aiCosts: "ai-costs",
  prompts: "prompts",
  metrics: "metrics",
  journal: "journal",
} as const;

const at = (path: string) => `${ADMIN_ROUTES.base}/${path}`;
const ofCountry = (path: string, countryCode: string) =>
  `${at(path)}?country=${encodeURIComponent(countryCode)}`;

export const adminPaths = {
  home: ADMIN_ROUTES.base,
  accounts: at(ADMIN_ROUTES.accounts),
  account: (userId: string) => at(`accounts/${encodeURIComponent(userId)}`),
  correction: (userId: string) =>
    at(`accounts/${encodeURIComponent(userId)}/correction`),
  packs: at(ADMIN_ROUTES.packs),
  packList: (countryCode: string) => ofCountry(ADMIN_ROUTES.packs, countryCode),
  newPack: (countryCode: string) =>
    ofCountry(ADMIN_ROUTES.newPack, countryCode),
  pack: (packId: string, countryCode: string) =>
    ofCountry(`packs/${encodeURIComponent(packId)}`, countryCode),
  paymentMethods: at(ADMIN_ROUTES.paymentMethods),
  country: at(ADMIN_ROUTES.country),
  aiCosts: at(ADMIN_ROUTES.aiCosts),
  prompts: at(ADMIN_ROUTES.prompts),
  metrics: at(ADMIN_ROUTES.metrics),
  journal: at(ADMIN_ROUTES.journal),
} as const;
