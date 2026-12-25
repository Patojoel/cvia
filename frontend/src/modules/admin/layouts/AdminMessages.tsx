import { useEffect, useState, type ReactNode } from "react";
import { IntlProvider, useIntl } from "react-intl";

import { AppLoader } from "@/components/feedback/Loaders";
import { loadAdminMessages } from "@/lib/i18n/lang/admin/loadAdminMessages";

/**
 * Ajoute les textes de l'espace admin à ceux de l'application. Ils sont dans
 * leurs propres morceaux : un candidat ne les télécharge pas.
 */
export function AdminMessages({ children }: { children: ReactNode }) {
  const { locale, messages, onError } = useIntl();
  const [admin, setAdmin] = useState<Record<string, string>>();

  useEffect(() => {
    let isCurrent = true;
    void loadAdminMessages(locale).then((texts) => {
      if (isCurrent) setAdmin(texts);
    });
    return () => {
      isCurrent = false;
    };
  }, [locale]);

  if (!admin) return <AppLoader />;

  return (
    <IntlProvider
      locale={locale}
      messages={{ ...(messages as Record<string, string>), ...admin }}
      onError={onError}
    >
      {children}
    </IntlProvider>
  );
}
