import { useId } from "react";

import { Button } from "@/components/ui/button";
import { Choice, ChoiceGroup } from "@/components/ui/choice-group";
import { DateRangeCalendar } from "@/components/ui/date-range-calendar";
import { Field, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { SelectOptions } from "@/components/ui/select";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
} from "@/components/ui/sheet";
import { Switch } from "@/components/ui/switch";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type { OfferFiltersBehavior } from "../useOfferFilters";

/** La feuille « Filtrer » : pays, ville, période de parution, à distance. */
export function FiltersSheet({ filters }: { filters: OfferFiltersBehavior }) {
  const { formatMessage } = useI18n();
  const id = useId();
  const { sheet } = filters;

  return (
    <Sheet open={sheet.isOpen} onOpenChange={sheet.setOpen}>
      <SheetContent
        side="bottom"
        className="mx-auto max-h-[92dvh] max-w-lg rounded-t-3xl"
      >
        <SheetHeader className="p-4 pr-14 pb-2">
          <SheetTitle>
            {formatMessage({ id: "myOffers.filters.title" })}
          </SheetTitle>
          <SheetDescription>
            {formatMessage({ id: "myOffers.filters.hint" })}
          </SheetDescription>
        </SheetHeader>

        <div className="flex min-h-0 flex-col gap-4 overflow-y-auto px-4 pt-1 pb-3">
          {sheet.countries.length > 0 && (
            <Field>
              <FieldLabel htmlFor={`${id}-country`}>
                {formatMessage({ id: "myOffers.filters.country" })}
              </FieldLabel>
              <SelectOptions
                id={`${id}-country`}
                value={sheet.country}
                onChange={sheet.chooseCountry}
                options={[
                  {
                    value: "",
                    label: formatMessage({ id: "myOffers.filters.anyCountry" }),
                  },
                  ...sheet.countries.map(({ code, name }) => ({
                    value: code,
                    label: name,
                  })),
                ]}
              />
            </Field>
          )}
          <Field>
            <FieldLabel htmlFor={`${id}-city`}>
              {formatMessage({ id: "myOffers.filters.city" })}
            </FieldLabel>
            <Input
              id={`${id}-city`}
              value={sheet.city}
              maxLength={80}
              placeholder={formatMessage({
                id: "myOffers.filters.cityPlaceholder",
              })}
              onChange={(event) => sheet.writeCity(event.target.value)}
            />
          </Field>

          <div className="flex min-h-11 items-center justify-between gap-3">
            <label htmlFor={`${id}-remote`} className="text-sm font-medium">
              {formatMessage({ id: "myOffers.filters.remote" })}
            </label>
            <Switch
              id={`${id}-remote`}
              checked={sheet.isRemote}
              onCheckedChange={sheet.setRemote}
            />
          </div>

          <div className="flex flex-col gap-2">
            <p id={`${id}-period`} className="text-sm font-medium">
              {formatMessage({ id: "myOffers.filters.period" })}
            </p>
            <ChoiceGroup
              aria-labelledby={`${id}-period`}
              value={sheet.period}
              onChange={sheet.choosePeriod}
              className="flex flex-wrap gap-2"
            >
              {sheet.periods.map(({ period, label }) => (
                <Choice
                  key={period}
                  value={period}
                  className="min-h-11 rounded-full border-[1.5px] border-input px-4 text-sm font-semibold outline-none focus-visible:ring-3 focus-visible:ring-ring/40 data-pressed:border-primary data-pressed:bg-secondary"
                >
                  {label}
                </Choice>
              ))}
            </ChoiceGroup>
            {sheet.period !== "any" && (
              <p className="text-sm leading-relaxed text-muted-foreground">
                {formatMessage({ id: "myOffers.filters.undated" })}
              </p>
            )}
            {sheet.period === "custom" && (
              <>
                <p
                  aria-live="polite"
                  className="text-sm font-semibold first-letter:uppercase"
                >
                  {sheet.datesText}
                </p>
                <DateRangeCalendar
                  value={sheet.dates}
                  onChange={sheet.chooseDates}
                  min={sheet.bounds.min}
                  max={sheet.bounds.max}
                />
              </>
            )}
          </div>
        </div>

        <div className="flex shrink-0 gap-2 border-t px-4 pt-2 pb-[calc(0.75rem+env(safe-area-inset-bottom))]">
          {sheet.canClear && (
            <Button size="lg" variant="outline" onClick={sheet.clear}>
              {formatMessage({ id: "myOffers.filters.clear" })}
            </Button>
          )}
          <Button
            size="lg"
            className="flex-1"
            onClick={() => sheet.setOpen(false)}
          >
            {formatMessage({
              id: "myOffers.filters.show",
              values: { count: sheet.resultCount },
            })}
          </Button>
        </div>
      </SheetContent>
    </Sheet>
  );
}
