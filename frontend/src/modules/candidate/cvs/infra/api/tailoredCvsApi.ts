import { api, gatewayQuery } from "@/app/store/api";

import type { CoverLetter } from "../../models/CoverLetter";
import type { CvVersion } from "../../models/CvVersion";
import type { TailoredCv, TailoredCvCard } from "../../models/TailoredCv";

/** UC-065 : les versions d'un CV adapté, ou de sa lettre. */
export interface VersionsArg {
  tailoredCvId: string;
  letter: boolean;
}

export const tailoredCvsApi = api.injectEndpoints({
  endpoints: (build) => ({
    getMyTailoredCv: build.query<TailoredCv, string>({
      queryFn: gatewayQuery(({ candidate }, id, signal) =>
        candidate.cvs.tailoredCvsReadGateway.getMyTailoredCv(id, signal),
      ),
      providesTags: (_result, _error, id) => [{ type: "TailoredCvs", id }],
    }),
    listMyTailoredCvs: build.query<TailoredCvCard[], void>({
      queryFn: gatewayQuery(({ candidate }, _arg, signal) =>
        candidate.cvs.tailoredCvsReadGateway.listMyTailoredCvs(signal),
      ),
      providesTags: [{ type: "TailoredCvs", id: "LIST" }],
    }),
    listMyTailoredCvUpdates: build.query<TailoredCvCard[], void>({
      queryFn: gatewayQuery(({ candidate }, _arg, signal) =>
        candidate.cvs.tailoredCvsReadGateway.listMyTailoredCvUpdates(signal),
      ),
      providesTags: [{ type: "TailoredCvs", id: "UPDATES" }],
    }),
    getMyCoverLetter: build.query<CoverLetter, string>({
      queryFn: gatewayQuery(({ candidate }, id, signal) =>
        candidate.cvs.tailoredCvsReadGateway.getMyCoverLetter(id, signal),
      ),
      providesTags: (_result, _error, id) => [{ type: "CoverLetters", id }],
    }),
    listMyVersions: build.query<CvVersion[], VersionsArg>({
      queryFn: gatewayQuery(({ candidate }, arg, signal) =>
        candidate.cvs.tailoredCvsReadGateway.listMyVersions(
          arg.tailoredCvId,
          arg.letter,
          signal,
        ),
      ),
      providesTags: (_result, _error, arg) => [
        {
          type: "CvVersions",
          id: `${arg.letter ? "letter" : "cv"}:${arg.tailoredCvId}`,
        },
      ],
    }),
  }),
});

export const {
  useGetMyTailoredCvQuery,
  useListMyTailoredCvsQuery,
  useListMyTailoredCvUpdatesQuery,
  useGetMyCoverLetterQuery,
  useListMyVersionsQuery,
} = tailoredCvsApi;
