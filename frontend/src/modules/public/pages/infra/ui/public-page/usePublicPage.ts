import { useEffect, useState } from "react";
import { useParams } from "react-router-dom";

import {
  loadMessages,
  SUPPORTED_LANG,
  type Messages,
} from "@/lib/i18n/config/i18n-config";

import { addPrivateMeta } from "../../../models/privateMeta";
import { isPageGone } from "../../../models/PublicPage";
import { useGetPublicPageQuery } from "../../api/publicPagesApi";

/** UC-100 : la page du jeton, dans la langue du CV, hors des moteurs de recherche. */
export function usePublicPage() {
  // 1. Contexte
  const { token = "" } = useParams();

  // 3. État local
  const [texts, setTexts] = useState<{
    locale: string;
    messages: Messages;
  } | null>(null);

  // 4. Lectures
  const query = useGetPublicPageQuery(token);
  const page = query.isError ? undefined : query.data;
  const locale = page ? SUPPORTED_LANG[page.language] : null;

  useEffect(() => addPrivateMeta<HTMLMetaElement>(document), []);
  useEffect(() => {
    if (!locale) return;
    let isCurrent = true;
    loadMessages(locale)
      .then((messages) => {
        if (isCurrent) setTexts({ locale, messages });
      })
      // Textes non téléchargés : la page reste dans la langue de l'application.
      .catch(() => {
        if (isCurrent) setTexts({ locale, messages: {} });
      });
    return () => {
      isCurrent = false;
    };
  }, [locale]);

  const isTranslated = texts !== null && texts.locale === locale;

  // 7. Contrat rendu à la vue
  return {
    page,
    /** `null` : les textes de l'application servent. */
    texts:
      isTranslated && Object.keys(texts.messages).length > 0 ? texts : null,
    isLoading: query.isLoading || (!!page && !isTranslated),
    isGone: query.isError && isPageGone(query.error as { kind?: string }),
    isError: query.isError,
    error: query.error,
    isRetrying: query.isFetching,
    retry: () => void query.refetch(),
  };
}

export type PublicPageBehavior = ReturnType<typeof usePublicPage>;
