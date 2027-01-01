import { SmartphoneIcon } from "lucide-react";

import type { PaymentMethodCode } from "../../../models/Payment";
import { cn } from "@/shared/lib/utils";

import mtnMomoFullLogo from "./mtn-momo-full.svg";
import mtnMomoLogo from "./mtn-momo.svg";
import orangeMoneyFullLogo from "./orange-money-full.svg";
import orangeMoneyLogo from "./orange-money.svg";

/** Les logos officiels, sans retouche de couleur : le client reconnaît son opérateur. */
const LOGOS: Partial<
  Record<PaymentMethodCode, { mark: string; full: string }>
> = {
  mtn_momo: { mark: mtnMomoLogo, full: mtnMomoFullLogo },
  orange_money: { mark: orangeMoneyLogo, full: orangeMoneyFullLogo },
};

/**
 * Le logo d'un opérateur sur son propre fond, le même en thème sombre. `mark` :
 * le signe seul, à côté du nom ; `full` : avec le nom, en grand. `alt` est vide
 * quand le nom est déjà écrit à côté. Sans logo fourni, un téléphone (UC-115 :
 * Wave, Moov Money, Free Money).
 */
export function PaymentMethodLogo({
  method,
  variant = "mark",
  alt = "",
  className,
}: {
  method: PaymentMethodCode;
  variant?: "mark" | "full";
  alt?: string;
  className?: string;
}) {
  const logo = LOGOS[method];
  if (method === "other") return null;
  if (logo)
    return (
      <img
        src={logo[variant]}
        alt={alt}
        className={cn(
          "h-9 w-auto shrink-0",
          variant === "mark" ? "rounded-[22%]" : "rounded-2xl",
          className,
        )}
      />
    );

  return (
    <span
      className={cn(
        "inline-flex aspect-square h-9 shrink-0 items-center justify-center rounded-[22%] border bg-card text-foreground",
        className,
      )}
    >
      <SmartphoneIcon aria-hidden="true" className="size-1/2" />
      {alt && <span className="sr-only">{alt}</span>}
    </span>
  );
}
