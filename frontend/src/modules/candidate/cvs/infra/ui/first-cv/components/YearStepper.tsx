import { MinusIcon, PlusIcon } from "lucide-react";
import { useId } from "react";

import { Button } from "@/components/ui/button";
import { Label } from "@/components/ui/label";
import {
  NativeSelect,
  NativeSelectOption,
} from "@/components/ui/native-select";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { FIRST_YEAR } from "../../../../models/firstCvFlow";

/** Une année : un cran avec moins et plus, ou la liste pour aller loin. Pas de calendrier. */
export function YearStepper({
  label,
  year,
  firstYear = FIRST_YEAR,
  lastYear,
  onChange,
}: {
  label: string;
  year: number;
  firstYear?: number;
  lastYear: number;
  onChange: (year: number) => void;
}) {
  const { formatMessage } = useI18n();
  const id = useId();
  const years = Array.from(
    { length: lastYear - firstYear + 1 },
    (_, index) => lastYear - index,
  );

  return (
    <div className="surface flex items-end gap-2 p-3">
      <Button
        type="button"
        variant="secondary"
        size="icon"
        className="size-12"
        disabled={year <= firstYear}
        aria-label={formatMessage({
          id: "firstCv.year.before",
          values: { label },
        })}
        onClick={() => onChange(year - 1)}
      >
        <MinusIcon aria-hidden="true" />
      </Button>
      <div className="flex min-w-0 flex-1 flex-col gap-1.5">
        <Label htmlFor={id} className="justify-center">
          {label}
        </Label>
        <NativeSelect
          id={id}
          value={year}
          className="text-center text-lg font-semibold tabular-nums"
          onChange={(event) => onChange(Number(event.target.value))}
        >
          {years.map((option) => (
            <NativeSelectOption key={option} value={option}>
              {option}
            </NativeSelectOption>
          ))}
        </NativeSelect>
      </div>
      <Button
        type="button"
        variant="secondary"
        size="icon"
        className="size-12"
        disabled={year >= lastYear}
        aria-label={formatMessage({
          id: "firstCv.year.after",
          values: { label },
        })}
        onClick={() => onChange(year + 1)}
      >
        <PlusIcon aria-hidden="true" />
      </Button>
    </div>
  );
}
