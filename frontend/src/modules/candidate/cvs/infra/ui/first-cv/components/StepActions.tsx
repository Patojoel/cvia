import { ChevronLeftIcon } from "lucide-react";
import type { ReactNode } from "react";

import { FocusActions } from "@/components/focus-shell";
import { Button } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { CreditPrice } from "@/modules/candidate/credits/infra/ui/credit-price/CreditPrice";

/** Le bas de l'écran : revenir, continuer ; un bouton éteint dit ce qui manque. */
export function StepActions({
  label,
  onContinue,
  missing,
  isBlocked = false,
  pending = false,
  pendingLabel,
  cost,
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
  /** Ce qui se passe pendant l'attente (« On crée votre CV »). */
  pendingLabel?: string;
  /** Ce que coûte « Continuer », en crédits. */
  cost?: number;
  onBack?: () => void;
  backLabel?: string;
  /** À la place de « Continuer » (ex. « Plus tard »). */
  children?: ReactNode;
}) {
  const { formatMessage } = useI18n();
  return (
    <FocusActions>
      <div className="flex w-full flex-col gap-1.5 md:w-auto md:items-end">
        {missing && (
          <p id="step-missing" className="text-center text-sm">
            {missing}
          </p>
        )}
        <div className="flex w-full gap-2 md:w-auto">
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
              disabled={!!missing || isBlocked}
              pendingLabel={
                pending &&
                (pendingLabel ?? formatMessage({ id: "loading.save" }))
              }
              aria-describedby={missing ? "step-missing" : undefined}
              onClick={onContinue}
            >
              {label}
              {cost !== undefined && <CreditPrice cost={cost} />}
            </Button>
          )}
        </div>
      </div>
    </FocusActions>
  );
}
