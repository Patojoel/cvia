import type { ComponentProps } from "react";

import { cn } from "@/shared/lib/utils";

const tones = {
  success: "bg-success/12 text-success",
  warning: "bg-highlight/25 text-warning",
  info: "bg-info/12 text-info",
  danger: "bg-destructive/12 text-destructive",
  neutral: "bg-muted text-foreground/80",
  highlight: "bg-highlight text-highlight-foreground",
} as const;

export type PillTone = keyof typeof tones;

/** Étiquette arrondie : un statut, un score ou un prix, jamais une action. */
export function Pill({
  tone = "neutral",
  className,
  ...props
}: ComponentProps<"span"> & { tone?: PillTone }) {
  return (
    <span
      data-slot="pill"
      className={cn(
        "inline-flex shrink-0 items-center rounded-full px-2.5 py-1 text-[0.8125rem] leading-none font-semibold whitespace-nowrap tabular-nums",
        tones[tone],
        className,
      )}
      {...props}
    />
  );
}

/** Une suite de mots en étiquettes (compétences présentes, absentes…). */
export function PillList({
  items,
  tone,
}: {
  items: readonly string[];
  tone?: PillTone;
}) {
  return (
    <ul className="flex flex-wrap gap-1.5">
      {items.map((item) => (
        <li key={item} className="max-w-full">
          <Pill
            tone={tone}
            className="max-w-full py-1.5 leading-tight whitespace-normal"
          >
            {item}
          </Pill>
        </li>
      ))}
    </ul>
  );
}
