import { Input as InputPrimitive } from "@base-ui/react/input";

import { cn } from "@/shared/lib/utils";

/**
 * Apparence commune des champs (saisie, liste, zone de texte) : 48 px de haut,
 * texte à 16 px pour que l'iPhone ne zoome pas sur le champ.
 */
const controlClassName =
  "w-full min-w-0 rounded-xl border border-input bg-background text-base text-foreground transition-colors outline-none placeholder:text-muted-foreground focus-visible:border-ring focus-visible:ring-3 focus-visible:ring-ring/40 disabled:cursor-not-allowed disabled:opacity-50 aria-invalid:border-destructive aria-invalid:ring-3 aria-invalid:ring-destructive/20";

function Input({ className, type, ...props }: InputPrimitive.Props) {
  return (
    <InputPrimitive
      type={type}
      data-slot="input"
      className={cn(controlClassName, "h-12 px-3", className)}
      {...props}
    />
  );
}

export { Input, controlClassName };
