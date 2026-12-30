import { ChevronRightIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { candidatePaths } from "@/modules/candidate/routes/candidateRoutes";

import { PaymentMethodLogos } from "../payment-method-logo/PaymentMethodLogos";
import { useTopUpMethods } from "./useTopUpMethods";

/** UC-022 : de l'accueil à la recharge, avec les opérateurs que l'on reconnaît à leur logo. */
export function TopUpCardView() {
  const { formatMessage } = useI18n();
  const topUp = useTopUpMethods();
  if (!topUp.isOpen) return null;

  return (
    <Link
      to={candidatePaths.credits}
      className="surface flex min-h-18 items-center gap-3 p-3 outline-none hover:bg-muted focus-visible:ring-3 focus-visible:ring-ring/40 md:p-4"
    >
      <span className="flex min-w-0 flex-1 flex-col gap-2 md:flex-row md:items-center md:justify-between">
        <span className="flex min-w-0 flex-col">
          <span className="leading-tight font-semibold">
            {formatMessage({ id: "credits.topUp" })}
          </span>
          <span className="text-sm text-muted-foreground">
            {formatMessage({ id: "credits.topUpHint" })}
          </span>
        </span>
        <PaymentMethodLogos methods={topUp.methods} />
      </span>
      <ChevronRightIcon
        className="size-5 shrink-0 text-muted-foreground"
        aria-hidden="true"
      />
    </Link>
  );
}
