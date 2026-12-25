import { describe, expect, it } from "vitest";

import type { AppDispatch } from "@/app/store/create-store";
import HttpException from "@/shared/exceptions/HttpException";
import { createTestStore } from "@/shared/test-utils/createTestStore";

import { FakeCreditsReadGateway } from "../../../credits/tests/unit/FakeCreditsReadGateway";
import { creditsApi } from "../../../credits/infra/api/creditsApi";
import { portfolioApi } from "../../infra/api/portfolioApi";
import { addPortfolioImageAsync } from "../../usecases/add-portfolio-image/AddPortfolioImageAsync";
import { deletePortfolioImageAsync } from "../../usecases/delete-portfolio-image/DeletePortfolioImageAsync";
import { deletePortfolioProjectAsync } from "../../usecases/delete-portfolio-project/DeletePortfolioProjectAsync";
import { requestProjectDescriptionAsync } from "../../usecases/request-project-description/RequestProjectDescriptionAsync";
import { savePortfolioAsync } from "../../usecases/save-portfolio/SavePortfolioAsync";
import { savePortfolioProjectAsync } from "../../usecases/save-portfolio-project/SavePortfolioProjectAsync";
import {
  FakePortfolioReadGateway,
  FakePortfolioWriteGateway,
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
    ).toBe("general");
  });

  it.each([
    [
      "le modèle",
      (dispatch: AppDispatch) =>
        dispatch(
          savePortfolioAsync({ template: "designer", intro: "" }),
        ).unwrap(),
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
        links: [],
      }),
    );
    await settle();

    expect(result.payload).toMatchObject({ code: "PORTFOLIO_LINK_INVALID" });
    expect(read.portfolioCalls).toBe(1);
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
