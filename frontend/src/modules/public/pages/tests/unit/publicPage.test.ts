import { describe, expect, it } from "vitest";

import { FakeAuthReadGateway } from "@/modules/auth/tests/unit/FakeAuthGateways";
import HttpException from "@/shared/exceptions/HttpException";
import UnauthorizedException from "@/shared/exceptions/UnauthorizedException";
import { createTestStore } from "@/shared/test-utils/createTestStore";

import { publicPagesApi } from "../../infra/api/publicPagesApi";
import { PublicPagesFactory } from "../../infra/repo/factory/PublicPagesFactory";
import { isPageGone } from "../../models/PublicPage";
import { addPrivateMeta } from "../../models/privateMeta";
import { FakePublicPagesReadGateway } from "./FakePublicPagesReadGateway";

const identity = {
  fullName: "Awa",
  headline: "Designer",
  phone: "",
  email: "awa@example.com",
  city: "Douala",
  birthDate: "",
  nationality: "",
  maritalStatus: "",
};

describe("page publique : conversion", () => {
  it("compose les adresses des images et de la photo avec le jeton", () => {
    const page = PublicPagesFactory.fromApi(
      {
        kind: "portfolio",
        language: "fr",
        hasPhoto: true,
        cv: null,
        portfolio: {
          template: "inconnu",
          identity,
          intro: "Bonjour",
          skills: ["Figma"],
          projects: [
            {
              id: "p1",
              title: "Logo",
              role: "",
              description: "",
              links: ["https://exemple.com"],
              imageIds: ["i1"],
            },
          ],
        },
      },
      "tok",
    );

    expect(page?.photoUrl).toMatch(/\/public\/tok\/photo$/);
    if (page?.kind !== "portfolio") throw new Error("portfolio attendu");
    expect(page.template).toBe("general");
    expect(page.projects[0]!.images[0]!.url).toMatch(
      /\/public\/tok\/images\/i1$/,
    );
  });

  it("un type de page inconnu n'est pas montré", () => {
    expect(
      PublicPagesFactory.fromApi(
        {
          kind: "autre",
          language: "fr",
          hasPhoto: false,
          cv: null,
          portfolio: null,
        },
        "tok",
      ),
    ).toBeNull();
  });
});

describe("page publique : lecture sans session", () => {
  it("lit la page par son jeton sans jamais lire le compte", async () => {
    const pages = new FakePublicPagesReadGateway();
    const auth = new FakeAuthReadGateway();
    const { store } = createTestStore({
      auth: { authReadGateway: auth },
      public: { pages: { publicPagesReadGateway: pages } },
    });

    const result = await store.dispatch(
      publicPagesApi.endpoints.getPublicPage.initiate("tok"),
    );

    expect(result.data?.kind).toBe("portfolio");
    expect(pages.tokens).toEqual(["tok"]);
    expect(auth.meCalls).toBe(0);
  });

  it.each([
    [new HttpException({ status: 404, message: "" }), true],
    [new UnauthorizedException(), true],
    [new HttpException({ status: 429, message: "" }), false],
    [new HttpException({ status: 500, message: "" }), false],
  ])("%o : page disparue = %s", async (failure, gone) => {
    const pages = new FakePublicPagesReadGateway();
    pages.failure = failure;
    const { store } = createTestStore({
      public: { pages: { publicPagesReadGateway: pages } },
    });

    const result = await store.dispatch(
      publicPagesApi.endpoints.getPublicPage.initiate("tok"),
    );

    expect(isPageGone(result.error as { kind: string })).toBe(gone);
  });
});

describe("page publique : confidentialité", () => {
  it("pose noindex et no-referrer, puis les retire", () => {
    const head: { name: string; content: string }[] = [];
    const doc = {
      createElement: () => {
        const meta = {
          name: "",
          content: "",
          remove: () => void head.splice(head.indexOf(meta), 1),
        };
        return meta;
      },
      head: { append: (meta: (typeof head)[number]) => void head.push(meta) },
    };

    const remove = addPrivateMeta(doc);
    expect(head.map((m) => [m.name, m.content])).toEqual([
      ["robots", "noindex,nofollow"],
      ["referrer", "no-referrer"],
    ]);

    remove();
    expect(head).toEqual([]);
  });
});
