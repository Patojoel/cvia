import { candidatePaths } from "../../../../routes/candidateRoutes";
import { useListMyApplicationsQuery } from "../../api/applicationsApi";

/** Où mène « Postuler » pour une offre : l'envoi, ou la candidature déjà partie. */
export function useOfferApplication(
  offerId: string,
  tailoredCvId?: string,
): { isSent: boolean; href: string } {
  const { data } = useListMyApplicationsQuery();
  const sent = data?.sent.find((card) => card.offerId === offerId);
  return sent
    ? { isSent: true, href: candidatePaths.application(sent.id) }
    : { isSent: false, href: candidatePaths.apply(offerId, tailoredCvId) };
}
