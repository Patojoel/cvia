import { createElement, type ReactElement } from "react";
import { renderToStaticMarkup } from "react-dom/server";
import { IntlProvider } from "react-intl";
import { Provider } from "react-redux";
import { MemoryRouter } from "react-router-dom";
import { describe, expect, it } from "vitest";

import { LocaleContext } from "@/lib/i18n/context/LocaleContext";
import { EN_LOCALE_MESSAGE } from "@/lib/i18n/lang/en";
import { FR_LOCALE_MESSAGE } from "@/lib/i18n/lang/fr";
import type { LanguageType } from "@/lib/i18n/type/LanguageType";
import { authApi } from "@/modules/auth/infra/api/authApi";
import type { SessionUser } from "@/modules/auth/models/SessionUser";
import { FakeAuthReadGateway } from "@/modules/auth/tests/unit/FakeAuthGateways";
import { HomeCreditsPill } from "@/modules/candidate/home/infra/ui/home-page/components/HomeCredits";
import { createTestStore } from "@/shared/test-utils/createTestStore";

import { creditsApi } from "../../infra/api/creditsApi";
import { CreditPrice } from "../../infra/ui/credit-price/CreditPrice";
import { CreditPacksSection } from "../../infra/ui/credits-page/components/CreditPacksSection";
import { OfferedCreditsView } from "../../infra/ui/offered-credits/OfferedCreditsView";
import { TopUpAction } from "../../infra/ui/top-up/TopUpAction";
import { TopUpCardView } from "../../infra/ui/top-up/TopUpCardView";
import {
  WaitingCreditsCard,
  WaitingCreditsView,
} from "../../infra/ui/waiting-credits/WaitingCreditsView";
import { NO_PACKS, type CreditPacks } from "../../models/CreditPack";
import type { MyCredits } from "../../models/MyCredits";
import type { PaymentMethodCode } from "../../models/Payment";
import { FakeCreditsReadGateway } from "./FakeCreditsReadGateway";

const GOOGLE_ACCOUNT: SessionUser = {
  id: "u1",
  countryCode: "CM",
  uiLanguage: "fr",
  phoneNumber: null,
  email: "awa@exemple.cm",
  emailVerified: true,
  hasGoogleSignIn: true,
  isAdmin: false,
};
const WITH_NUMBER = { ...GOOGLE_ACCOUNT, phoneNumber: "+237612345678" };

const NOTHING: MyCredits = {
  balance: 0,
  offered: 0,
  entries: [],
  pendingWelcomeBonus: 0,
};
const WAITING: MyCredits = { ...NOTHING, pendingWelcomeBonus: 5 };
const WELCOMED: MyCredits = {
  ...NOTHING,
  balance: 5,
  offered: 5,
  entries: [
    {
      id: "e1",
      kind: "welcome_bonus",
      amount: 5,
      createdAt: "2026-12-28T10:00:00Z",
      expiresAt: "2099-03-28T10:00:00Z",
    },
  ],
};

/** La recharge du pays du compte : ses packs et ses moyens de paiement. */
interface TopUp {
  packs: CreditPacks;
  methods: PaymentMethodCode[];
}
const TOP_UP_CLOSED: TopUp = { packs: NO_PACKS, methods: [] };
const TOP_UP_OPEN: TopUp = {
  packs: {
    currency: "XAF",
    packs: [
      {
        id: "p1",
        name: "Découverte",
        credits: 5,
        priceMinor: 1000,
        isFeatured: false,
      },
    ],
  },
  methods: ["mtn_momo", "orange_money"],
};

/** Le composant, pour ce compte et ce solde déjà lus. */
async function render(
  element: ReactElement,
  me: SessionUser,
  credits: MyCredits,
  language: LanguageType = "Fr",
  topUp: TopUp = TOP_UP_CLOSED,
) {
  const creditsReadGateway = new FakeCreditsReadGateway(async () => credits);
  creditsReadGateway.packsAnswer = async () => topUp.packs;
  creditsReadGateway.methodsAnswer = async () => topUp.methods;
  const authReadGateway = new FakeAuthReadGateway();
  authReadGateway.me = async () => me;
  const { store } = createTestStore({
    auth: { authReadGateway },
    candidate: { credits: { creditsReadGateway } },
  });
  await store.dispatch(authApi.endpoints.getMe.initiate());
  await store.dispatch(creditsApi.endpoints.getMyCredits.initiate());
  await store.dispatch(creditsApi.endpoints.getMyCreditPacks.initiate());
  await store.dispatch(creditsApi.endpoints.getMyPaymentMethods.initiate());

  const locale = language === "Fr" ? "fr-FR" : "en-US";
  const html = renderToStaticMarkup(
    createElement(Provider, {
      store,
      children: createElement(
        LocaleContext.Provider,
        { value: { locale, language, setLanguage: () => undefined } },
        createElement(
          IntlProvider,
          {
            locale,
            messages: language === "Fr" ? FR_LOCALE_MESSAGE : EN_LOCALE_MESSAGE,
          },
          createElement(MemoryRouter, null, element),
        ),
      ),
    }),
  );
  return html.replaceAll(/[\u00a0\u202f]/g, " ").replaceAll("&#x27;", "'");
}

describe("Le prix dit ce qui est offert (UC-021 R13)", () => {
  const price = createElement(CreditPrice, { cost: 3 });

  it.each([
    ["Fr", WELCOMED, "3 crédits offerts"],
    ["Fr", { ...WELCOMED, balance: 12, offered: 1 }, "3 crédits dont 1 offert"],
    ["Fr", { ...WELCOMED, balance: 12, offered: 0 }, "3 crédits"],
    ["En", WELCOMED, "3 free credits"],
    ["En", { ...WELCOMED, balance: 12, offered: 1 }, "3 credits (1 free)"],
    ["En", { ...WELCOMED, balance: 12, offered: 0 }, "3 credits"],
  ] as const)("%s : %#", async (language, credits, expected) => {
    expect(await render(price, WITH_NUMBER, credits, language)).toContain(
      `>${expected}<`,
    );
  });
});

describe("Les crédits qui attendent un numéro (UC-021 R12)", () => {
  const card = createElement(WaitingCreditsView);

  it("un compte Google lit combien l'attendent et comment les recevoir", async () => {
    const html = await render(card, GOOGLE_ACCOUNT, WAITING);

    expect(html).toContain("5 crédits offerts vous attendent");
    expect(html).toContain("Vérifier mon numéro");
  });

  it("rien pour un compte qui a son numéro, ni quand le pays n'offre rien", async () => {
    expect(await render(card, WITH_NUMBER, WELCOMED)).toBe("");
    expect(await render(card, GOOGLE_ACCOUNT, NOTHING)).toBe("");
  });

  it("un numéro déjà servi : l'écran le dit au lieu de se taire", async () => {
    const html = await render(
      createElement(WaitingCreditsCard, {
        waiting: {
          count: 0,
          arrival: "missing",
          isSheetOpen: false,
          setSheetOpen: () => undefined,
          verify: () => undefined,
        },
      }),
      WITH_NUMBER,
      NOTHING,
    );

    expect(html).toContain("Aucun crédit ajouté");
    expect(html).toContain("déjà reçu");
  });

  it("solde trop court : recevoir ses crédits offerts passe avant recharger", async () => {
    const action = createElement(TopUpAction);
    const waiting = await render(action, GOOGLE_ACCOUNT, WAITING);

    expect(waiting).toContain("Recevoir mes 5 crédits offerts");
    expect(waiting).not.toContain("Recharger");
    expect(await render(action, WITH_NUMBER, NOTHING)).toContain(
      "Recharger mes crédits",
    );
  });
});

describe("Les crédits offerts reçus (UC-021 R11)", () => {
  const card = createElement(OfferedCreditsView);

  it("disent leur nombre et leur échéance", async () => {
    const html = await render(card, WITH_NUMBER, WELCOMED);

    expect(html).toContain("5 crédits offerts pour commencer");
    expect(html).toContain("28 mars 2099");
  });

  it("n'apparaissent pas quand il n'en reste plus", async () => {
    expect(
      await render(card, WITH_NUMBER, { ...WELCOMED, balance: 0, offered: 0 }),
    ).toBe("");
  });
});

describe("Recharger depuis l'accueil (UC-022)", () => {
  const card = createElement(TopUpCardView);
  const pill = createElement(HomeCreditsPill);

  it("la carte mène à la recharge et montre les opérateurs du pays", async () => {
    const html = await render(card, WITH_NUMBER, WELCOMED, "Fr", TOP_UP_OPEN);

    expect(html).toContain('href="/app/credits"');
    expect(html).toContain("Recharger mes crédits");
    expect(html).toContain('alt="MTN MoMo"');
    expect(html).toContain('alt="Orange Money"');
  });

  it("un seul opérateur dans le pays : un seul logo", async () => {
    const html = await render(card, WITH_NUMBER, WELCOMED, "En", {
      ...TOP_UP_OPEN,
      methods: ["other", "orange_money"],
    });

    expect(html).toContain("Top up my credits");
    expect(html).toContain('alt="Orange Money"');
    expect(html).not.toContain("MTN");
  });

  it("le solde de l'en-tête dit aussi « Recharger »", async () => {
    const html = await render(pill, WITH_NUMBER, WELCOMED, "Fr", TOP_UP_OPEN);

    expect(html).toContain('href="/app/credits"');
    expect(html).toContain("5 crédits");
    expect(html).toContain("Recharger");
  });

  it.each([
    ["aucun pack", { ...TOP_UP_OPEN, packs: NO_PACKS }],
    ["aucun opérateur connu", { ...TOP_UP_OPEN, methods: ["other"] }],
  ] as const)(
    "recharge fermée dans le pays (%s) : rien ne la promet",
    async (_reason, topUp) => {
      const closed = { packs: topUp.packs, methods: [...topUp.methods] };

      expect(await render(card, WITH_NUMBER, WELCOMED, "Fr", closed)).toBe("");
      const html = await render(pill, WITH_NUMBER, WELCOMED, "Fr", closed);
      expect(html).toContain("5 crédits");
      expect(html).not.toContain("Recharger");
    },
  );
});

describe("Les packs en vente (UC-022 R2, R3)", () => {
  const section = createElement(CreditPacksSection);
  const packs = [
    { id: "p1", name: "Découverte", credits: 10, priceMinor: 1000 },
    { id: "p2", name: "Candidat", credits: 30, priceMinor: 2500 },
  ].map((pack, index) => ({ ...pack, isFeatured: index === 1 }));
  const open = { ...TOP_UP_OPEN, packs: { currency: "XAF", packs } };

  it("chaque carte dit ses crédits, son prix, ce qu'elle permet, et mène au paiement", async () => {
    const html = await render(section, WITH_NUMBER, NOTHING, "Fr", open);

    expect(html).toContain('href="/app/credits/pay/p2"');
    expect(html).toContain("30 crédits");
    expect(html).toContain("2 500 FCFA");
    expect(html).toContain("83 FCFA le crédit");
    expect(html).toContain("10 CV adaptés");
    expect(html).toContain("ou 6 recherches d'offres");
    expect(html.match(/Le plus choisi/g)).toHaveLength(1);
  });

  it("recharge fermée : aucune carte, et on peut vérifier à nouveau", async () => {
    const html = await render(section, WITH_NUMBER, NOTHING);

    expect(html).toContain("pas encore ouverte");
    expect(html).toContain("Vérifier à nouveau");
    expect(html).not.toContain("/pay/");
  });
});
