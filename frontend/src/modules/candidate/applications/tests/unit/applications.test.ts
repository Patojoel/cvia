import { describe, expect, it, vi } from "vitest";

import HttpException from "@/shared/exceptions/HttpException";
import { createTestStore } from "@/shared/test-utils/createTestStore";

import { applicationsApi } from "../../infra/api/applicationsApi";
import { ApplicationsFactory } from "../../infra/repo/factory/ApplicationsFactory";
import {
  calendarDaysBetween,
  deadlineState,
  followUpDate,
  groupApplications,
  interviewCount,
  interviewFields,
  interviewInstant,
  stageStep,
  summarizeApplications,
  type ApplicationCard,
  type MyApplications,
} from "../../models/Application";
import {
  internationalPhone,
  isMessageComplete,
  isRecipientValid,
  mailUrls,
  offerPage,
  whatsAppUrl,
} from "../../models/ApplicationMessage";
import { deleteApplicationAsync } from "../../usecases/delete-application/DeleteApplicationAsync";
import { sendApplicationAsync } from "../../usecases/send-application/SendApplicationAsync";
import type { SendApplicationCommand } from "../../usecases/send-application/SendApplicationCommand";
import {
  FakeApplicationsReadGateway,
  FakeApplicationsWriteGateway,
} from "./FakeApplicationsGateways";

const now = new Date(2026, 11, 24, 18, 0);
const at = (day: number, hour = 9) =>
  new Date(2026, 11, day, hour).toISOString();

const card = (overrides: Partial<ApplicationCard> = {}): ApplicationCard => ({
  id: "app-1",
  offerId: "offer-1",
  title: "Comptable",
  company: "Sotrac",
  stage: "sent",
  interviewAt: null,
  sends: 1,
  lastSentAt: at(24),
  isFollowUpDue: false,
  ...overrides,
});

const command: SendApplicationCommand = {
  applicationId: "app-1",
  sendId: "send-1",
  offerId: "offer-1",
  tailoredCvId: "cv-1",
  content: {
    channel: "email",
    recipient: " rh@sotrac.cm ",
    subject: "Candidature",
    body: "Bonjour",
  },
};

describe("Suivi des candidatures", () => {
  it("compte les jours de calendrier, pas les heures", () => {
    expect(calendarDaysBetween(new Date(2026, 11, 23, 23, 50), now)).toBe(1);
    expect(calendarDaysBetween(new Date(2026, 11, 24, 0, 5), now)).toBe(0);
  });

  it("prévient deux jours avant la date limite", () => {
    expect(deadlineState(null, now)).toBeNull();
    expect(deadlineState("2026-12-23", now)).toEqual({ kind: "passed" });
    expect(deadlineState("2026-12-24", now)).toEqual({ kind: "soon", days: 0 });
    expect(deadlineState("2026-12-26", now)).toEqual({ kind: "soon", days: 2 });
    expect(deadlineState("2026-12-27", now)).toEqual({ kind: "later" });
  });

  it("met les entretiens à venir en tête, du plus proche au plus lointain", () => {
    const far = card({ id: "far", stage: "interview", interviewAt: at(30) });
    const near = card({
      id: "near",
      stage: "interview",
      interviewAt: at(24, 8),
    });
    const past = card({ id: "past", stage: "interview", interviewAt: at(20) });
    const sent = card({ id: "sent" });

    const groups = groupApplications([sent, far, past, near], now);

    expect(groups.interviews.map(({ id }) => id)).toEqual(["near", "far"]);
    expect(groups.others.map(({ id }) => id)).toEqual(["sent", "past"]);
    expect(interviewCount([sent, far, past, card({ stage: "accepted" })])).toBe(
      3,
    );
  });

  it("dit sur l'accueil ce qui presse le plus", () => {
    const mine: MyApplications = {
      sentThisMonth: 2,
      toSend: [
        {
          offerId: "o",
          tailoredCvId: "c",
          title: "Vendeur",
          company: "",
          deadline: null,
        },
      ],
      sent: [card(), card({ id: "due", isFollowUpDue: true })],
    };

    expect(summarizeApplications(mine, now)).toEqual({
      kind: "followUp",
      count: 1,
    });
    expect(summarizeApplications({ ...mine, sent: [card()] }, now)).toEqual({
      kind: "toSend",
      count: 1,
    });
    expect(
      summarizeApplications({ ...mine, toSend: [], sent: [card()] }, now),
    ).toEqual({ kind: "sent", count: 1 });
  });

  it("range l'étape sur trois et date la relance à 7 jours", () => {
    expect([
      stageStep("sent"),
      stageStep("interview"),
      stageStep("refused"),
    ]).toEqual([1, 2, 3]);
    expect(followUpDate(at(28)).getDate()).toBe(4);
  });

  it("garde le jour et l'heure de l'entretien à l'heure du téléphone", () => {
    const instant = interviewInstant("2026-12-29", "10:30");
    expect(interviewFields(instant)).toEqual({
      day: "2026-12-29",
      time: "10:30",
    });
    expect(interviewInstant("2026-12-29", "")).toBeNull();
  });
});

describe("Message d'une candidature", () => {
  it("n'accepte qu'une adresse", () => {
    expect(isRecipientValid("email", "rh@sotrac.cm")).toBe(true);
    expect(isRecipientValid("email", "")).toBe(false);
    expect(isRecipientValid("email", "rh@sotrac.cm, dg@sotrac.cm")).toBe(false);
  });

  it("laisse WhatsApp choisir le contact quand le numéro manque", () => {
    expect(isRecipientValid("whatsapp", "")).toBe(true);
    expect(isRecipientValid("whatsapp", "+237 699 00 00 00")).toBe(true);
    expect(isRecipientValid("whatsapp", "699000000")).toBe(false);
    expect(whatsAppUrl("+237 699 00 00 00", "Bonjour à vous")).toBe(
      "https://wa.me/237699000000?text=Bonjour%20%C3%A0%20vous",
    );
    expect(whatsAppUrl("", "Bonjour")).toBe("https://wa.me/?text=Bonjour");
  });

  it("complète un numéro national avec l'indicatif du pays", () => {
    expect(internationalPhone("699 00 00 00", "+237")).toBe("+237699000000");
    expect(internationalPhone("237699000000", "+237")).toBe("+237699000000");
    expect(internationalPhone("00237 699000000", "+237")).toBe("+237699000000");
    expect(internationalPhone("", "+237")).toBe("");
  });

  it("demande un objet pour un e-mail seulement", () => {
    const content = { recipient: "", subject: " ", body: "Bonjour" };
    expect(
      isMessageComplete({
        ...content,
        channel: "email",
        recipient: "rh@sotrac.cm",
      }),
    ).toBe(false);
    expect(isMessageComplete({ ...content, channel: "whatsapp" })).toBe(true);
  });

  it("ouvre l'e-mail avec l'adresse, l'objet et le message déjà écrits", () => {
    const { app, gmail } = mailUrls({
      recipient: " rh+cv@sotrac.cm ",
      subject: "Candidature :\r\nComptable & caisse",
      body: "Madame,\nVoici mon CV à jour ?",
    });

    expect(app).toBe(
      "mailto:rh%2Bcv@sotrac.cm?subject=Candidature%20%3A%20Comptable%20%26%20caisse&body=Madame%2C%0D%0AVoici%20mon%20CV%20%C3%A0%20jour%20%3F",
    );
    const compose = new URL(gmail);
    expect(compose.host).toBe("mail.google.com");
    expect(Object.fromEntries(compose.searchParams)).toMatchObject({
      to: "rh+cv@sotrac.cm",
      su: "Candidature : Comptable & caisse",
      body: "Madame,\r\nVoici mon CV à jour ?",
    });
  });

  it("n'ouvre l'annonce que si son adresse est une page web", () => {
    expect(offerPage("https://sotrac.cm/jobs")).toBe("https://sotrac.cm/jobs");
    expect(offerPage("")).toBeNull();
    expect(offerPage("javascript:alert(1)")).toBeNull();
  });

  it("note l'objet d'un e-mail, et un numéro sans espaces", () => {
    expect(ApplicationsFactory.toSendApi(command)).toMatchObject({
      channel: "email",
      recipient: "rh@sotrac.cm",
      subject: "Candidature",
    });
    expect(
      ApplicationsFactory.toSendApi({
        ...command,
        content: {
          ...command.content,
          channel: "whatsapp",
          recipient: "+237 699 00 00 00",
        },
      }),
    ).toMatchObject({ recipient: "+237699000000", subject: "" });
  });

  it("relit un ancien envoi par leur site, sans le proposer pour un nouveau", () => {
    const draft = { ...new FakeApplicationsReadGateway().draft };
    expect(
      ApplicationsFactory.draftFromApi({ ...draft, channel: "site" }).channel,
    ).toBe("email");
    expect(
      ApplicationsFactory.fromApi({
        id: "app-1",
        offerId: "offer-1",
        tailoredCvId: null,
        title: "",
        company: "",
        location: "",
        deadline: null,
        steps: [],
        stage: "sent",
        interviewAt: null,
        isFollowUpDue: false,
        canFollowUp: false,
        note: "",
        version: 0,
        sends: [
          {
            id: "send-1",
            channel: "site",
            recipient: "https://sotrac.cm/jobs",
            subject: "",
            body: "Bonjour",
            sentAt: at(20),
          },
        ],
      }).sends[0]?.channel,
    ).toBe("site");
  });
});

describe("Candidatures : lectures et écritures", () => {
  const setup = () => {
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
    return { read, write, store, dispatch };
  };

  it("relit le suivi après un envoi", async () => {
    const { read, write, store, dispatch } = setup();
    await store.dispatch(
      applicationsApi.endpoints.listMyApplications.initiate(),
    );

    await dispatch(sendApplicationAsync(command)).unwrap();

    expect(write.sent).toEqual([command]);
    await vi.waitFor(() => expect(read.calls.list).toBe(2));
  });

  it("rend le code d'un refus et ne relit rien", async () => {
    const { read, write, store, dispatch } = setup();
    await store.dispatch(
      applicationsApi.endpoints.listMyApplications.initiate(),
    );
    write.refuse = new HttpException({
      status: 409,
      message: "Refus",
      code: "APPLICATION_ALREADY_EXISTS",
    });

    const result = await dispatch(sendApplicationAsync(command));

    expect(result.payload).toMatchObject({
      code: "APPLICATION_ALREADY_EXISTS",
    });
    expect(read.calls.list).toBe(1);
  });

  it("ne relit pas une candidature supprimée", async () => {
    const { read, store, dispatch } = setup();
    read.applications.set("app-1", {
      id: "app-1",
      offerId: "offer-1",
      tailoredCvId: null,
      title: "Comptable",
      company: "",
      location: "",
      stage: "sent",
      interviewAt: null,
      isFollowUpDue: false,
      canFollowUp: false,
      note: "",
      version: 0,
      sends: [],
    });
    await store.dispatch(
      applicationsApi.endpoints.listMyApplications.initiate(),
    );
    await store.dispatch(
      applicationsApi.endpoints.getMyApplication.initiate("app-1"),
    );

    await dispatch(deleteApplicationAsync({ applicationId: "app-1" })).unwrap();

    await vi.waitFor(() => expect(read.calls.list).toBe(2));
    expect(read.calls.one).toBe(1);
  });
});
