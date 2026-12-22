import type { ComponentProps, ReactNode } from "react";

import { cn } from "@/shared/lib/utils";

import { Label } from "./label";

/**
 * Mise en page d'un formulaire : un `Field` = libellé, contrôle, aide, erreur.
 * Pas de logique de validation ici : React Hook Form + Zod la portent.
 */
function FieldGroup({ className, ...props }: ComponentProps<"div">) {
  return (
    <div
      data-slot="field-group"
      className={cn("flex w-full flex-col gap-3", className)}
      {...props}
    />
  );
}

function FieldSet({ className, ...props }: ComponentProps<"fieldset">) {
  return (
    <fieldset
      data-slot="field-set"
      className={cn("flex flex-col gap-3", className)}
      {...props}
    />
  );
}

function FieldLegend({ className, ...props }: ComponentProps<"legend">) {
  return (
    <legend
      data-slot="field-legend"
      className={cn("mb-1 text-sm font-medium", className)}
      {...props}
    />
  );
}

interface FieldProps extends ComponentProps<"div"> {
  /** Horizontal : case à cocher ou interrupteur à gauche, texte à droite. */
  orientation?: "vertical" | "horizontal";
  invalid?: boolean;
}

function Field({
  className,
  orientation = "vertical",
  invalid,
  ...props
}: FieldProps) {
  return (
    <div
      role="group"
      data-slot="field"
      data-orientation={orientation}
      data-invalid={invalid || undefined}
      className={cn(
        "group/field flex w-full gap-2",
        orientation === "vertical" ? "flex-col" : "flex-row items-start gap-3",
        className,
      )}
      {...props}
    />
  );
}

function FieldContent({ className, ...props }: ComponentProps<"div">) {
  return (
    <div
      data-slot="field-content"
      className={cn("flex flex-1 flex-col gap-1", className)}
      {...props}
    />
  );
}

function FieldLabel({ className, ...props }: ComponentProps<typeof Label>) {
  return (
    <Label
      data-slot="field-label"
      className={cn("leading-snug", className)}
      {...props}
    />
  );
}

function FieldDescription({ className, ...props }: ComponentProps<"p">) {
  return (
    <p
      data-slot="field-description"
      className={cn(
        "text-sm leading-relaxed text-muted-foreground [&>a]:text-primary [&>a]:underline",
        className,
      )}
      {...props}
    />
  );
}

/** Message d'erreur du champ : dit ce qui ne va pas et quoi faire. Rien n'est rendu sans message. */
function FieldError({ className, children, ...props }: ComponentProps<"p">) {
  if (!children) return null;

  return (
    <p
      role="alert"
      data-slot="field-error"
      className={cn("text-sm text-destructive", className)}
      {...props}
    >
      {children}
    </p>
  );
}

/** Séparateur avec un mot au milieu (« ou »). */
function FieldSeparator({
  children,
  className,
}: {
  children?: ReactNode;
  className?: string;
}) {
  return (
    <div
      data-slot="field-separator"
      className={cn(
        "flex items-center gap-3 text-sm text-muted-foreground",
        className,
      )}
    >
      <span className="h-px flex-1 bg-border" />
      {children}
      {children ? <span className="h-px flex-1 bg-border" /> : null}
    </div>
  );
}

export {
  Field,
  FieldContent,
  FieldDescription,
  FieldError,
  FieldGroup,
  FieldLabel,
  FieldLegend,
  FieldSeparator,
  FieldSet,
};
