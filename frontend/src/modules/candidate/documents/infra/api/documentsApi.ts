import { api, gatewayQuery } from "@/app/store/api";

import type { CvLayout, CvRenderOptions } from "../../models/CvLayout";
import type { CvPhoto, CvPhotoVariant } from "../../models/CvPhoto";
import type { CvStyle } from "../../models/CvStyle";

/** Une image lue : la variante, et la version de la photo qui sert à la relire quand elle change. */
export interface CvPhotoImageArg {
  variant: CvPhotoVariant;
  version: string;
}

/** Les adresses `blob:` gardées en cache sont libérées quand le cache les oublie. */
const releaseWhenRemoved = async (
  _arg: unknown,
  {
    cacheDataLoaded,
    cacheEntryRemoved,
  }: {
    cacheDataLoaded: Promise<{ data: string }>;
    cacheEntryRemoved: Promise<void>;
  },
) => {
  const loaded = await cacheDataLoaded.catch(() => null);
  await cacheEntryRemoved;
  if (loaded) URL.revokeObjectURL(loaded.data);
};

export const documentsApi = api.injectEndpoints({
  endpoints: (build) => ({
    getMyCvLayout: build.query<CvLayout, void>({
      queryFn: gatewayQuery(({ candidate }, _arg, signal) =>
        candidate.documents.documentsReadGateway.getMyCvLayout(signal),
      ),
      providesTags: [{ type: "CvLayout", id: "MINE" }],
    }),
    getMyCvStyle: build.query<CvStyle, void>({
      queryFn: gatewayQuery(({ candidate }, _arg, signal) =>
        candidate.documents.documentsReadGateway.getMyCvStyle(signal),
      ),
      providesTags: [{ type: "CvStyle", id: "MINE" }],
    }),
    getMyCvPhoto: build.query<CvPhoto | null, void>({
      queryFn: gatewayQuery(({ candidate }, _arg, signal) =>
        candidate.documents.documentsReadGateway.getMyCvPhoto(signal),
      ),
      providesTags: [{ type: "CvPhoto", id: "MINE" }],
    }),
    getMyCvPhotoImage: build.query<string, CvPhotoImageArg>({
      queryFn: gatewayQuery(({ candidate }, arg, signal) =>
        candidate.documents.documentsReadGateway.getMyCvPhotoImage(
          arg.variant,
          signal,
        ),
      ),
      onCacheEntryAdded: releaseWhenRemoved,
    }),
    getMyCvPreview: build.query<
      string,
      CvRenderOptions & {
        version: string;
        style: string;
        tailoredCvId?: string;
      }
    >({
      // `version` (la photo) et `style` (l'apparence enregistrée) ne partent pas à l'API :
      // ils font seulement relire l'aperçu.
      queryFn: gatewayQuery(({ candidate }, arg, signal) =>
        candidate.documents.documentsReadGateway.getMyCvPreview(
          {
            template: arg.template,
            format: arg.format,
            showPhoto: arg.showPhoto,
            language: arg.language,
            tailoredCvId: arg.tailoredCvId,
          },
          signal,
        ),
      ),
      // Un aperçu par réglage : quelques secondes suffisent pour passer d'un modèle à l'autre.
      keepUnusedDataFor: 30,
      onCacheEntryAdded: releaseWhenRemoved,
    }),
  }),
});

export const {
  useGetMyCvLayoutQuery,
  useGetMyCvStyleQuery,
  useGetMyCvPhotoQuery,
  useGetMyCvPhotoImageQuery,
  useGetMyCvPreviewQuery,
} = documentsApi;
