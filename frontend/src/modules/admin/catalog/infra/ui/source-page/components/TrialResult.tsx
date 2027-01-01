import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { useAmounts } from "../../../../../components/useAmounts";
import type { SourceTrial } from "../../../../models/SourceTrial";
import { TrialPostings } from "./TrialPostings";

/** Ce que l'essai a trouvé, lu, laissé de côté, et ce qu'il a coûté. */
export function TrialResult({ trial }: { trial: SourceTrial }) {
  const { formatMessage, formatDate } = useI18n();
  const { usd } = useAmounts();

  return (
    <div className="flex flex-col gap-3 text-sm">
      {trial.problem ? (
        <p>{formatMessage({ id: `admin.source.problem.${trial.problem}` })}</p>
      ) : (
        <p>
          {formatMessage({
            id: "admin.source.trial.count",
            values: { found: trial.linksFound, read: trial.readCount },
          })}
        </p>
      )}
      {trial.postings.length > 0 && <TrialPostings postings={trial.postings} />}
      {trial.refused.length > 0 && (
        <div>
          <p>
            {formatMessage({
              id: "admin.source.trial.refused",
              values: { count: trial.refused.length },
            })}
          </p>
          <ul className="list-disc pl-5">
            {trial.refused.map(({ url, problem }) => (
              <li key={url} className="wrap-anywhere">
                {formatMessage({ id: `admin.source.problem.${problem}` })}
                <span className="block text-xs text-muted-foreground">
                  {url}
                </span>
              </li>
            ))}
          </ul>
        </div>
      )}
      <p className="text-xs text-muted-foreground">
        {formatMessage({
          id: "admin.source.trial.on",
          values: {
            date: formatDate(trial.requestedAt, {
              dateStyle: "medium",
              timeStyle: "short",
            }),
          },
        })}
        {trial.costUsdMicros !== null &&
          ` ${formatMessage({
            id: "admin.source.trial.cost",
            values: { cost: usd(trial.costUsdMicros) },
          })}`}
      </p>
    </div>
  );
}
