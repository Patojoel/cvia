import { ScrollArea as ScrollAreaPrimitive } from "@base-ui/react/scroll-area";
import type { Ref } from "react";

import { cn } from "@/shared/lib/utils";

/**
 * Une zone qui défile en elle-même (Base UI). Sa barre reste visible tant qu'il
 * y a quelque chose à défiler : sur Mac, celle du système se cache. La hauteur
 * maximale se donne par `className`.
 */
function ScrollArea({
  className,
  children,
  viewportRef,
  "aria-label": label,
  ...props
}: ScrollAreaPrimitive.Root.Props & {
  /** L'élément qui défile, pour y amener une partie. */
  viewportRef?: Ref<HTMLDivElement>;
}) {
  return (
    <ScrollAreaPrimitive.Root
      data-slot="scroll-area"
      className={cn("relative flex min-h-0 flex-col", className)}
      {...props}
    >
      <ScrollAreaPrimitive.Viewport
        ref={viewportRef}
        aria-label={label}
        role={label ? "region" : undefined}
        className="min-h-0 flex-1 rounded-[inherit] outline-none focus-visible:ring-3 focus-visible:ring-ring/40"
      >
        {children}
      </ScrollAreaPrimitive.Viewport>
      <ScrollAreaPrimitive.Scrollbar className="absolute inset-y-1 right-1 z-10 flex w-2 touch-none justify-center rounded-full bg-foreground/10 select-none">
        <ScrollAreaPrimitive.Thumb className="w-full rounded-full bg-foreground/45 transition-colors hover:bg-foreground/60" />
      </ScrollAreaPrimitive.Scrollbar>
    </ScrollAreaPrimitive.Root>
  );
}

export { ScrollArea };
