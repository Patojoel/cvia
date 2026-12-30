import { Slider as SliderPrimitive } from "@base-ui/react/slider";

import { cn } from "@/shared/lib/utils";

/** Curseur (Base UI), zone tactile de 44 px. `aria-label` dit ce qu'il règle. */
function Slider({
  className,
  value,
  onChange,
  "aria-label": label,
  ...props
}: Omit<
  SliderPrimitive.Root.Props<number>,
  "value" | "defaultValue" | "onValueChange" | "onChange"
> & { value: number; onChange: (value: number) => void }) {
  return (
    <SliderPrimitive.Root<number>
      data-slot="slider"
      value={value}
      onValueChange={(next) => onChange(next)}
      className={cn("w-full", className)}
      {...props}
    >
      <SliderPrimitive.Control className="flex h-11 w-full touch-none items-center select-none">
        <SliderPrimitive.Track className="h-1.5 w-full rounded-full bg-input">
          <SliderPrimitive.Indicator className="rounded-full bg-primary" />
          <SliderPrimitive.Thumb
            aria-label={label}
            className="size-6 rounded-full border-2 border-primary bg-background shadow-sm outline-none after:absolute after:-inset-2.5 has-[:focus-visible]:ring-3 has-[:focus-visible]:ring-ring/40"
          />
        </SliderPrimitive.Track>
      </SliderPrimitive.Control>
    </SliderPrimitive.Root>
  );
}

export { Slider };
