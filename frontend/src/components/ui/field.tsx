import { Field as FieldPrimitive } from "@base-ui/react/field";
import { Fieldset as FieldsetPrimitive } from "@base-ui/react/fieldset";
import type { ComponentProps, ReactNode } from "react";

import { cn } from "@/shared/lib/utils";

import { labelClassName } from "./label";

/**
 * Mise en page d'un formulaire sur `Field` de Base UI : un `Field` = libellé,
 * contrôle, aide, erreur, reliés entre eux pour les lecteurs d'écran. Pas de
 * logique de validation ici : les règles vivent dans `models/`. Le libellé,
 * l'aide et l'erreur ne se rendent qu'à l'intérieur d'un `Field`.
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

function FieldSet({ className, ...props }: FieldsetPrimitive.Root.Props) {
  return (
    <FieldsetPrimitive.Root
      data-slot="field-set"
      className={cn("flex flex-col gap-3", className)}
      {...props}
    />
  );
}

function FieldLegend({ className, ...props }: FieldsetPrimitive.Legend.Props) {
  return (
    <FieldsetPrimitive.Legend
      data-slot="field-legend"
      className={cn("mb-1 text-sm font-medium", className)}
      {...props}
    />
  );
}

interface FieldProps extends FieldPrimitive.Root.Props {
  /** Horizontal : case à cocher ou interrupteur à gauche, texte à droite. */
  orientation?: "vertical" | "horizontal";
}

function Field({ className, orientation = "vertical", ...props }: FieldProps) {
  return (
    <FieldPrimitive.Root
      data-slot="field"
      data-orientation={orientation}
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

function FieldLabel({ className, ...props }: FieldPrimitive.Label.Props) {
  return (
    <FieldPrimitive.Label
      data-slot="field-label"
      className={cn(labelClassName, "leading-snug", className)}
      {...props}
    />
  );
}

function FieldDescription({
  className,
  ...props
}: FieldPrimitive.Description.Props) {
  return (
    <FieldPrimitive.Description
      data-slot="field-description"
      className={cn(
        "text-sm leading-relaxed text-muted-foreground [&>a]:text-primary [&>a]:underline",
        className,
      )}
      {...props}
    />
  );
}

/** Aide qui n'appartient pas à un seul champ : un groupe de champs, un bouton. Se rend partout. */
function FieldHint({ className, ...props }: ComponentProps<"p">) {
  return (
    <p
      data-slot="field-hint"
      className={cn("text-sm leading-relaxed text-muted-foreground", className)}
      {...props}
    />
  );
}

/** Message d'erreur du champ : dit ce qui ne va pas et quoi faire. Rien n'est rendu sans message. */
function FieldError({
  className,
  children,
  ...props
}: Omit<FieldPrimitive.Error.Props, "match" | "render">) {
  if (!children) return null;

  return (
    <FieldPrimitive.Error
      match
      render={<p />}
      role="alert"
      data-slot="field-error"
      className={cn("text-sm text-destructive", className)}
      {...props}
    >
      {children}
    </FieldPrimitive.Error>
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
  FieldHint,
  FieldLabel,
  FieldLegend,
  FieldSeparator,
  FieldSet,
};
