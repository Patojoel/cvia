import { ChevronLeftIcon } from "lucide-react";
import type { ReactNode } from "react";

import { AppShellActionBar } from "@/components/app-shell";
import { Button } from "@/components/ui/button";
import { Spinner } from "@/components/ui/spinner";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

/** Le bas de l'écran : revenir, continuer ; un bouton éteint dit ce qui manque. */
export function StepActions({
  label,
  onContinue,
  missing,
  isBlocked = false,
  pending = false,
  onBack,
  backLabel,
  children,
}: {
  label?: string;
  onContinue?: () => void;
  /** Ce qui manque pour continuer. */
  missing?: string | null;
  /** Éteint pour une raison que l'écran explique déjà (ex. solde insuffisant). */
  isBlocked?: boolean;
  pending?: boolean;
  onBack?: () => void;
  backLabel?: string;
  /** À la place de « Continuer » (ex. « Plus tard »). */
  children?: ReactNode;
}) {
  const { formatMessage } = useI18n();
  return (
    <AppShellActionBar>
      <div className="flex w-full flex-col gap-1.5 md:w-auto md:items-end">
        {missing && (
          <p id="step-missing" className="text-center text-sm">
            {missing}
          </p>
        )}
        <div className="flex w-full gap-2">
          {onBack && (
            <Button
              type="button"
              variant="outline"
              size="icon"
              className="size-12.5"
              disabled={pending}
              aria-label={backLabel ?? formatMessage({ id: "firstCv.back" })}
              onClick={onBack}
            >
              <ChevronLeftIcon aria-hidden="true" />
            </Button>
          )}
          {children ?? (
            <Button
              type="button"
              size="lg"
              className="min-w-0 flex-1 md:flex-none md:px-10"
              disabled={!!missing || isBlocked || pending}
              aria-describedby={missing ? "step-missing" : undefined}
              onClick={onContinue}
            >
              {pending && <Spinner />}
              {label}
            </Button>
          )}
        </div>
      </div>
    </AppShellActionBar>
  );
}
