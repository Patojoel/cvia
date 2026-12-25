import { useNavigation } from "react-router-dom";

import { Mascot } from "@/components/mascot";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { LoadingBar } from "./Loaders";

/**
 * Entre deux pages, le temps de télécharger la suivante : l'ancienne reste en
 * place et la mascotte dit qu'on y va. Rien si c'est immédiat.
 */
export function RouteLoader() {
  const { formatMessage } = useI18n();
  const isLoading = useNavigation().state === "loading";
  if (!isLoading) return null;
  return (
    <div
      role="status"
      className="surface pointer-events-none fixed inset-x-0 bottom-[calc(7rem+env(safe-area-inset-bottom))] z-50 mx-auto flex w-fit animate-in items-center gap-3 py-2 pr-5 pl-3 shadow-lg delay-400 duration-200 fade-in fill-mode-backwards slide-in-from-bottom-4"
    >
      <Mascot mood="walk" className="w-14" />
      <span className="flex flex-col gap-2 font-semibold">
        {formatMessage({ id: "loading.route" })}
        <LoadingBar />
      </span>
    </div>
  );
}
