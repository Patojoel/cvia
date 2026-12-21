import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import type { AuthStep } from "../../../../models/authStep";

/** Titre de l'étape du formulaire (numéro ou code). */
export function AuthFormHeading({
  step,
  className,
}: {
  step: AuthStep;
  className?: string;
}) {
  const { formatMessage } = useI18n();
  const isOtp = step === "otp";

  return (
    <div className={cn("flex flex-col gap-2", className)}>
      <h1 className="text-2xl font-semibold text-balance">
        {formatMessage({ id: isOtp ? "auth.otp.title" : "auth.phone.title" })}
      </h1>
      {!isOtp && (
        <p className="text-sm leading-relaxed text-muted-foreground">
          {formatMessage({ id: "auth.phone.subtitle" })}
        </p>
      )}
    </div>
  );
}
