import type { ReactNode } from "react";
import { Link } from "react-router-dom";

import { CreditCoinsIllustration } from "@/components/illustrations";
import { buttonVariants } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import { candidatePaths } from "../../../../../routes/candidateRoutes";
import type { CreditPack, PackSize } from "../../../../models/CreditPack";

/** UC-023 : ce qu'on achète, avant de payer ; le bouton n'est ici que sur ordinateur. */
export function PaySummary({
  pack,
  size,
  priceLabel,
  balanceAfter,
  className,
  children,
}: {
  pack: CreditPack;
  size: PackSize;
  priceLabel: string;
  /** `null` tant que le solde n'est pas lu. */
  balanceAfter: number | null;
  className?: string;
  children: ReactNode;
}) {
  const { formatMessage } = useI18n();
  const credits = (count: number) =>
    formatMessage({ id: "pages.credits.packs.credits", values: { count } });

  return (
    <section
      aria-label={formatMessage({ id: "pages.credits.payment.title" })}
      className={cn("surface flex flex-col gap-2 p-3 md:p-4", className)}
    >
      <div className="flex items-center gap-3">
        <CreditCoinsIllustration size={size} className="-ml-1 h-12" />
        <div className="flex min-w-0 flex-1 flex-col">
          <span className="text-lg leading-tight font-semibold">
            {credits(pack.credits)}
          </span>
          <span className="text-[0.8125rem] text-muted-foreground">
            {formatMessage({
              id: "pages.credits.payment.packName",
              values: { name: pack.name },
            })}
          </span>
        </div>
        <Link
          to={candidatePaths.credits}
          className={buttonVariants({ variant: "ghost", className: "-mr-2" })}
        >
          {formatMessage({ id: "pages.credits.payment.change" })}
        </Link>
      </div>
      <dl className="flex flex-col text-[0.9375rem]">
        {balanceAfter !== null && (
          <div className="flex justify-between gap-3 border-t py-2">
            <dt className="text-muted-foreground">
              {formatMessage({ id: "pages.credits.payment.balanceAfter" })}
            </dt>
            <dd className="tabular-nums">{credits(balanceAfter)}</dd>
          </div>
        )}
        <div className="flex justify-between gap-3 border-t pt-2 text-lg font-semibold">
          <dt>{formatMessage({ id: "pages.credits.payment.total" })}</dt>
          <dd className="tabular-nums">{priceLabel}</dd>
        </div>
      </dl>
      <div className="hidden pt-2 md:block">{children}</div>
    </section>
  );
}
