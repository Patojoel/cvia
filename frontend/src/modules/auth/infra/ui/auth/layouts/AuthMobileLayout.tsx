import { useEffect, useState, type CSSProperties } from "react";

import { AuthStepContent } from "../components/AuthStepContent";
import { AuthTopBar } from "../components/AuthTopBar";
import { FeatureCarousel } from "../components/FeatureCarousel";
import type { AuthFlowBehavior } from "../useAuthFlow";

/** Hauteur du panneau du bas, pour placer la légende des photos juste au-dessus. */
function useHeight() {
  const [element, setElement] = useState<HTMLElement | null>(null);
  const [height, setHeight] = useState(0);

  useEffect(() => {
    if (!element) return;
    const observer = new ResizeObserver(([entry]) =>
      setHeight(entry?.borderBoxSize[0]?.blockSize ?? 0),
    );
    observer.observe(element);
    return () => observer.disconnect();
  }, [element]);

  return { ref: setElement, height };
}

/**
 * Connexion sur mobile : la photo occupe tout l'écran, le formulaire monte
 * du bas dans un panneau arrondi.
 */
export function AuthMobileLayout({ flow }: { flow: AuthFlowBehavior }) {
  const { ref: sheetRef, height: sheetHeight } = useHeight();
  const formTakesScreen = flow.step !== "welcome";

  const style = {
    "--auth-sheet-height": `${sheetHeight}px`,
  } as CSSProperties;

  return (
    <div
      className="relative min-h-dvh overflow-hidden bg-neutral-900"
      style={style}
    >
      <div className="fixed inset-0">
        <FeatureCarousel
          appearance="fullbleed"
          autoPlay
          bare={formTakesScreen}
        />
      </div>

      <AuthTopBar onBack={flow.back} />

      <div
        ref={sheetRef}
        className="absolute inset-x-0 bottom-0 z-10 max-h-[calc(100dvh-5rem)] overflow-y-auto rounded-t-3xl bg-background px-5 pt-2 pb-6 shadow-2xl"
      >
        <div
          aria-hidden="true"
          className="mx-auto mb-4 h-1 w-10 rounded-full bg-border"
        />
        <AuthStepContent flow={flow} />
      </div>
    </div>
  );
}
