import { AuthStepContent } from "../components/AuthStepContent";
import { AuthStepList } from "../components/AuthSteps";
import { AUTH_UNDER_TOP_BAR, AuthTopBar } from "../components/AuthTopBar";
import { FeatureCarousel } from "../components/FeatureCarousel";
import type { AuthFlowBehavior } from "../useAuthFlow";
import { cn } from "@/shared/lib/utils";

/**
 * Connexion sur ordinateur : panneau de la couleur principale à gauche
 * (photos des fonctionnalités et étapes), formulaire à droite.
 */
export function AuthDesktopLayout({ flow }: { flow: AuthFlowBehavior }) {
  return (
    <div className="flex min-h-dvh flex-col bg-background">
      <AuthTopBar onBack={flow.back} />

      <div className={cn(AUTH_UNDER_TOP_BAR, "grid flex-1 grid-cols-2")}>
        <aside className="flex flex-col overflow-hidden bg-primary pb-10 text-primary-foreground">
          <FeatureCarousel
            appearance="panel"
            autoPlay
            photoClassName="h-[46vh]"
            contentClassName="px-10"
          />
          <AuthStepList step={flow.step} className="mt-auto px-10 pt-6" />
        </aside>

        <main className="flex items-center justify-center px-10 pt-12 pb-6">
          <div className="w-full max-w-md">
            <AuthStepContent flow={flow} />
          </div>
        </main>
      </div>
    </div>
  );
}
