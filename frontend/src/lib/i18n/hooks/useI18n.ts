import { useIntl } from "react-intl";

import type { LocalMessage } from "../lang/fr";
import { useLanguage } from "./useLanguage";

interface FormatMessageProps {
  id: LocalMessage;
  values?: Record<string, string | number>;
}

/** Traduction à clés typées : une clé absente du français ne compile pas. */
export function useI18n() {
  const intl = useIntl();
  const { language, setLanguage, locale } = useLanguage();

  const formatMessage = ({ id, values }: FormatMessageProps): string =>
    intl.formatMessage({ id }, values);

  return {
    formatMessage,
    formatNumber: intl.formatNumber,
    formatDate: intl.formatDate,
    formatRelativeTime: intl.formatRelativeTime,
    locale,
    language,
    setLanguage,
  };
}

export type I18nBehavior = ReturnType<typeof useI18n>;
