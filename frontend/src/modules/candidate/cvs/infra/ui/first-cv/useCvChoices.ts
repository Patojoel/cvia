import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { defaultCvLanguage } from "@/modules/candidate/documents/models/CvLayout";

import { NO_CHOICES } from "../../../models/CvChoices";
import { useGetMyCvChoicesQuery } from "../../api/cvsApi";

/** UC-039 : les réponses à toucher ; en attendant ou hors ligne, on écrit la sienne (R7). */
export function useCvChoices() {
  const { language } = useI18n();
  const query = useGetMyCvChoicesQuery(defaultCvLanguage(language));
  return { choices: query.data ?? NO_CHOICES, isLoading: query.isLoading };
}
