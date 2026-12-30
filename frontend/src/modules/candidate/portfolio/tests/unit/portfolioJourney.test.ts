import { describe, expect, it } from "vitest";

import type { SuccessMessage } from "@/app/store/announce-when";
import { createTestStore } from "@/shared/test-utils/createTestStore";

import { editGlobalCvAsync } from "../../../cvs/usecases/edit-global-cv/EditGlobalCvAsync";
import { emptyCvDocument } from "../../../cvs/models/CvDocument";
import { canTakeAddress } from "../../models/siteAddress";
import { portfolioApi } from "../../infra/api/portfolioApi";
import { createPortfolioPageLoader } from "../../infra/loaders/PortfolioLoaders";
import { PortfolioFactory } from "../../infra/repo/factory/PortfolioFactory";
import { deletePortfolioProjectAsync } from "../../usecases/delete-portfolio-project/DeletePortfolioProjectAsync";
import { publishSiteAsync } from "../../usecases/publish-site/PublishSiteAsync";
import { savePortfolioAsync } from "../../usecases/save-portfolio/SavePortfolioAsync";
import {
  submitProjectAsync,
  type PhotoOutcome,
} from "../../usecases/submit-project/SubmitProjectAsync";
import { unpublishSiteAsync } from "../../usecases/unpublish-site/UnpublishSiteAsync";
import {
  aPortfolio,
  FakePortfolioReadGateway,
  FakePortfolioWriteGateway,
} from "./FakePortfolioGateways";

const setup = () => {
  const read = new FakePortfolioReadGateway();
  const write = new FakePortfolioWriteGateway();
  const shown: string[] = [];
  const { store, dispatch } = createTestStore({
    announce: (success: SuccessMessage) => void shown.push(success.id),
    candidate: {
      portfolio: { portfolioReadGateway: read, portfolioWriteGateway: write },
    },
  });
  return { read, write, shown, store, dispatch };
};

const project = {
  projectId: "p1",
  title: "Robe",
  role: "",
  year: "",
  place: "",
  description: "",
  links: [],
};

const photos = ["i1", "i2"].map((id) => ({ id, file: new Blob([id]) }));

const hooks = () => {
  const outcomes: [string, PhotoOutcome][] = [];
  return {
    outcomes,
    reduce: async (file: Blob) => file,
    onPhoto: (id: string, outcome: PhotoOutcome) =>
      void outcomes.push([id, outcome]),
  };
};

describe("ajouter une réalisation (UC-116 R4 et R5)", () => {
  it("enregistre la réalisation, puis les photos une par une", async () => {
    const { write, shown, dispatch } = setup();

    const result = await dispatch(
      submitProjectAsync(
        { project, intent: "add", photos, otherFailed: 0 },
        hooks(),
      ),
    );

    expect(write.calls).toEqual([
      project,
      expect.objectContaining({ imageId: "i1" }),
      expect.objectContaining({ imageId: "i2" }),
    ]);
    expect(result).toEqual({ status: "saved", failed: 0, error: null });
    expect(shown).toEqual(["success.portfolioProjectAdded"]);
  });

  it("une photo en échec n'efface rien, puis se renvoie seule", async () => {
    const { write, shown, dispatch } = setup();
    write.refusedImages.add("i2");
    const first = hooks();

    const result = await dispatch(
      submitProjectAsync(
        { project, intent: "add", photos, otherFailed: 0 },
        first,
      ),
    );

    expect(result).toMatchObject({ status: "saved", failed: 1 });
    expect(first.outcomes).toContainEqual(["i2", "failed"]);
    expect(write.calls).toHaveLength(2);
    expect(shown).toEqual([]);

    write.refusedImages.clear();
    await dispatch(
      submitProjectAsync(
        { project, intent: "add", photos: [photos[1]!], otherFailed: 0 },
        hooks(),
      ),
    );

    expect(write.calls.at(-1)).toMatchObject({ imageId: "i2" });
    expect(shown).toEqual(["success.portfolioProjectAdded"]);
  });

  it("n'annonce pas tant qu'une autre photo reste à renvoyer", async () => {
    const { shown, dispatch } = setup();

    await dispatch(
      submitProjectAsync(
        { project, intent: "add", photos: [photos[0]!], otherFailed: 1 },
        hooks(),
      ),
    );

    expect(shown).toEqual([]);
  });

  it("une réalisation refusée n'envoie aucune photo", async () => {
    const { write, shown, dispatch } = setup();
    write.failure = new Error("refus");

    const result = await dispatch(
      submitProjectAsync(
        { project, intent: "add", photos, otherFailed: 0 },
        hooks(),
      ),
    );

    expect(result.status).toBe("refused");
    expect(write.calls).toEqual([]);
    expect(shown).toEqual([]);
  });

  it("une photo illisible est écartée, les autres partent", async () => {
    const { write, dispatch } = setup();
    const listen = hooks();

    await dispatch(
      submitProjectAsync(
        { project, intent: "add", photos, otherFailed: 0 },
        {
          ...listen,
          reduce: async (file) => {
            if (file === photos[0]!.file) throw new Error("illisible");
            return file;
          },
        },
      ),
    );

    expect(listen.outcomes).toContainEqual(["i1", "unreadable"]);
    expect(write.calls).toHaveLength(2);
  });

  it("une réalisation modifiée le dit autrement", async () => {
    const { shown, dispatch } = setup();

    await dispatch(
      submitProjectAsync(
        { project, intent: "edit", photos: [], otherFailed: 0 },
        hooks(),
      ),
    );

    expect(shown).toEqual(["success.portfolioProjectSaved"]);
  });
});

describe("annonces (UC-117 R4)", () => {
  it("dit ce qui vient de changer", async () => {
    const { shown, dispatch } = setup();
    const save = (intent: "style" | "texts" | "journey") =>
      dispatch(
        savePortfolioAsync(
          PortfolioFactory.toSaveCommand(aPortfolio(), intent),
        ),
      );
    const publish = (intent: "publish" | "settings" | "journey") =>
      dispatch(
        publishSiteAsync({
          address: "awa",
          showsPhone: false,
          isListed: false,
          intent,
        }),
      );

    await save("style");
    await save("texts");
    await dispatch(deletePortfolioProjectAsync({ projectId: "p1" }));
    await publish("publish");
    await publish("settings");
    await dispatch(unpublishSiteAsync());
    // Dans le parcours guidé, l'étape cochée et la barre du bas le disent déjà.
    await save("journey");
    await publish("journey");

    expect(shown).toEqual([
      "success.portfolioStyleSaved",
      "success.portfolioTextsSaved",
      "success.portfolioProjectRemoved",
      "success.portfolioOnline",
      "success.portfolioAddressSaved",
      "success.portfolioOffline",
    ]);
  });

  it("l'adresse ajoutée au CV ne dit pas « CV global enregistré »", async () => {
    const { shown, dispatch } = setup();
    const command = { version: 1, document: emptyCvDocument() };

    await dispatch(
      editGlobalCvAsync({
        ...command,
        announcement: "success.portfolioAddressOnCv",
      }),
    );
    await dispatch(editGlobalCvAsync(command));

    expect(shown).toEqual([
      "success.portfolioAddressOnCv",
      "success.globalCvSaved",
    ]);
  });
});

describe("ouvrir « Mon portfolio » (UC-116 R1)", () => {
  const load = async (portfolio = aPortfolio()) => {
    const { read, store } = setup();
    read.portfolio = portfolio;
    const loader = createPortfolioPageLoader(store as never);
    return { result: (await loader({} as never, {})) as unknown, store };
  };

  it("mène au parcours tant qu'il n'y a rien", async () => {
    const { result } = await load();
    expect((result as Response).headers.get("Location")).toBe(
      "/app/cvs/portfolio/create",
    );
  });

  it("montre la page ensuite, avec le portfolio déjà lu", async () => {
    const { result, store } = await load(
      aPortfolio({
        site: {
          address: "awa",
          isOnline: false,
          showsPhone: false,
          isListed: false,
        },
      }),
    );
    expect(result).toBeNull();
    expect(
      portfolioApi.endpoints.getMyPortfolio.select()(store.getState()).data,
    ).toBeDefined();
  });
});

describe("adresse (UC-110)", () => {
  it("se met en ligne libre, actuelle, ou sans réponse", () => {
    expect(canTakeAddress({ kind: "free" })).toBe(true);
    expect(canTakeAddress({ kind: "current" })).toBe(true);
    expect(canTakeAddress({ kind: "unknown" })).toBe(true);
    expect(canTakeAddress({ kind: "checking" })).toBe(false);
    expect(canTakeAddress({ kind: "tooShort" })).toBe(false);
    expect(canTakeAddress({ kind: "taken", suggestion: null })).toBe(false);
  });
});
