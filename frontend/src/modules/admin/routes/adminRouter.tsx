import type { RouteObject } from "react-router-dom";

import type { AppStore } from "@/app/store/create-store";
import { startAppListening } from "@/app/store/listener";
import { announceSuccess } from "@/app/store/toast-announce";
import { crumbs, type AppCrumb } from "@/components/app-shell";
import { AppLoader } from "@/components/feedback/Loaders";
import { createRequireSessionLoader } from "@/modules/auth/infra/loaders/sessionLoaders";
import { readPaging } from "@/shared/utils/pagination";

import { registerAdminInvalidations } from "../config/adminCacheInvalidations";
import { registerAdminSuccesses } from "../config/adminSuccesses";
import { AdminGate } from "../layouts/AdminGate";
import { createAdminLoader } from "../loaders/adminLoaders";
import { adminAiApi } from "../ai/infra/api/aiApi";
import { adminAuditApi } from "../audit/infra/api/auditApi";
import { readActionFilter } from "../audit/models/AuditEntry";
import { adminBillingApi } from "../billing/infra/api/billingApi";
import { adminCatalogApi } from "../catalog/infra/api/catalogApi";
import { adminMetricsApi } from "../metrics/infra/api/metricsApi";
import { ADMIN_ROUTES, adminPaths } from "./adminRoutes";

// Enregistrées ici, et non dans app/store : ce code n'arrive qu'avec l'espace admin.
registerAdminInvalidations(startAppListening);
registerAdminSuccesses(startAppListening, announceSuccess);

const accounts: AppCrumb = {
  titleId: "admin.nav.accounts",
  href: adminPaths.accounts,
};
const account: AppCrumb = {
  titleId: "admin.sheet.title",
  href: `${ADMIN_ROUTES.base}/${ADMIN_ROUTES.account}`,
};
const packs: AppCrumb = { titleId: "admin.nav.packs", href: adminPaths.packs };
const sources: AppCrumb = {
  titleId: "admin.nav.sources",
  href: adminPaths.sources,
};
const countrySources: AppCrumb = {
  titleId: "admin.catalog.sites",
  href: `${ADMIN_ROUTES.base}/${ADMIN_ROUTES.countrySources}`,
};

/**
 * Espace administration (A01 à A10), ajouté au routeur à sa première
 * ouverture (`patchRoutesOnNavigation`). Le rôle se vérifie dans `AdminGate` ;
 * l'API le revérifie à chaque demande (RC2).
 */
export const adminRoutes = (store: AppStore): RouteObject[] => {
  const countries = createAdminLoader(store, () => {
    void store.dispatch(
      adminBillingApi.util.prefetch("listCountrySettings", undefined, {}),
    );
  });

  return [
    {
      id: "admin",
      path: ADMIN_ROUTES.base,
      HydrateFallback: AppLoader,
      loader: createRequireSessionLoader(store),
      Component: AdminGate,
      children: [
        {
          index: true,
          loader: countries,
          lazy: {
            Component: async () =>
              (await import("../home/infra/ui/home-page/AdminHomeView"))
                .AdminHomeView,
          },
        },
        {
          path: ADMIN_ROUTES.accounts,
          lazy: {
            Component: async () =>
              (
                await import("../accounts/infra/ui/search-page/AccountSearchView")
              ).AccountSearchView,
          },
        },
        {
          path: ADMIN_ROUTES.account,
          handle: crumbs(accounts, { titleId: "admin.sheet.title" }),
          lazy: {
            Component: async () =>
              (await import("../accounts/infra/ui/account-page/AccountView"))
                .AccountView,
          },
        },
        {
          path: ADMIN_ROUTES.correction,
          handle: crumbs(accounts, account, {
            titleId: "admin.correction.title",
          }),
          lazy: {
            Component: async () =>
              (
                await import("../accounts/infra/ui/correction-page/CorrectionView")
              ).CorrectionView,
          },
        },
        {
          path: ADMIN_ROUTES.packs,
          loader: countries,
          lazy: {
            Component: async () =>
              (await import("../billing/infra/ui/packs-page/PacksView"))
                .PacksView,
          },
        },
        {
          path: ADMIN_ROUTES.newPack,
          handle: crumbs(packs, { titleId: "admin.packs.new" }),
          loader: countries,
          lazy: {
            Component: async () =>
              (await import("../billing/infra/ui/pack-form-page/PackFormView"))
                .PackFormView,
          },
        },
        {
          path: ADMIN_ROUTES.pack,
          handle: crumbs(packs, { titleId: "admin.packs.edit" }),
          loader: countries,
          lazy: {
            Component: async () =>
              (await import("../billing/infra/ui/pack-form-page/PackFormView"))
                .PackFormView,
          },
        },
        {
          path: ADMIN_ROUTES.paymentMethods,
          loader: countries,
          lazy: {
            Component: async () =>
              (
                await import("../billing/infra/ui/payment-methods-page/PaymentMethodsView")
              ).PaymentMethodsView,
          },
        },
        {
          path: ADMIN_ROUTES.country,
          loader: countries,
          lazy: {
            Component: async () =>
              (await import("../billing/infra/ui/country-page/CountryView"))
                .CountryView,
          },
        },
        {
          path: ADMIN_ROUTES.aiCosts,
          loader: createAdminLoader(store, () => {
            void store.dispatch(
              adminAiApi.util.prefetch(
                "getAiCosts",
                { period: "30d", groupBy: "action" },
                {},
              ),
            );
          }),
          lazy: {
            Component: async () =>
              (await import("../ai/infra/ui/costs-page/AiCostsView"))
                .AiCostsView,
          },
        },
        {
          path: ADMIN_ROUTES.prompts,
          loader: createAdminLoader(store, () => {
            void store.dispatch(
              adminAiApi.util.prefetch("listPrompts", undefined, {}),
            );
          }),
          lazy: {
            Component: async () =>
              (await import("../ai/infra/ui/prompts-page/PromptsView"))
                .PromptsView,
          },
        },
        {
          path: ADMIN_ROUTES.metrics,
          loader: createAdminLoader(store, () => {
            void store.dispatch(
              adminMetricsApi.util.prefetch(
                "getBetaMetrics",
                { period: "30d", countryCode: null, language: null },
                {},
              ),
            );
          }),
          lazy: {
            Component: async () =>
              (await import("../metrics/infra/ui/metrics-page/MetricsView"))
                .MetricsView,
          },
        },
        {
          path: ADMIN_ROUTES.sources,
          loader: createAdminLoader(store, () => {
            void store.dispatch(
              adminCatalogApi.util.prefetch(
                "getCatalogOverview",
                undefined,
                {},
              ),
            );
          }),
          lazy: {
            Component: async () =>
              (await import("../catalog/infra/ui/catalog-page/CatalogView"))
                .CatalogView,
          },
        },
        {
          path: ADMIN_ROUTES.searchReport,
          handle: crumbs(sources, { titleId: "admin.report.title" }),
          lazy: {
            Component: async () =>
              (await import("../catalog/infra/ui/report-page/ReportView"))
                .ReportView,
          },
        },
        {
          path: ADMIN_ROUTES.catalogPostings,
          handle: crumbs(sources, { titleId: "admin.postings.title" }),
          lazy: {
            Component: async () =>
              (await import("../catalog/infra/ui/postings-page/PostingsView"))
                .PostingsView,
          },
        },
        {
          path: ADMIN_ROUTES.countrySources,
          handle: crumbs(sources, { titleId: "admin.catalog.sites" }),
          lazy: {
            Component: async () =>
              (await import("../catalog/infra/ui/sources-page/SourcesView"))
                .SourcesView,
          },
        },
        {
          path: ADMIN_ROUTES.source,
          handle: crumbs(sources, countrySources, {
            titleId: "admin.source.title",
          }),
          lazy: {
            Component: async () =>
              (
                await import("../catalog/infra/ui/source-page/SourceControlView")
              ).SourceControlView,
          },
        },
        {
          path: ADMIN_ROUTES.journal,
          loader: createAdminLoader(store, (params) => {
            void store.dispatch(
              adminAuditApi.util.prefetch(
                "listAuditEntries",
                {
                  action: readActionFilter(params.get("action")),
                  ...readPaging(params),
                },
                {},
              ),
            );
          }),
          lazy: {
            Component: async () =>
              (await import("../audit/infra/ui/journal-page/JournalView"))
                .JournalView,
          },
        },
        {
          path: "*",
          lazy: {
            Component: async () =>
              (
                await import("@/modules/candidate/not-found/infra/ui/not-found-page/NotFoundPageView")
              ).NotFoundPageView,
          },
        },
      ],
    },
  ];
};
