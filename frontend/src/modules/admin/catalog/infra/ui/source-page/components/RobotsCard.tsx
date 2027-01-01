import { BotIcon } from "lucide-react";

import { Button } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { WriteError } from "../../../../../components/WriteError";
import type { SourceCardProps } from "../useSourcePage";
import { ControlCard } from "./ControlCard";

/** R6 et R7 : ce que robots.txt permet, lu par le service. */
export function RobotsCard({ page, source }: SourceCardProps) {
  const { formatMessage, formatDate } = useI18n();
  const { robots } = source;
  const verdict = robots?.verdict;

  return (
    <ControlCard
      state={
        verdict === "allowed"
          ? "done"
          : verdict === "forbidden"
            ? "refused"
            : "todo"
      }
      title={formatMessage({ id: "admin.source.robots" })}
    >
      <p className="text-sm" aria-live="polite">
        {formatMessage({ id: `admin.source.robots.${verdict ?? "none"}` })}
        {robots?.delaySeconds
          ? ` ${formatMessage({
              id: "admin.source.robots.delay",
              values: { seconds: robots.delaySeconds },
            })}`
          : ""}
      </p>
      {robots && (
        <p className="text-xs text-muted-foreground">
          {formatMessage({
            id: "admin.source.robots.on",
            values: {
              date: formatDate(robots.checkedAt, {
                dateStyle: "medium",
                timeStyle: "short",
              }),
            },
          })}
        </p>
      )}
      <WriteError error={page.robotsError} onRetry={page.checkRobots} />
      <Button
        variant="outline"
        disabled={!source.access.listUrl}
        pendingLabel={
          page.isCheckingRobots && formatMessage({ id: "admin.loading.robots" })
        }
        onClick={page.checkRobots}
      >
        <BotIcon aria-hidden="true" />
        {formatMessage({
          id: robots ? "admin.source.robots.again" : "admin.source.robots.read",
        })}
      </Button>
      {!source.access.listUrl && (
        <p className="text-xs text-muted-foreground">
          {formatMessage({ id: "admin.source.robots.needsUrl" })}
        </p>
      )}
    </ControlCard>
  );
}
