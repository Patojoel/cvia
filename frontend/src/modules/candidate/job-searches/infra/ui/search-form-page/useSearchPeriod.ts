import { useState } from "react";

import { useI18n } from "@/lib/i18n/hooks/useI18n";
import {
  addDays,
  closedRange,
  type DaySelection,
} from "@/shared/utils/calendar";

import {
  boundsFor,
  DEFAULT_PERIOD,
  longestPeriod,
  PERIOD_KINDS,
  periodDates,
  type SearchPeriod,
} from "../../../models/SearchPeriod";
import { usePeriodLabel } from "../components/usePeriodLabel";

/** UC-112 R6 : la période choisie, et le brouillon de sa feuille. */
export function useSearchPeriod(today: string) {
  // 1. Outils
  const { formatMessage } = useI18n();
  const label = usePeriodLabel();

  // 3. État local
  const [period, setPeriod] = useState<SearchPeriod>(DEFAULT_PERIOD);
  const [isOpen, setOpen] = useState(false);
  const [kind, setKind] = useState<SearchPeriod["kind"]>(period.kind);
  const [selection, setSelection] = useState<DaySelection | null>(null);

  // 5. Dérivées
  const bounds = boundsFor(today);
  const range = selection && closedRange(selection);
  const name = (wanted: SearchPeriod["kind"]) =>
    formatMessage({ id: `jobSearches.period.${wanted}` });
  const custom = (from: string, to: string) => {
    const { isOneDay, text } = label(from, to);
    return formatMessage({
      id: isOneDay ? "jobSearches.period.on" : "jobSearches.period.from",
      values: { dates: text },
    });
  };
  const hint = (wanted: SearchPeriod["kind"]) => {
    if (wanted === "custom")
      return formatMessage({ id: "jobSearches.period.customHint" });
    const start = { today: 0, week: 6, month: 29 }[wanted];
    return label(addDays(today, -start), today, "short").text;
  };
  const draft: SearchPeriod | null =
    kind !== "custom"
      ? { kind }
      : range
        ? { kind, from: range.from, to: range.to }
        : null;

  // 7. Contrat
  return {
    value:
      period.kind === "custom"
        ? custom(period.from, period.to)
        : name(period.kind),
    dates: periodDates(period, today),
    isOpen,
    setOpen: (open: boolean) => {
      if (open) {
        setKind(period.kind);
        setSelection(
          period.kind === "custom"
            ? { from: period.from, to: period.to }
            : null,
        );
      }
      setOpen(open);
    },
    kind,
    choices: PERIOD_KINDS.map((wanted) => ({
      kind: wanted,
      name: name(wanted),
      hint: hint(wanted),
    })),
    selectKind: setKind,
    bounds,
    selection,
    select: setSelection,
    from: range?.from ?? null,
    to: range?.to ?? null,
    confirmLabel: !draft
      ? formatMessage({ id: "jobSearches.period.pickDay" })
      : draft.kind === "custom"
        ? custom(draft.from, draft.to)
        : name(draft.kind),
    canConfirm: draft !== null,
    /** UC-121 R4 : rien sur 30 jours, on remonte aussi loin que possible. */
    widen: () => setPeriod(longestPeriod(today)),
    confirm: () => {
      if (!draft) return;
      setPeriod(draft);
      setOpen(false);
    },
  };
}

export type SearchPeriodBehavior = ReturnType<typeof useSearchPeriod>;
