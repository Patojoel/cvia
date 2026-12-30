import { describe, expect, it } from "vitest";

import type { AppDispatch } from "@/app/store/create-store";
import HttpException from "@/shared/exceptions/HttpException";
import { createTestStore } from "@/shared/test-utils/createTestStore";

import { FakeCreditsReadGateway } from "../../../credits/tests/unit/FakeCreditsReadGateway";
import { creditsApi } from "../../../credits/infra/api/creditsApi";
import { portfolioApi } from "../../infra/api/portfolioApi";
import {
  PortfolioFactory,
  type MyPortfolioApiDto,
} from "../../infra/repo/factory/PortfolioFactory";
import { publishSiteAsync } from "../../usecases/publish-site/PublishSiteAsync";
import { unpublishSiteAsync } from "../../usecases/unpublish-site/UnpublishSiteAsync";
import { createGlobalCvAsync } from "../../../cvs/usecases/create-global-cv/CreateGlobalCvAsync";
import { deleteGlobalCvAsync } from "../../../cvs/usecases/delete-global-cv/DeleteGlobalCvAsync";
import { editGlobalCvAsync } from "../../../cvs/usecases/edit-global-cv/EditGlobalCvAsync";
import { emptyCvDocument } from "../../../cvs/models/CvDocument";
import { addPortfolioImageAsync } from "../../usecases/add-portfolio-image/AddPortfolioImageAsync";
import { deletePortfolioImageAsync } from "../../usecases/delete-portfolio-image/DeletePortfolioImageAsync";
import { deletePortfolioProjectAsync } from "../../usecases/delete-portfolio-project/DeletePortfolioProjectAsync";
import { requestProjectDescriptionAsync } from "../../usecases/request-project-description/RequestProjectDescriptionAsync";
import { savePortfolioAsync } from "../../usecases/save-portfolio/SavePortfolioAsync";
import { savePortfolioProjectAsync } from "../../usecases/save-portfolio-project/SavePortfolioProjectAsync";
import {
  FakePortfolioReadGateway,
  FakePortfolioWriteGateway,
  aPortfolio,
} from "./FakePortfolioGateways";

const setup = () => {
  const read = new FakePortfolioReadGateway();
  const write = new FakePortfolioWriteGateway();
  const credits = new FakeCreditsReadGateway();
  const { store, dispatch } = createTestStore({
    candidate: {
      portfolio: {
        portfolioReadGateway: read,
        portfolioWriteGateway: write,
      },
      credits: { creditsReadGateway: credits },
    },
  });
  return { read, write, credits, store, dispatch };
};

const settle = () => new Promise((resolve) => setTimeout(resolve, 10));

describe("portfolio", () => {
  it("lit le portfolio du compte", async () => {
    const { store } = setup();
    await store.dispatch(portfolioApi.endpoints.getMyPortfolio.initiate());
    expect(
      portfolioApi.endpoints.getMyPortfolio.select()(store.getState()).data
        ?.template,
    ).toBe("mosaique");
  });

  it.each([
    [
      "l'apparence",
      (dispatch: AppDispatch) =>
        dispatch(
          savePortfolioAsync(
            PortfolioFactory.toSaveCommand(aPortfolio(), "style"),
          ),
        ).unwrap(),
    ],
    [
      "la mise en ligne",
      (dispatch: AppDispatch) =>
        dispatch(
          publishSiteAsync({
            address: "awa",
            showsPhone: false,
            isListed: false,
            intent: "publish",
          }),
        ).unwrap(),
    ],
    [
      "le retrait du site",
      (dispatch: AppDispatch) => dispatch(unpublishSiteAsync()).unwrap(),
    ],
    [
      "la création du CV global",
      (dispatch: AppDispatch) =>
        dispatch(
          createGlobalCvAsync({ id: "c1", document: emptyCvDocument() }),
        ).unwrap(),
    ],
    [
      "un CV global modifié",
      (dispatch: AppDispatch) =>
        dispatch(
          editGlobalCvAsync({ version: 1, document: emptyCvDocument() }),
        ).unwrap(),
    ],
    [
      "la suppression du CV global",
      (dispatch: AppDispatch) => dispatch(deleteGlobalCvAsync()).unwrap(),
    ],
    [
      "un projet",
      (dispatch: AppDispatch) =>
        dispatch(
          savePortfolioProjectAsync({
            projectId: "p1",
            title: "A",
            role: "",
            description: "",
            year: "",
            place: "",
            links: [],
          }),
        ).unwrap(),
    ],
    [
      "un projet retiré",
      (dispatch: AppDispatch) =>
        dispatch(deletePortfolioProjectAsync({ projectId: "p1" })).unwrap(),
    ],
    [
      "une image",
      (dispatch: AppDispatch) =>
        dispatch(
          addPortfolioImageAsync({
            projectId: "p1",
            imageId: "i1",
            image: new Blob(),
          }),
        ).unwrap(),
    ],
    [
      "une image retirée",
      (dispatch: AppDispatch) =>
        dispatch(
          deletePortfolioImageAsync({ projectId: "p1", imageId: "i1" }),
        ).unwrap(),
    ],
  ])("relit le portfolio après %s", async (_label, action) => {
    const { read, dispatch, store } = setup();
    await store.dispatch(portfolioApi.endpoints.getMyPortfolio.initiate());

    await action(dispatch);
    await settle();

    expect(read.portfolioCalls).toBe(2);
  });

  it("un refus ne relit rien et garde son code", async () => {
    const { read, write, dispatch, store } = setup();
    await store.dispatch(portfolioApi.endpoints.getMyPortfolio.initiate());
    write.failure = new HttpException({
      status: 422,
      message: "",
      code: "PORTFOLIO_LINK_INVALID",
    });

    const result = await dispatch(
      savePortfolioProjectAsync({
        projectId: "p1",
        title: "A",
        role: "",
        description: "",
        year: "",
        place: "",
        links: [],
      }),
    );
    await settle();

    expect(result.payload).toMatchObject({ code: "PORTFOLIO_LINK_INVALID" });
    expect(read.portfolioCalls).toBe(1);
  });

  it("une adresse prise à la mise en ligne est revérifiée", async () => {
    const { read, write, dispatch, store } = setup();
    await store.dispatch(
      portfolioApi.endpoints.checkPortfolioAddress.initiate("awa"),
    );
    write.failure = new HttpException({
      status: 409,
      message: "",
      code: "PORTFOLIO_ADDRESS_TAKEN",
    });

    await dispatch(
      publishSiteAsync({
        address: "awa",
        showsPhone: false,
        isListed: false,
        intent: "publish",
      }),
    );
    await settle();

    expect(read.addresses).toEqual(["awa", "awa"]);
  });

  it("la demande de description relit le solde", async () => {
    const { credits, dispatch, store, write } = setup();
    await store.dispatch(creditsApi.endpoints.getMyCredits.initiate());
    const before = credits.calls;

    await dispatch(
      requestProjectDescriptionAsync({
        descriptionId: "d1",
        title: "A",
        role: "",
        notes: "x".repeat(30),
        language: "fr",
        idempotencyKey: "k1",
      }),
    ).unwrap();
    await settle();

    expect(write.calls).toHaveLength(1);
    expect(credits.calls).toBe(before + 1);
  });

  it("une description en échec relit le solde : le crédit est rendu", async () => {
    const { read, credits, store } = setup();
    await store.dispatch(creditsApi.endpoints.getMyCredits.initiate());
    const before = credits.calls;
    read.description = {
      id: "d1",
      status: "failed",
      errorCode: "AI_FAILED",
      text: null,
    };

    await store.dispatch(
      portfolioApi.endpoints.getMyProjectDescription.initiate("d1"),
    );
    await settle();

    expect(credits.calls).toBe(before + 1);
  });
});

describe("portfolio : conversions", () => {
  const dto: MyPortfolioApiDto = {
    template: "inconnu",
    palette: "nuit",
    hiddenSections: ["path", "autre"],
    headline: "Robes",
    intro: "",
    projects: [
      {
        id: "p1",
        title: "Robe",
        role: "",
        year: "2026",
        place: "Kribi",
        description: "",
        links: [],
        images: [{ id: "i1", width: 534, height: 800 }],
      },
    ],
    site: {
      address: "awa",
      isOnline: true,
      showsPhone: false,
      isListed: true,
    },
    suggestedAddress: "awa",
    isSaved: true,
  };

  it("lit avec des replis et garde la taille des images", () => {
    const portfolio = PortfolioFactory.fromApi(dto);
    expect(portfolio).toMatchObject({
      template: "mosaique",
      palette: "nuit",
      hiddenSections: ["path"],
      site: { address: "awa", isOnline: true },
    });
    expect(portfolio.projects[0]!.images[0]).toMatchObject({
      id: "i1",
      width: 534,
      height: 800,
    });
    expect(portfolio.projects[0]!.images[0]!.url).toMatch(
      /\/me\/portfolio\/images\/i1$/,
    );
  });

  it("enregistre toute l'allure et les textes, sans envoyer l'intention", () => {
    const command = PortfolioFactory.toSaveCommand(
      aPortfolio({ intro: "Moi" }),
      "texts",
      { headline: "  Robes " },
    );
    expect(command.intent).toBe("texts");
    expect(PortfolioFactory.toSaveApi(command)).toEqual({
      template: "mosaique",
      palette: "lagune",
      hiddenSections: [],
      headline: "Robes",
      intro: "Moi",
    });
  });
});
