import { OTPField } from "@base-ui/react/otp-field";

import { cn } from "@/shared/lib/utils";

/**
 * Code à usage unique (Base UI OTPField) : une case par chiffre, collage du
 * code entier, remplissage automatique du SMS (`autoComplete="one-time-code"`).
 */
function InputOTP({
  className,
  length = 6,
  ...props
}: Partial<OTPField.Root.Props>) {
  return (
    <OTPField.Root
      data-slot="input-otp"
      length={length}
      validationType="numeric"
      inputMode="numeric"
      autoComplete="one-time-code"
      className={cn("grid gap-2", className)}
      style={{ gridTemplateColumns: `repeat(${length}, minmax(0, 1fr))` }}
      {...props}
    />
  );
}

function InputOTPSlot({ className, ...props }: OTPField.Input.Props) {
  return (
    <OTPField.Input
      data-slot="input-otp-slot"
      className={cn(
        "h-14 w-full min-w-0 rounded-xl border border-input bg-background text-center text-2xl font-semibold tabular-nums outline-none transition-colors focus-visible:border-ring focus-visible:ring-3 focus-visible:ring-ring/40 aria-invalid:border-destructive aria-invalid:ring-3 aria-invalid:ring-destructive/20 data-filled:border-foreground/40",
        className,
      )}
      {...props}
    />
  );
}

export { InputOTP, InputOTPSlot };
