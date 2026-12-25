import { CoinsIcon, LanguagesIcon } from "lucide-react";
import { useId } from "react";
import { Link } from "react-router-dom";

import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button, buttonVariants } from "@/components/ui/button";
import { Pill } from "@/components/ui/pill";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { useTranslateCv, type TranslateCvOptions } from "./useTranslateCv";

/** UC-097 : « Traduire en anglais » avec son prix, ou la recharge. */
export function TranslateCvView(options: TranslateCvOptions) {
  const { formatMessage } = useI18n();
  const translation = useTranslateCv(options);
  const hintId = useId();
  const isShort = !translation.canAfford && translation.balance !== null;

  return (
    <section className="surface flex flex-col gap-2 p-3">
      {translation.errorMessage && (
        <Alert variant="destructive">
          <AlertDescription>{translation.errorMessage}</AlertDescription>
        </Alert>
      )}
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
            <Pill tone="highlight">
              {formatMessage({
                id: "cvs.cost",
                values: { count: translation.cost },
              })}
            </Pill>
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
        <Link
          to={translation.creditsHref}
          aria-describedby={hintId}
          className={buttonVariants({
            size: "lg",
            variant: "outline",
            className: "w-full",
          })}
        >
          <CoinsIcon aria-hidden="true" />
          {formatMessage({ id: "cvs.tailor.topUp" })}
        </Link>
      )}
    </section>
  );
}
