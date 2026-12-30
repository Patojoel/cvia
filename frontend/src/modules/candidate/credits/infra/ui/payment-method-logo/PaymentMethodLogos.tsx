import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import type { PaymentMethodCode } from "../../../models/Payment";
import { PaymentMethodLogo } from "./PaymentMethodLogo";

/** Les opérateurs du pays, dans leur ordre. */
export function PaymentMethodLogos({
  methods,
  className,
}: {
  methods: readonly PaymentMethodCode[];
  className?: string;
}) {
  const { formatMessage } = useI18n();
  return (
    <span className={cn("flex shrink-0 items-center gap-1.5", className)}>
      {methods.map((method) => (
        <PaymentMethodLogo
          key={method}
          method={method}
          alt={formatMessage({
            id: `pages.credits.payment.methods.${method}`,
          })}
        />
      ))}
    </span>
  );
}
