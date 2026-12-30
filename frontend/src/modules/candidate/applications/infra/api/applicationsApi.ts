import { api, gatewayQuery } from "@/app/store/api";

import type { Application, MyApplications } from "../../models/Application";
import type { ApplicationDraft } from "../../models/ApplicationMessage";
import type { MyOffer } from "../../models/MyOffer";
import type { WrittenMessage } from "../../models/WrittenMessage";

export interface ApplicationDraftArg {
  offerId: string;
  /** `null` : le CV global. */
  tailoredCvId: string | null;
}

export const applicationsApi = api.injectEndpoints({
  endpoints: (build) => ({
    listMyOffers: build.query<MyOffer[], void>({
      queryFn: gatewayQuery(({ candidate }, _arg, signal) =>
        candidate.applications.applicationsReadGateway.listMyOffers(signal),
      ),
      providesTags: [{ type: "MyOffers", id: "LIST" }],
    }),
    listMyApplications: build.query<MyApplications, void>({
      queryFn: gatewayQuery(({ candidate }, _arg, signal) =>
        candidate.applications.applicationsReadGateway.listMyApplications(
          signal,
        ),
      ),
      providesTags: [{ type: "Applications", id: "LIST" }],
    }),
    getMyApplication: build.query<Application, string>({
      queryFn: gatewayQuery(({ candidate }, id, signal) =>
        candidate.applications.applicationsReadGateway.getMyApplication(
          id,
          signal,
        ),
      ),
      providesTags: (_result, _error, id) => [{ type: "Applications", id }],
    }),
    // Un message proposé se recompose à chaque ouverture : l'offre, le CV ou l'e-mail ont pu changer.
    getApplicationDraft: build.query<ApplicationDraft, ApplicationDraftArg>({
      queryFn: gatewayQuery(({ candidate }, arg, signal) =>
        candidate.applications.applicationsReadGateway.getApplicationDraft(
          arg.offerId,
          arg.tailoredCvId,
          signal,
        ),
      ),
      keepUnusedDataFor: 0,
    }),
    getMyWrittenMessage: build.query<WrittenMessage, string>({
      queryFn: gatewayQuery(({ candidate }, id, signal) =>
        candidate.applications.applicationsReadGateway.getMyWrittenMessage(
          id,
          signal,
        ),
      ),
    }),
    getFollowUpDraft: build.query<ApplicationDraft, string>({
      queryFn: gatewayQuery(({ candidate }, id, signal) =>
        candidate.applications.applicationsReadGateway.getFollowUpDraft(
          id,
          signal,
        ),
      ),
      keepUnusedDataFor: 0,
    }),
  }),
});

export const {
  useListMyOffersQuery,
  useListMyApplicationsQuery,
  useGetMyApplicationQuery,
  useGetApplicationDraftQuery,
  useGetFollowUpDraftQuery,
  useGetMyWrittenMessageQuery,
} = applicationsApi;
