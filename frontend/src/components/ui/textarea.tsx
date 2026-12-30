import { Field as FieldPrimitive } from "@base-ui/react/field";
import type { ComponentProps } from "react";

import { cn } from "@/shared/lib/utils";

import { controlClassName } from "./input";

/**
 * Zone de texte qui grandit avec son contenu (texte d'une offre, réponse
 * libre), sur `Field.Control` de Base UI : reliée au `Field` qui l'entoure.
 */
function Textarea({
  className,
  value,
  defaultValue,
  ...props
}: ComponentProps<"textarea">) {
  return (
    <FieldPrimitive.Control
      data-slot="textarea"
      value={value}
      defaultValue={defaultValue}
      className={cn(
        controlClassName,
        "field-sizing-content min-h-28 resize-none px-3 py-3 leading-relaxed",
        className,
      )}
      render={<textarea {...props} />}
    />
  );
}

export { Textarea };
