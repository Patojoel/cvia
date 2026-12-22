import { Input as InputPrimitive } from "@base-ui/react/input";
import type { ComponentProps } from "react";

import { cn } from "@/shared/lib/utils";

/**
 * Champ avec un élément collé devant ou derrière (indicatif « +237 », icône,
 * bouton « Coller »). Le cadre prend le focus et l'erreur du champ.
 */
function InputGroup({ className, ...props }: ComponentProps<"div">) {
  return (
    <div
      data-slot="input-group"
      role="group"
      className={cn(
        "flex h-12 w-full min-w-0 items-center overflow-hidden rounded-xl border border-input bg-background transition-colors",
        "has-[[data-slot=input-group-control]:focus-visible]:border-ring has-[[data-slot=input-group-control]:focus-visible]:ring-3 has-[[data-slot=input-group-control]:focus-visible]:ring-ring/40",
        "has-[[aria-invalid=true]]:border-destructive has-[[aria-invalid=true]]:ring-3 has-[[aria-invalid=true]]:ring-destructive/20",
        "has-[:disabled]:opacity-50",
        className,
      )}
      {...props}
    />
  );
}

interface InputGroupAddonProps extends ComponentProps<"div"> {
  align?: "start" | "end";
  /** Fond grisé et trait de séparation, pour une valeur fixe comme l'indicatif. */
  variant?: "plain" | "muted";
}

function InputGroupAddon({
  className,
  align = "start",
  variant = "plain",
  ...props
}: InputGroupAddonProps) {
  return (
    <div
      data-slot="input-group-addon"
      data-align={align}
      className={cn(
        "flex h-full shrink-0 items-center gap-2 px-3 text-base text-muted-foreground [&_svg:not([class*='size-'])]:size-5",
        align === "end" && "order-last",
        variant === "muted" &&
          "bg-muted font-medium text-foreground tabular-nums",
        variant === "muted" &&
          (align === "start"
            ? "border-r border-input"
            : "border-l border-input"),
        className,
      )}
      {...props}
    />
  );
}

function InputGroupInput({ className, ...props }: InputPrimitive.Props) {
  return (
    <InputPrimitive
      data-slot="input-group-control"
      className={cn(
        "h-full min-w-0 flex-1 bg-transparent px-3 text-base outline-none placeholder:text-muted-foreground disabled:cursor-not-allowed",
        className,
      )}
      {...props}
    />
  );
}

export { InputGroup, InputGroupAddon, InputGroupInput };
