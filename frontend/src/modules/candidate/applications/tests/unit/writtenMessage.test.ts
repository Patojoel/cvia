import { describe, expect, it } from "vitest";

import { createTestStore } from "@/shared/test-utils/createTestStore";

import { applicationsApi } from "../../infra/api/applicationsApi";
import { ApplicationsFactory } from "../../infra/repo/factory/ApplicationsFactory";
import {
  isMessageEdited,
  WRITTEN_MESSAGE_POLL_MS,
  writtenMessagePollingInterval,
} from "../../models/WrittenMessage";
import { requestWrittenMessageAsync } from "../../usecases/request-written-message/RequestWrittenMessageAsync";
import {
  FakeApplicationsReadGateway,
  FakeApplicationsWriteGateway,
} from "./FakeApplicationsGateways";

describe("Message sur mesure (UC-098)", () => {
  it("se relit tant qu'il s'écrit", () => {
    expect(writtenMessagePollingInterval(undefined)).toBe(
      WRITTEN_MESSAGE_POLL_MS,
    );
    expect(writtenMessagePollingInterval("writing")).toBe(
      WRITTEN_MESSAGE_POLL_MS,
    );
    expect(writtenMessagePollingInterval("ready")).toBe(0);
    expect(writtenMessagePollingInterval("failed")).toBe(0);
  });

  it("sait si le candidat a retouché le message proposé", () => {
    const proposed = { subject: "Candidature", body: "Bonjour" };
    expect(isMessageEdited("email", proposed, proposed)).toBe(false);
    expect(
      isMessageEdited("email", { ...proposed, subject: "Autre" }, proposed),
    ).toBe(true);
    // WhatsApp n'a pas d'objet.
    expect(
      isMessageEdited("whatsapp", { ...proposed, subject: "Autre" }, proposed),
    ).toBe(false);
    expect(
      isMessageEdited("whatsapp", { ...proposed, body: "Salut" }, proposed),
    ).toBe(true);
  });

  it("n'envoie pas d'id de CV pour le CV global", () => {
    expect(
      ApplicationsFactory.toWrittenMessageApi({
        messageId: "m-1",
        offerId: "offer-1",
        tailoredCvId: null,
        channel: "email",
        tone: "modern",
        idempotencyKey: "key",
      }),
    ).toEqual({
      id: "m-1",
      tailoredCvId: null,
      channel: "email",
      tone: "modern",
    });
  });

  it("lit un message : objet vide pour WhatsApp, statut inconnu en écriture", () => {
    expect(
      ApplicationsFactory.writtenMessageFromApi({
        id: "m-1",
        offerId: "offer-1",
        channel: "whatsapp",
        status: "queued",
        errorCode: null,
        subject: null,
        body: null,
      }),
    ).toMatchObject({ status: "writing", subject: "", body: "" });
  });

  it("demande le message puis le relit", async () => {
    const read = new FakeApplicationsReadGateway();
    const write = new FakeApplicationsWriteGateway();
    const { store, dispatch } = createTestStore({
      candidate: {
        applications: {
          applicationsReadGateway: read,
          applicationsWriteGateway: write,
        },
      },
    });

    await dispatch(
      requestWrittenMessageAsync({
        messageId: "m-1",
        offerId: "offer-1",
        tailoredCvId: "cv-1",
        channel: "email",
        tone: "formal",
        idempotencyKey: "key",
      }),
    ).unwrap();
    read.written.set("m-1", {
      id: "m-1",
      offerId: "offer-1",
      channel: "email",
      status: "ready",
      errorCode: null,
      subject: "Candidature",
      body: "Madame, Monsieur",
    });
    const result = await store.dispatch(
      applicationsApi.endpoints.getMyWrittenMessage.initiate("m-1"),
    );

    expect(write.writtenRequests).toHaveLength(1);
    expect(result.data?.body).toBe("Madame, Monsieur");
  });
});
