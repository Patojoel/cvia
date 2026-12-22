import type { ComponentProps } from "react";

import { cn } from "@/shared/lib/utils";

import { controlClassName } from "./input";

/** Zone de texte qui grandit avec son contenu (texte d'une offre, réponse libre). */
function Textarea({ className, ...props }: ComponentProps<"textarea">) {
  return (
    <textarea
      data-slot="textarea"
      className={cn(
        controlClassName,
        "field-sizing-content min-h-28 resize-none px-3 py-3 leading-relaxed",
        className,
      )}
      {...props}
    />
  );
}

export { Textarea };
