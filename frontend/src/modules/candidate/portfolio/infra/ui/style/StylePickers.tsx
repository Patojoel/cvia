import type { CSSProperties, ReactNode } from "react";

import { Choice, ChoiceGroup } from "@/components/ui/choice-group";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import type {
  SiteColors,
  SiteTemplate,
} from "@/modules/public/portfolio-site/models/siteStyle";
import { cn } from "@/shared/lib/utils";

import type { StyleBehavior } from "./useStyle";

const block = "block rounded-[3px]";
const ink = cn(block, "bg-(--ink)");
const field = cn(block, "bg-(--field)");
const tint = cn(block, "bg-(--tint)");
const accent = cn(block, "bg-(--accent-site)");

/** La miniature d'un modèle, dessinée avec ses couleurs. */
const DRAWINGS: Record<SiteTemplate, ReactNode> = {
  kiosque: (
    <span className="flex h-full flex-col gap-1 bg-(--field) p-2">
      <span className="h-4 w-4/5 rounded-[3px] bg-(--on-field)" />
      <span className="h-4 w-1/2 rounded-[3px] bg-(--on-field)" />
      <span className={cn(ink, "-mx-2 mt-auto -mb-2 h-2.5 rounded-none")} />
    </span>
  ),
  mosaique: (
    <span className="grid h-full grid-cols-[2fr_1fr_1fr] grid-rows-2 gap-1 p-2">
      <span className={cn(tint, "row-span-2 rounded-md")} />
      <span className={cn(accent, "rounded-md")} />
      <span className={cn(field, "rounded-md")} />
      <span className={cn(tint, "col-span-2 rounded-md")} />
    </span>
  ),
  defile: (
    <span className="flex h-full flex-col gap-2 p-2">
      <span className={cn(ink, "h-2 w-3/5")} />
      <span className="flex w-[150%] flex-1 gap-1">
        <span className={cn(field, "flex-1")} />
        <span className={cn(tint, "flex-[0.6]")} />
        <span className={cn(field, "flex-1")} />
      </span>
    </span>
  ),
  sommaire: (
    <span className="flex h-full flex-col gap-2.5 p-2">
      <span className={cn(ink, "h-3 w-3/4")} />
      <span className="h-0.5 bg-(--accent-site)" />
      <span className="h-0.5 bg-(--ink) opacity-40" />
      <span className="h-0.5 bg-(--ink) opacity-40" />
    </span>
  ),
  studio: (
    <span className="flex h-full flex-col gap-2 p-2">
      <span className={cn(ink, "h-2.5 w-4/5")} />
      <span className={cn(accent, "mx-1.5 flex-1 rounded-md")} />
    </span>
  ),
  fil: (
    <span className="grid h-full grid-cols-[2fr_3fr] gap-2 p-2">
      <span className={cn(ink, "h-3")} />
      <span className="grid gap-1">
        <span className={field} />
        <span className={tint} />
        <span className={tint} />
      </span>
    </span>
  ),
};

const variables = (colors: SiteColors) =>
  ({
    background: colors.background,
    "--ink": colors.ink,
    "--field": colors.field,
    "--on-field": colors.onField,
    "--accent-site": colors.accent,
    "--tint": colors.tint,
  }) as CSSProperties;

export function TemplatePicker({ style }: { style: StyleBehavior }) {
  const { formatMessage } = useI18n();
  return (
    <ChoiceGroup
      aria-label={formatMessage({ id: "portfolio.style.templates" })}
      value={
        style.templates.find(({ isSelected }) => isSelected)?.value ?? null
      }
      onChange={style.pickTemplate}
      className="flex gap-2.5 overflow-x-auto p-1 md:grid md:grid-cols-2 md:gap-3 md:overflow-visible lg:grid-cols-3"
    >
      {style.templates.map((template) => (
        <Choice
          key={template.value}
          value={template.value}
          className="flex w-28 shrink-0 flex-col items-stretch rounded-2xl bg-card p-1.5 text-left ring-1 ring-border outline-none focus-visible:ring-3 focus-visible:ring-ring data-pressed:ring-3 data-pressed:ring-primary md:w-auto"
        >
          <span
            aria-hidden="true"
            className="block h-19 overflow-hidden rounded-xl"
            style={variables(template.colors)}
          >
            {DRAWINGS[template.value]}
          </span>
          <span className="px-1 pt-1.5 text-sm font-semibold">
            {template.name}
          </span>
          <span className="px-1 pb-1 text-xs text-muted-foreground">
            {template.jobs}
          </span>
        </Choice>
      ))}
    </ChoiceGroup>
  );
}

export function PalettePicker({ style }: { style: StyleBehavior }) {
  const { formatMessage } = useI18n();
  return (
    <ChoiceGroup
      aria-label={formatMessage({ id: "portfolio.style.palettes" })}
      value={style.palettes.find(({ isSelected }) => isSelected)?.value ?? null}
      onChange={style.pickPalette}
      className="flex flex-wrap gap-2"
    >
      {style.palettes.map(({ value, name, colors }) => (
        <Choice
          key={value}
          value={value}
          className="flex min-h-11 items-center gap-2 rounded-full bg-card py-1 pr-4 pl-1.5 text-sm ring-1 ring-border outline-none focus-visible:ring-3 focus-visible:ring-ring data-pressed:font-semibold data-pressed:ring-3 data-pressed:ring-primary"
        >
          <span
            aria-hidden="true"
            className="h-7 w-11 rounded-full ring-1 ring-black/15 ring-inset"
            style={{
              background: `linear-gradient(90deg, ${colors.background} 33%, ${colors.field} 33% 66%, ${colors.accent === colors.field ? colors.ink : colors.accent} 66%)`,
            }}
          />
          {name}
        </Choice>
      ))}
    </ChoiceGroup>
  );
}
