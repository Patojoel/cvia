import { ChevronLeftIcon, ChevronRightIcon } from "lucide-react";
import { useId, useState, type KeyboardEvent } from "react";
import { flushSync } from "react-dom";

import { Button } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useLanguage } from "@/lib/i18n/hooks/useLanguage";
import {
  addDays,
  addMonths,
  clampDay,
  closedRange,
  isWithin,
  monthGrid,
  monthOf,
  monthRange,
  monthsInBounds,
  moveFocus,
  pickDay,
  type DayBounds,
  type DaySelection,
} from "@/shared/utils/calendar";
import { cn } from "@/shared/lib/utils";

/** Un lundi, pour nommer les jours de la semaine. */
const A_MONDAY = "2026-01-05";
const asDate = (day: string): Date => new Date(`${day}T00:00:00Z`);

/**
 * Un jour, une période ou un mois entier, entre deux bornes. La semaine
 * commence le lundi en français, le dimanche en anglais.
 */
export function DateRangeCalendar({
  value,
  onChange,
  min,
  max,
}: DayBounds & {
  value: DaySelection | null;
  onChange: (selection: DaySelection) => void;
}) {
  const { formatMessage } = useI18n();
  const { locale } = useLanguage();
  const titleId = useId();
  const bounds = { min, max };
  const firstDay = locale.startsWith("fr") ? 1 : 0;
  const [focused, setFocused] = useState(() =>
    clampDay(value?.from ?? max, bounds),
  );
  const month = monthOf(focused);
  const range = value && closedRange(value);
  const format = (options: Intl.DateTimeFormatOptions) =>
    new Intl.DateTimeFormat(locale, { ...options, timeZone: "UTC" });
  const monthName = (wanted: string) =>
    format({ month: "long" }).format(asDate(`${wanted}-01`));
  const title = format({ month: "long", year: "numeric" }).format(
    asDate(`${month}-01`),
  );
  const fullDay = format({
    weekday: "long",
    day: "numeric",
    month: "long",
    year: "numeric",
  });
  const weekdays = Array.from({ length: 7 }, (_, index) =>
    asDate(addDays(A_MONDAY, index + firstDay - 1)),
  );
  const showMonth = (count: number) =>
    setFocused(clampDay(`${addMonths(month, count)}-01`, bounds));

  const onKeyDown = (event: KeyboardEvent<HTMLTableElement>) => {
    const target = moveFocus(focused, event.key, firstDay, bounds);
    if (target === null) return;
    event.preventDefault();
    // Le jour visé doit exister avant de recevoir le curseur du clavier.
    flushSync(() => setFocused(target));
    event.currentTarget
      .querySelector<HTMLButtonElement>(`[data-day="${target}"]`)
      ?.focus();
  };

  return (
    <div className="flex flex-col gap-2">
      <div className="flex items-center justify-between">
        <Button
          variant="ghost"
          size="icon"
          aria-label={formatMessage({ id: "calendar.previous" })}
          disabled={month <= monthOf(min)}
          onClick={() => showMonth(-1)}
        >
          <ChevronLeftIcon aria-hidden="true" />
        </Button>
        <p
          id={titleId}
          aria-live="polite"
          className="text-base font-semibold first-letter:uppercase"
        >
          {title}
        </p>
        <Button
          variant="ghost"
          size="icon"
          aria-label={formatMessage({ id: "calendar.next" })}
          disabled={month >= monthOf(max)}
          onClick={() => showMonth(1)}
        >
          <ChevronRightIcon aria-hidden="true" />
        </Button>
      </div>

      <table
        role="grid"
        aria-labelledby={titleId}
        aria-multiselectable="true"
        className="w-full table-fixed border-collapse"
        onKeyDown={onKeyDown}
      >
        <thead>
          <tr>
            {weekdays.map((date) => (
              <th
                key={date.getTime()}
                scope="col"
                abbr={format({ weekday: "long" }).format(date)}
                className="pb-1 text-xs font-medium text-muted-foreground"
              >
                {format({ weekday: "short" }).format(date)}
              </th>
            ))}
          </tr>
        </thead>
        <tbody>
          {monthGrid(month, firstDay).map((week, index) => (
            <tr key={index}>
              {week.map((day, column) => {
                if (day === null) return <td key={column} />;
                const isSelected =
                  range !== null &&
                  isWithin(day, { min: range.from, max: range.to });
                const isEnd = day === range?.from || day === range?.to;
                return (
                  <td
                    key={column}
                    role="gridcell"
                    aria-selected={isSelected}
                    className={cn(
                      "p-0 py-px",
                      isSelected && "bg-primary/15",
                      day === range?.from && "rounded-l-full",
                      day === range?.to && "rounded-r-full",
                    )}
                  >
                    <button
                      type="button"
                      data-day={day}
                      tabIndex={day === focused ? 0 : -1}
                      disabled={!isWithin(day, bounds)}
                      aria-label={fullDay.format(asDate(day))}
                      aria-current={day === max ? "date" : undefined}
                      onClick={() => {
                        setFocused(day);
                        onChange(pickDay(value, day));
                      }}
                      className={cn(
                        "h-11 w-full rounded-full text-[0.9375rem] tabular-nums outline-none focus-visible:ring-3 focus-visible:ring-ring/60 disabled:text-muted-foreground/50",
                        isEnd &&
                          "bg-primary font-semibold text-primary-foreground",
                      )}
                    >
                      {Number(day.slice(8))}
                    </button>
                  </td>
                );
              })}
            </tr>
          ))}
        </tbody>
      </table>

      <div className="flex flex-wrap justify-center gap-2">
        {monthsInBounds(bounds).map((wanted) => (
          <Button
            key={wanted}
            type="button"
            variant="secondary"
            onClick={() => {
              const whole = monthRange(wanted, bounds);
              setFocused(whole.from);
              onChange(whole);
            }}
          >
            {formatMessage({
              id: "calendar.wholeMonth",
              values: { month: monthName(wanted) },
            })}
          </Button>
        ))}
      </div>
    </div>
  );
}
