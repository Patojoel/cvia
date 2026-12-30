import { LanguagesIcon } from "lucide-react";
import { useId } from "react";

import { ActionError } from "@/components/feedback/ActionError";
import { Button } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { CreditPrice } from "@/modules/candidate/credits/infra/ui/credit-price/CreditPrice";
import { TopUpAction } from "@/modules/candidate/credits/infra/ui/top-up/TopUpAction";

import { useTranslateCv, type TranslateCvOptions } from "./useTranslateCv";

/** UC-097 : « Traduire en anglais » avec son prix, ou la recharge. */
export function TranslateCvView(options: TranslateCvOptions) {
  const { formatMessage } = useI18n();
  const translation = useTranslateCv(options);
  const hintId = useId();
  const isShort = !translation.canAfford && translation.balance !== null;

  return (
    <section className="surface flex flex-col gap-2 p-3">
      <ActionError
        message={translation.errorMessage}
        onRetry={translation.retry}
      />
      {!isShort &&
        translation.targets.map((target) => (
          <Button
            key={target}
            type="button"
            size="lg"
            variant="outline"
            className="w-full"
            disabled={!translation.canAfford || translation.sending !== null}
            pendingLabel={
              translation.sending === target &&
              formatMessage({ id: "loading.translateSend" })
            }
            aria-describedby={hintId}
            onClick={() => translation.translate(target)}
          >
            <LanguagesIcon aria-hidden="true" />
            {formatMessage({ id: `cvs.translation.action.${target}` })}
            <CreditPrice cost={translation.cost} />
          </Button>
        ))}
      <p id={hintId} className="text-center text-xs text-muted-foreground">
        {formatMessage({
          id: isShort ? "cvs.translation.notEnough" : "cvs.translation.hint",
          values: {
            balance: translation.balance ?? 0,
            cost: translation.cost,
          },
        })}
      </p>
      {isShort && (
        <TopUpAction
          variant="outline"
          className="w-full"
          aria-describedby={hintId}
        />
      )}
    </section>
  );
}
