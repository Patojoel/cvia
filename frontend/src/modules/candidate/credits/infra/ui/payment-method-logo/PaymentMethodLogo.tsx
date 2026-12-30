import { SmartphoneIcon } from "lucide-react";

import type { PaymentMethodCode } from "../../../models/Payment";
import { cn } from "@/shared/lib/utils";

import mtnMomoLogo from "./mtn-momo.svg";
import orangeMoneyLogo from "./orange-money.svg";

/** Les logos officiels, sans retouche de couleur : le client reconnaît son opérateur. */
const LOGOS: Partial<Record<PaymentMethodCode, string>> = {
  mtn_momo: mtnMomoLogo,
  orange_money: orangeMoneyLogo,
};

/**
 * Le logo d'un opérateur sur sa plaque blanche, lisible aussi en thème sombre.
 * `alt` est vide quand le nom est déjà écrit à côté. Sans logo fourni, un
 * téléphone (UC-115 : Wave, Moov Money, Free Money).
 */
export function PaymentMethodLogo({
  method,
  alt = "",
  className,
}: {
  method: PaymentMethodCode;
  alt?: string;
  className?: string;
}) {
  const logo = LOGOS[method];
  return method === "other" ? null : (
    <span
      className={cn(
        "inline-flex h-9 shrink-0 items-center justify-center rounded-lg border bg-white px-1.5 py-1",
        className,
      )}
    >
      {logo ? (
        <img src={logo} alt={alt} className="h-full w-auto" />
      ) : (
        <>
          {/* Noir sur la plaque blanche, dans les deux thèmes. */}
          <SmartphoneIcon aria-hidden="true" className="size-5 text-black" />
          {alt && <span className="sr-only">{alt}</span>}
        </>
      )}
    </span>
  );
}
