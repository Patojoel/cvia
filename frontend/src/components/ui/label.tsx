import type { ComponentProps } from "react";

import { cn } from "@/shared/lib/utils";

const labelClassName =
  "flex items-center gap-2 text-sm leading-none font-medium select-none peer-disabled:cursor-not-allowed peer-disabled:opacity-50";

/** Un libellé hors d'un `Field` (qui a le sien, `FieldLabel`). */
function Label({ className, ...props }: ComponentProps<"label">) {
  return (
    <label
      data-slot="label"
      className={cn(labelClassName, className)}
      {...props}
    />
  );
}

export { Label, labelClassName };
