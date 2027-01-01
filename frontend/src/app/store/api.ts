import {
  createApi,
  fakeBaseQuery,
  type BaseQueryApi,
} from "@reduxjs/toolkit/query/react";

import type { AppDependencies } from "@/app/config/dependencies";
import { getErrorState, type ErrorState } from "@/shared/errors/getErrorState";

/**
 * API RTK Query unique de l'application. Chaque module y ajoute ses lectures
 * avec `api.injectEndpoints` dans `infra/api/<module>Api.ts`.
 * Tout nouveau type de tag se déclare dans `tagTypes`.
 */
export const api = createApi({
  reducerPath: "api",
  baseQuery: fakeBaseQuery<ErrorState>(),
  tagTypes: [
    "AdminAccounts",
    "AdminAudit",
    "AdminCountries",
    "AdminJobCatalog",
    "AdminPacks",
    "AdminPaymentMethods",
    "AdminPrompts",
    "AiJobs",
    "ApiStatus",
    "Applications",
    "Countries",
    "CreditPacks",
    "Credits",
    "CoverLetters",
    "CvDraft",
    "CvScores",
    "CvVersions",
    "CvStyle",
    "CvLayout",
    "CvPhoto",
    "CvImports",
    "GlobalCv",
    "JobAlerts",
    "JobOffers",
    "JobSearches",
    "MyOffers",
    "Notifications",
    "OfferComparisons",
    "PaymentMethods",
    "Payments",
    "Portfolio",
    "PortfolioAddress",
    "PublicLinks",
    "Referral",
    "Session",
    "TailoredCvs",
  ],
  endpoints: () => ({}),
});

/** Construit une `queryFn` qui lit via un gateway injecté (`extraArgument`). */
export const gatewayQuery =
  <TResult, TArg>(
    read: (
      dependencies: AppDependencies,
      arg: TArg,
      signal: AbortSignal,
    ) => Promise<TResult>,
  ) =>
  async (
    arg: TArg,
    { extra, signal }: BaseQueryApi,
  ): Promise<{ data: TResult } | { error: ErrorState }> => {
    try {
      return { data: await read(extra as AppDependencies, arg, signal) };
    } catch (error: unknown) {
      return { error: getErrorState(error) };
    }
  };
