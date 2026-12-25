import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { toUiLanguage } from "@/modules/auth/models/UiLanguage";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import { useGetJobSearchOptionsQuery } from "../../api/jobSearchesApi";

/** L'entrée « Trouver des offres » : proposée seulement si la recherche est ouverte. */
export function useFindOffersCard(tailoredCvId: string | null) {
  const { language: appLanguage } = useI18n();
  const language = toUiLanguage(appLanguage);
  const query = useGetJobSearchOptionsQuery(
    { language, tailoredCvId },
    { refetchOnMountOrArgChange: true },
  );
  const options = query.isError ? undefined : query.data;

  return {
    isShown: options?.isOpen === true,
    cost: options?.credits ?? 0,
    href: candidatePaths.findOffers(tailoredCvId),
  };
}

export type FindOffersCardBehavior = ReturnType<typeof useFindOffersCard>;
