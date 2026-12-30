import { Choice, ChoiceGroup } from "@/components/ui/choice-group";
import { Button } from "@/components/ui/button";
import { DateRangeCalendar } from "@/components/ui/date-range-calendar";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type { SearchPeriodBehavior } from "../useSearchPeriod";

/** Quatre raccourcis, le calendrier pour des dates précises, et le bouton. */
export function PeriodPicker({ period }: { period: SearchPeriodBehavior }) {
  const { formatMessage, formatDate } = useI18n();
  const day = (value: string | null) =>
    value
      ? formatDate(value, {
          day: "numeric",
          month: "short",
          year: "numeric",
          timeZone: "UTC",
        })
      : "";

  return (
    <>
      <ChoiceGroup
        aria-label={formatMessage({ id: "jobSearches.period.title" })}
        value={period.kind}
        onChange={period.selectKind}
        className="grid shrink-0 grid-cols-2 gap-2"
      >
        {period.choices.map((choice) => (
          <Choice
            key={choice.kind}
            value={choice.kind}
            className="flex min-h-14 flex-col justify-center rounded-xl border-[1.5px] border-input px-3 py-1.5 text-left outline-none focus-visible:ring-3 focus-visible:ring-ring/40 data-pressed:border-primary data-pressed:bg-secondary"
          >
            <span className="text-sm leading-tight font-semibold">
              {choice.name}
            </span>
            <span className="text-xs text-muted-foreground">{choice.hint}</span>
          </Choice>
        ))}
      </ChoiceGroup>

      {period.kind === "custom" && (
        <>
          <dl className="grid shrink-0 grid-cols-2 gap-2">
            {[
              ["jobSearches.period.start", period.from] as const,
              ["jobSearches.period.end", period.to] as const,
            ].map(([id, value]) => (
              <div
                key={id}
                className="min-h-13 rounded-xl bg-muted px-3 py-1.5"
              >
                <dt className="text-xs text-muted-foreground">
                  {formatMessage({ id })}
                </dt>
                <dd className="text-sm font-semibold">{day(value)}</dd>
              </div>
            ))}
          </dl>
          <DateRangeCalendar
            value={period.selection}
            onChange={period.select}
            min={period.bounds.min}
            max={period.bounds.max}
          />
        </>
      )}

      <p className="text-center text-xs text-muted-foreground">
        {formatMessage({ id: "jobSearches.period.limit" })}
      </p>
      {/* Toujours sous le pouce, même quand le calendrier défile. */}
      <div className="sticky -bottom-3 -mb-3 shrink-0 bg-popover pt-1 pb-3">
        <Button
          size="lg"
          className="w-full"
          disabled={!period.canConfirm}
          onClick={period.confirm}
        >
          {period.confirmLabel}
        </Button>
      </div>
    </>
  );
}
