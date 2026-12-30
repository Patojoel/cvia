import { CoinsIcon, GiftIcon } from "lucide-react";
import type { ComponentProps } from "react";
import { Link } from "react-router-dom";

import { Button, buttonVariants } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { PhoneNumberSheet } from "@/modules/candidate/profile/infra/ui/phone-number-sheet/PhoneNumberSheet";
import { candidatePaths } from "@/modules/candidate/routes/candidateRoutes";

import { useWaitingCredits } from "../waiting-credits/useWaitingCredits";

type ButtonLook = Pick<
  ComponentProps<typeof Button>,
  "variant" | "size" | "aria-describedby"
> & { className?: string };

/**
 * Le solde ne suffit pas (UC-021 R12) : recevoir ses crédits offerts si le
 * compte n'a pas encore vérifié son numéro, sinon recharger.
 */
export function TopUpAction({
  variant = "default",
  size = "lg",
  className,
  "aria-describedby": describedBy,
}: ButtonLook) {
  const { formatMessage } = useI18n();
  const waiting = useWaitingCredits();

  if (waiting.count === 0 && waiting.arrival !== "arriving")
    return (
      <>
        {waiting.arrival === "missing" && (
          <p role="status" className="text-center text-sm">
            {formatMessage({ id: "credits.waiting.missing" })}
          </p>
        )}
        <Link
          to={candidatePaths.credits}
          aria-describedby={describedBy}
          className={buttonVariants({ variant, size, className })}
        >
          <CoinsIcon aria-hidden="true" />
          {formatMessage({ id: "credits.topUp" })}
        </Link>
      </>
    );

  return (
    <>
      <Button
        type="button"
        variant={variant}
        size={size}
        className={className}
        aria-describedby={describedBy}
        pendingLabel={
          waiting.arrival === "arriving" &&
          formatMessage({ id: "loading.welcomeCredits" })
        }
        onClick={waiting.verify}
      >
        <GiftIcon aria-hidden="true" />
        {formatMessage({
          id: "credits.waiting.receive",
          values: { count: waiting.count },
        })}
      </Button>
      <PhoneNumberSheet
        key={waiting.isSheetOpen ? "open" : "closed"}
        open={waiting.isSheetOpen}
        onOpenChange={waiting.setSheetOpen}
        note={formatMessage({ id: "credits.waiting.once" })}
      />
    </>
  );
}
