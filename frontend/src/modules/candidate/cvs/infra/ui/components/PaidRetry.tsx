import { RotateCwIcon } from "lucide-react";
import { useId } from "react";

import { Button } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { CreditPrice } from "@/modules/candidate/credits/infra/ui/credit-price/CreditPrice";
import { TopUpAction } from "@/modules/candidate/credits/infra/ui/top-up/TopUpAction";
import { cn } from "@/shared/lib/utils";

import { usePaidRetry } from "./usePaidRetry";

/**
 * « Réessayer » une tâche IA échouée : une nouvelle demande, avec son prix, ou
 * la recharge si le solde est trop court.
 */
export function PaidRetry({
  cost,
  sending,
  onRetry,
  className,
}: {
  cost: number;
  sending: boolean;
  onRetry: () => void;
  className?: string;
}) {
  const { formatMessage } = useI18n();
  const retry = usePaidRetry(cost);
  const hintId = useId();

  if (retry.isShort)
    return (
      <div className={cn("flex flex-col gap-1", className)}>
        <TopUpAction className="w-full" aria-describedby={hintId} />
        <p id={hintId} className="text-center text-xs text-muted-foreground">
          {formatMessage({
            id: "cvs.retry.notEnough",
            values: { balance: retry.balance, cost },
          })}
        </p>
      </div>
    );

  return (
    <Button
      type="button"
      size="lg"
      className={cn("w-full", className)}
      disabled={!retry.canAfford || sending}
      pendingLabel={sending && formatMessage({ id: "loading.retry" })}
      onClick={onRetry}
    >
      <RotateCwIcon aria-hidden="true" />
      {formatMessage({ id: "common.retry" })}
      <CreditPrice cost={cost} />
    </Button>
  );
}
