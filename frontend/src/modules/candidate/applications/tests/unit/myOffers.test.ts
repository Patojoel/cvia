import { describe, expect, it, vi } from "vitest";

import HttpException from "@/shared/exceptions/HttpException";
import { createTestStore } from "@/shared/test-utils/createTestStore";

import { applicationsApi } from "../../infra/api/applicationsApi";
import { ApplicationsFactory } from "../../infra/repo/factory/ApplicationsFactory";
import {
  activeFilterCount,
  boardView,
  countriesOf,
  NO_FILTERS,
  offerAction,
  offerState,
  readFilters,
  readPaging,
  sortOffers,
  writeFilters,
  writePaging,
  type MyOffer,
  type OfferFilters,
} from "../../models/MyOffer";
import { removeOfferAsync } from "../../usecases/remove-offer/RemoveOfferAsync";
import { sendApplicationAsync } from "../../usecases/send-application/SendApplicationAsync";
import {
  FakeApplicationsReadGateway,
  FakeApplicationsWriteGateway,
} from "./FakeApplicationsGateways";

const now = new Date(2026, 11, 28, 18, 0);
const today = "2026-12-28";
const at = (day: number, hour = 9) =>
  new Date(2026, 11, day, hour).toISOString();

const offer = (overrides: Partial<MyOffer> = {}): MyOffer => ({
  id: "offer-1",
  origin: "search",
  searchId: "search-1",
  isOpened: true,
  title: "Comptable",
  company: "Sotrac",
  location: "Douala",
  countryCode: "CM",
  isRemote: false,
  postedOn: "2026-12-25",
  deadline: null,
  addedAt: at(26),
  reason: "",
  step: "new",
  tailoredCvId: null,
  application: null,
  ...overrides,
});

const application = (
  overrides: Partial<NonNullable<MyOffer["application"]>> = {},
): NonNullable<MyOffer["application"]> => ({
  id: "app-1",
  stage: "sent",
  interviewAt: null,
  lastSentAt: at(19),
  isFollowUpDue: false,
  ...overrides,
});

const filters = (overrides: Partial<OfferFilters> = {}): OfferFilters => ({
  ...NO_FILTERS,
  ...overrides,
});

const ids = (offers: readonly MyOffer[]) => offers.map((item) => item.id);

describe("Mes offres : règles", () => {
  it("range à envoyer, nouvelles, à relancer, envoyées puis réponses", () => {
    const list = [
      offer({ id: "answered", step: "answered", application: application() }),
      offer({ id: "sent", step: "sent", application: application() }),
      offer({ id: "new" }),
      offer({
        id: "due",
        step: "sent",
        application: application({ isFollowUpDue: true }),
      }),
      offer({ id: "ready", step: "to_send", tailoredCvId: "cv-1" }),
    ];
    expect(ids(sortOffers(list))).toEqual([
      "ready",
      "new",
      "due",
      "sent",
      "answered",
    ]);
  });

  it("à étape égale, montre la plus récente d'abord", () => {
    const list = [
      offer({ id: "old", postedOn: "2026-12-10" }),
      offer({ id: "undated", postedOn: null, addedAt: at(12) }),
      offer({ id: "recent", postedOn: "2026-12-27" }),
    ];
    expect(ids(sortOffers(list))).toEqual(["recent", "undated", "old"]);
  });

  it("compte chaque étape avec les autres filtres, puis montre l'étape choisie", () => {
    const list = [
      offer({ id: "a" }),
      offer({ id: "b", countryCode: "SN" }),
      offer({ id: "c", step: "to_send" }),
    ];
    const view = boardView(
      list,
      filters({ step: "new", country: "CM" }),
      today,
    );
    expect(ids(view.offers)).toEqual(["a"]);
    expect(view.counts).toEqual({
      all: 2,
      new: 1,
      to_send: 1,
      sent: 0,
      answered: 0,
    });
  });

  it("filtre la ville sans les accents, et « à distance »", () => {
    const list = [
      offer({ id: "a", location: "Yaoundé, Centre" }),
      offer({ id: "b", isRemote: true, location: "" }),
    ];
    const shown = (value: Partial<OfferFilters>) =>
      ids(boardView(list, filters(value), today).offers);
    expect(shown({ city: "yaounde" })).toEqual(["a"]);
    expect(shown({ isRemote: true })).toEqual(["b"]);
  });

  it("filtre la période de parution et écarte alors les annonces sans date", () => {
    const list = [
      offer({ id: "today", postedOn: "2026-12-28" }),
      offer({ id: "six", postedOn: "2026-12-22" }),
      offer({ id: "month", postedOn: "2026-11-29" }),
      offer({ id: "old", postedOn: "2026-11-01" }),
      offer({ id: "none", postedOn: null }),
    ];
    const shown = (value: Partial<OfferFilters>) =>
      ids(boardView(list, filters(value), today).offers).sort();
    expect(shown({ period: "today" })).toEqual(["today"]);
    expect(shown({ period: "week" })).toEqual(["six", "today"]);
    expect(shown({ period: "month" })).toEqual(["month", "six", "today"]);
    expect(
      shown({ period: "custom", from: "2026-11-01", to: "2026-11-30" }),
    ).toEqual(["month", "old"]);
    // Un seul jour touché dans le calendrier.
    expect(shown({ period: "custom", from: "2026-11-29", to: "" })).toEqual([
      "month",
    ]);
    // Aucune date touchée : rien n'est encore filtré.
    expect(shown({ period: "custom" })).toHaveLength(5);
  });

  it("garde les filtres dans l'adresse et ignore une valeur inconnue", () => {
    const value = filters({
      step: "to_send",
      country: "CM",
      city: "Douala",
      period: "custom",
      from: "2026-12-01",
      to: "2026-12-07",
      isRemote: true,
    });
    expect(readFilters(writeFilters(value))).toEqual(value);
    expect(writeFilters(NO_FILTERS).toString()).toBe("");
    expect(
      readFilters(
        new URLSearchParams("step=x&period=y&country=cameroun&from=1&to=2"),
      ),
    ).toEqual(NO_FILTERS);
  });

  it("garde la page et le nombre de lignes dans l'adresse", () => {
    const params = new URLSearchParams("step=new&page=3&size=20");
    expect(readPaging(params)).toEqual({ page: 3, size: 20 });
    expect(readPaging(new URLSearchParams("page=x&size=7"))).toEqual({
      page: 1,
      size: 10,
    });
    expect(writePaging(params, { page: 1, size: 50 }).toString()).toBe(
      "step=new&size=50",
    );
    expect(writePaging(params, { page: 2, size: 10 }).toString()).toBe(
      "step=new&page=2",
    );
  });

  it("revient à la première page quand un filtre change, sans perdre le nombre de lignes", () =>
    expect(
      writeFilters(
        filters({ country: "CM" }),
        new URLSearchParams("page=3&size=20"),
      ).toString(),
    ).toBe("country=CM&size=20"));

  it("compte les filtres actifs, sans l'étape", () => {
    expect(activeFilterCount(filters({ step: "new" }))).toBe(0);
    expect(activeFilterCount(filters({ period: "custom" }))).toBe(0);
    expect(
      activeFilterCount(
        filters({ country: "CM", city: " ", period: "week", isRemote: true }),
      ),
    ).toBe(3);
  });

  it("ne propose que les pays présents", () => {
    expect(
      countriesOf([
        offer({ countryCode: "SN" }),
        offer({ countryCode: "" }),
        offer({ countryCode: "CM" }),
        offer({ countryCode: "SN" }),
      ]),
    ).toEqual(["SN", "CM"]);
  });

  it("donne une seule action à chaque offre", () => {
    const sent = (value: Parameters<typeof application>[0]) =>
      offerAction(offer({ step: "sent", application: application(value) }));
    const answered = (value: Parameters<typeof application>[0]) =>
      offerAction(offer({ step: "answered", application: application(value) }));
    expect(offerAction(offer())).toBe("apply");
    expect(offerAction(offer({ step: "to_send" }))).toBe("send");
    expect(sent({ isFollowUpDue: true })).toBe("followUp");
    expect(sent({})).toBe("see");
    expect(answered({ stage: "interview" })).toBe("prepare");
    expect(answered({ stage: "refused" })).toBe("see");
  });

  it("dit où en est chaque offre", () => {
    expect(offerState(offer(), now)).toEqual({
      kind: "published",
      days: 3,
      date: "2026-12-25",
    });
    expect(offerState(offer({ postedOn: null }), now)).toEqual({
      kind: "undated",
    });
    expect(offerState(offer({ step: "to_send" }), now)).toEqual({
      kind: "cvReady",
    });
    expect(
      offerState(offer({ step: "sent", application: application() }), now),
    ).toEqual({ kind: "sent", days: 9, isFollowUpDue: false });
    expect(
      offerState(
        offer({
          step: "answered",
          application: application({
            stage: "interview",
            interviewAt: at(30),
          }),
        }),
        now,
      ),
    ).toEqual({ kind: "interview", at: at(30) });
    expect(
      offerState(
        offer({
          step: "answered",
          application: application({ stage: "accepted" }),
        }),
        now,
      ),
    ).toEqual({ kind: "accepted" });
  });

  it("lit une valeur inconnue de l'API comme une valeur sûre", () => {
    const dto = ApplicationsFactory.offerFromApi({
      ...offer(),
      url: "https://exemple.cm/annonce",
      source: "exemple.cm",
      level: null,
      origin: "autre",
      step: "autre",
      application: { ...application(), stage: "autre" },
    });
    expect(dto.origin).toBe("own");
    expect(dto.step).toBe("new");
    expect(dto.application?.stage).toBe("sent");
  });
});

const setup = () => {
  const read = new FakeApplicationsReadGateway();
  const write = new FakeApplicationsWriteGateway();
  read.offers = [offer(), offer({ id: "offer-2" })];
  const { store, dispatch } = createTestStore({
    candidate: {
      applications: {
        applicationsReadGateway: read,
        applicationsWriteGateway: write,
      },
    },
  });
  const list = () =>
    applicationsApi.endpoints.listMyOffers.select()(store.getState());
  return { read, write, dispatch, list };
};

describe("Mes offres : lecture et écritures", () => {
  it("retire l'offre du tableau tout de suite", async () => {
    const { write, dispatch, list } = setup();
    await dispatch(applicationsApi.endpoints.listMyOffers.initiate());

    const removing = dispatch(removeOfferAsync({ offerId: "offer-1" }));
    expect(ids(list().data ?? [])).toEqual(["offer-2"]);

    await removing.unwrap();
    expect(write.removed).toEqual(["offer-1"]);
  });

  it("remet l'offre si l'API refuse", async () => {
    const { write, dispatch, list } = setup();
    write.refuse = new HttpException({ status: 500, message: "Erreur" });
    await dispatch(applicationsApi.endpoints.listMyOffers.initiate());

    await expect(
      dispatch(removeOfferAsync({ offerId: "offer-1" })).unwrap(),
    ).rejects.toMatchObject({ kind: "server" });
    expect(ids(list().data ?? [])).toEqual(["offer-1", "offer-2"]);
  });

  it("relit le tableau après un envoi", async () => {
    const { read, dispatch } = setup();
    await dispatch(applicationsApi.endpoints.listMyOffers.initiate());

    await dispatch(
      sendApplicationAsync({
        applicationId: "app-1",
        sendId: "send-1",
        offerId: "offer-1",
        tailoredCvId: null,
        content: {
          channel: "email",
          recipient: "rh@sotrac.cm",
          subject: "Candidature",
          body: "Bonjour",
        },
      }),
    ).unwrap();

    await vi.waitFor(() => expect(read.calls.offers).toBe(2));
  });
});
