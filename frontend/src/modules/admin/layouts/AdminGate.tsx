import { AppShell } from "@/components/app-shell";
import { PageLoader } from "@/components/feedback/Loaders";
import { QueryError } from "@/components/ui/query-error";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useAccountLanguage } from "@/modules/auth/infra/ui/useAccountLanguage";
import { useCandidateNavigation } from "@/modules/candidate/navigation/useCandidateNavigation";
import { NotFoundPageView } from "@/modules/candidate/not-found/infra/ui/not-found-page/NotFoundPageView";

import { adminNavigation } from "../navigation/adminNavigation.config";
import { AdminMessages } from "./AdminMessages";
import { useAdminGate } from "./useAdminGate";

/** UC-072 : l'espace admin, ou la même page introuvable que pour une adresse inconnue. */
export function AdminGate() {
  const { formatMessage } = useI18n();
  const gate = useAdminGate();

  if (gate.access === "loading")
    return <PageLoader label={formatMessage({ id: "loading.route" })} />;
  if (gate.access === "error")
    return (
      <main className="p-3">
        <QueryError
          error={gate.error}
          onRetry={gate.retry}
          isRetrying={gate.isRetrying}
        />
      </main>
    );
  if (gate.access === "denied") return <CandidateNotFound />;

  return (
    <AdminMessages>
      <AdminLayout />
    </AdminMessages>
  );
}

function CandidateNotFound() {
  useAccountLanguage();
  const navigation = useCandidateNavigation();
  return (
    <AppShell config={navigation}>
      <NotFoundPageView />
    </AppShell>
  );
}

/** RC8 : l'espace suit la langue du compte de l'admin. */
function AdminLayout() {
  useAccountLanguage();
  return <AppShell config={adminNavigation} />;
}
