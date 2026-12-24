import { useRender } from "@base-ui/react/use-render";
import { mergeProps } from "@base-ui/react/merge-props";
import type { ComponentType } from "react";

import { Pill } from "@/components/ui/pill";

/** Une grande réponse illustrée : un bouton, ou un lien avec `render`. */
export function OptionCard({
  Illustration,
  title,
  hint,
  price,
  render,
  ...props
}: useRender.ComponentProps<"button"> & {
  Illustration: ComponentType<{ className?: string }>;
  title: string;
  hint: string;
  /** Le coût, toujours dit avant de toucher. */
  price?: { label: string; isFree: boolean };
}) {
  return useRender({
    defaultTagName: "button",
    render,
    props: mergeProps<"button">(
      {
        ...(render ? {} : { type: "button" as const }),
        className:
          "surface flex min-h-25 w-full items-center gap-3 p-3 text-left outline-none hover:bg-muted focus-visible:ring-3 focus-visible:ring-ring/40 disabled:opacity-50",
        children: (
          <>
            <Illustration className="h-18 shrink-0" />
            <span className="flex min-w-0 flex-col items-start gap-1">
              <span className="text-[1.0625rem] leading-tight font-semibold">
                {title}
              </span>
              <span className="text-sm text-muted-foreground">{hint}</span>
              {price && (
                <Pill tone={price.isFree ? "success" : "warning"}>
                  {price.label}
                </Pill>
              )}
            </span>
          </>
        ),
      },
      props,
    ),
  });
}
