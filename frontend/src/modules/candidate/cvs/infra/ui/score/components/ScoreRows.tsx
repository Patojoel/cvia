import { Pill, type PillTone } from "@/components/ui/pill";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import {
  yearsAndMonths,
  type DemandMark,
  type ScoreRow,
} from "../../../../models/scores";

const TONES: Record<DemandMark, PillTone> = {
  proven: "success",
  reworded: "warning",
  listed: "warning",
  partial: "warning",
  absent: "danger",
};

export function MarkPill({ mark }: { mark: DemandMark }) {
  const { formatMessage } = useI18n();
  return (
    <Pill tone={TONES[mark]}>
      {formatMessage({ id: `score.mark.${mark}` })}
    </Pill>
  );
}

/** Chaque demande avec la ligne du CV qui la prouve. */
export function ScoreRows({
  rows,
  isBlocker = false,
}: {
  rows: readonly ScoreRow[];
  /** « Ce qui bloque encore » : on dit quoi ajouter. */
  isBlocker?: boolean;
}) {
  return (
    <ul className="divide-y">
      {rows.map((row) => (
        <Row key={row.key} row={row} isBlocker={isBlocker} />
      ))}
    </ul>
  );
}

function Row({ row, isBlocker }: { row: ScoreRow; isBlocker: boolean }) {
  const { formatMessage } = useI18n();
  const quote = (text: string) =>
    formatMessage({ id: "score.row.quote", values: { text } });

  let title: string;
  let detail = "";
  if (row.kind === "demand") {
    const { demand, mark } = row;
    title = demand.label;
    if (mark === "listed")
      detail = formatMessage({
        id: isBlocker
          ? "score.row.addExample"
          : demand.foundIn === "summary"
            ? "score.row.listedSummary"
            : "score.row.listedSkills",
      });
    else if (mark !== "absent" && demand.proof) detail = quote(demand.proof);
  } else if (row.kind === "experience") {
    title = formatMessage({
      id: "score.row.experience",
      values: { years: row.askedYears },
    });
    detail =
      row.months === 0
        ? formatMessage({ id: "score.row.noExperience" })
        : formatMessage({
            id: "score.row.youHave",
            values: {
              duration: formatMessage({
                id: "score.row.duration",
                values: yearsAndMonths(row.months),
              }),
            },
          });
  } else {
    const level = formatMessage({
      id: row.askedLevel === 0 ? "score.row.bac" : "score.row.bacPlus",
      values: { years: row.askedLevel },
    });
    title = formatMessage({
      id: "score.row.diploma",
      values: {
        level: row.askedField ? `${level}, ${row.askedField}` : level,
      },
    });
    detail = row.proof
      ? quote(row.proof)
      : formatMessage({ id: "score.row.noDiploma" });
  }

  return (
    <li className="flex items-center justify-between gap-3 py-2.5">
      <span className="flex min-w-0 flex-col">
        <span className="text-[0.9375rem] leading-tight font-semibold break-words">
          {title}
        </span>
        {detail && (
          <span className="text-[0.8125rem] break-words text-muted-foreground">
            {detail}
          </span>
        )}
      </span>
      <MarkPill mark={row.mark} />
    </li>
  );
}
