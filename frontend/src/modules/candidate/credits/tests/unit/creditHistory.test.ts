import { createElement } from "react";
import { renderToStaticMarkup } from "react-dom/server";
import { IntlProvider } from "react-intl";
import { Provider } from "react-redux";
import { MemoryRouter } from "react-router-dom";
import { describe, expect, it, vi } from "vitest";

import type { AppStore } from "@/app/store/create-store";
import { LocaleContext } from "@/lib/i18n/context/LocaleContext";
import { FR_LOCALE_MESSAGE } from "@/lib/i18n/lang/fr";
import { createTestStore } from "@/shared/test-utils/createTestStore";

import { creditsApi } from "../../infra/api/creditsApi";
import { createGetMyCreditsLoader } from "../../infra/loaders/GetMyCreditsLoader";
import { creditsApiRoutes } from "../../infra/repo/api-routes/credits-api-routes";
import { CreditsFactory } from "../../infra/repo/factory/CreditsFactory";
import { CreditHistory } from "../../infra/ui/credits-page/components/CreditHistory";
import type { CreditEntry } from "../../models/MyCredits";
import { FakeCreditsReadGateway } from "./FakeCreditsReadGateway";

/** Le mouvement n° 1 est le plus récent ; son montant est son numéro. */
const entry = (_: unknown, index: number): CreditEntry => ({
  id: `e${index + 1}`,
  kind: "purchase",
  amount: index + 1,
  createdAt: "2026-12-28T10:00:00Z",
  expiresAt: null,
});

function setup(count: number) {
  const read = new FakeCreditsReadGateway();
  read.history = Array.from({ length: count }, entry);
  const test = createTestStore({
    candidate: { credits: { creditsReadGateway: read } },
  });
  return { ...test, read };
}

/** L'historique à cette adresse, sa page déjà lue. */
async function render(count: number, search = "", page = 1, size = 10) {
  const { store } = setup(count);
  await store.dispatch(
    creditsApi.endpoints.listMyCreditEntries.initiate({ page, size }),
  );
  const html = renderToStaticMarkup(
    createElement(Provider, {
      store,
      children: createElement(
        LocaleContext.Provider,
        {
          value: {
            locale: "fr-FR",
            language: "Fr",
            setLanguage: () => undefined,
          },
        },
        createElement(
          IntlProvider,
          { locale: "fr-FR", messages: FR_LOCALE_MESSAGE },
          createElement(
            MemoryRouter,
            { initialEntries: [`/app/credits${search}`] },
            createElement(CreditHistory),
          ),
        ),
      ),
    }),
  );
  return html.replaceAll("&#x27;", "'");
}

const amounts = (html: string) =>
  [...html.matchAll(/>\+(\d+)</g)].map(([, amount]) => Number(amount));

describe("Tout l'historique des crédits, page par page (UC-021 R9)", () => {
  it("montre la page de l'adresse et combien il y en a", async () => {
    const html = await render(63, "?page=7", 7);

    expect(amounts(html)).toEqual([61, 62, 63]);
    expect(html).toContain('aria-current="page"');
    expect(html).toContain("63");
  });

  it("n'a pas de boutons de page quand tout tient à l'écran", async () => {
    const html = await render(10);

    expect(amounts(html)).toHaveLength(10);
    expect(html).not.toContain("<nav");
  });

  it("dit que rien n'a encore bougé", async () =>
    expect(await render(0)).toContain(
      FR_LOCALE_MESSAGE["pages.credits.historyEmpty"],
    ));

  it("la route prépare la page demandée par l'adresse", async () => {
    const { store, read } = setup(63);

    await createGetMyCreditsLoader(store as AppStore)({
      request: new Request("http://localhost/app/credits?page=3&size=20"),
      params: {},
    } as never);

    await vi.waitFor(() =>
      expect(read.historyCalls).toEqual([{ page: 3, size: 20 }]),
    );
  });

  it("parle le contrat de l'API", () => {
    expect(creditsApiRoutes.myCreditEntries({ page: 2, size: 20 })).toBe(
      "me/credits/entries?page=2&size=20",
    );
    expect(
      CreditsFactory.entriesFromApi({
        entries: [
          {
            id: "e1",
            kind: "un genre nouveau",
            amount: 5,
            createdAt: "2026-12-28T10:00:00Z",
            expiresAt: null,
          },
        ],
        page: 2,
        total: 11,
      }),
    ).toEqual({
      entries: [
        {
          id: "e1",
          kind: "other",
          amount: 5,
          createdAt: "2026-12-28T10:00:00Z",
          expiresAt: null,
        },
      ],
      page: 2,
      total: 11,
    });
  });
});
