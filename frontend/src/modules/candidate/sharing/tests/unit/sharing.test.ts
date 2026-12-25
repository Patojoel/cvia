import { describe, expect, it } from "vitest";

import type { AppDispatch } from "@/app/store/create-store";
import { createTestStore } from "@/shared/test-utils/createTestStore";

import { deleteTailoredCvAsync } from "../../../cvs/usecases/delete-tailored-cv/DeleteTailoredCvAsync";
import { deleteGlobalCvAsync } from "../../../cvs/usecases/delete-global-cv/DeleteGlobalCvAsync";
import { sharingApi } from "../../infra/api/sharingApi";
import {
  findLink,
  publicPagePath,
  publicPageUrl,
  whatsappHref,
  type PublicLink,
} from "../../models/PublicLink";
import { closePublicLinkAsync } from "../../usecases/close-public-link/ClosePublicLinkAsync";
import { savePublicLinkAsync } from "../../usecases/save-public-link/SavePublicLinkAsync";
import {
  FakeSharingReadGateway,
  FakeSharingWriteGateway,
} from "./FakeSharingGateways";

const link = (overrides: Partial<PublicLink>): PublicLink => ({
  id: "l1",
  kind: "cv",
  tailoredCvId: null,
  token: "abc",
  showsPhone: false,
  ...overrides,
});

describe("lien public : règles", () => {
  const links = [
    link({ id: "global" }),
    link({ id: "tailored", tailoredCvId: "t1" }),
    link({ id: "folio", kind: "portfolio" }),
  ];

  it("retrouve le lien d'une page", () => {
    expect(findLink(links, { kind: "cv", tailoredCvId: null })?.id).toBe(
      "global",
    );
    expect(findLink(links, { kind: "cv", tailoredCvId: "t1" })?.id).toBe(
      "tailored",
    );
    expect(findLink(links, { kind: "portfolio", tailoredCvId: null })?.id).toBe(
      "folio",
    );
    expect(findLink(links, { kind: "cv", tailoredCvId: "t2" })).toBeNull();
  });

  it("compose l'adresse et le texte à partager", () => {
    expect(publicPagePath("ab c")).toBe("/p/ab%20c");
    expect(publicPageUrl("https://cv.example", "abc")).toBe(
      "https://cv.example/p/abc",
    );
    expect(whatsappHref("Voici mon CV :", "https://cv.example/p/abc")).toBe(
      `https://wa.me/?text=${encodeURIComponent("Voici mon CV : https://cv.example/p/abc")}`,
    );
  });
});

describe("lien public : cache", () => {
  it.each([
    [
      "l'ouverture",
      (dispatch: AppDispatch) =>
        dispatch(
          savePublicLinkAsync({
            linkId: "l1",
            kind: "cv",
            tailoredCvId: null,
            showsPhone: false,
          }),
        ).unwrap(),
    ],
    [
      "la fermeture",
      (dispatch: AppDispatch) =>
        dispatch(closePublicLinkAsync({ linkId: "l1" })).unwrap(),
    ],
    [
      "la suppression du CV global",
      (dispatch: AppDispatch) => dispatch(deleteGlobalCvAsync()).unwrap(),
    ],
    [
      "la suppression d'un CV adapté",
      (dispatch: AppDispatch) =>
        dispatch(deleteTailoredCvAsync({ tailoredCvId: "t1" })).unwrap(),
    ],
  ])("relit les liens après %s", async (_label, action) => {
    const read = new FakeSharingReadGateway();
    const { store, dispatch } = createTestStore({
      candidate: {
        sharing: {
          sharingReadGateway: read,
          sharingWriteGateway: new FakeSharingWriteGateway(),
        },
      },
    });
    await store.dispatch(sharingApi.endpoints.listMyPublicLinks.initiate());

    await action(dispatch);
    await new Promise((resolve) => setTimeout(resolve, 10));

    expect(read.calls).toBe(2);
  });
});
