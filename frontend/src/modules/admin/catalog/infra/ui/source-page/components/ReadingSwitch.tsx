import { PowerIcon, PowerOffIcon } from "lucide-react";

import { Button } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { WriteError } from "../../../../../components/WriteError";
import { canActivate } from "../../../../models/SourceTrial";
import type { SourceCardProps } from "../useSourcePage";

/** R11 : activer un site contrôlé et essayé, ou arrêter sa lecture. */
export function ReadingSwitch({ page, source }: SourceCardProps) {
  const { formatMessage } = useI18n();
  if (source.step === "active")
    return (
      <Button size="lg" variant="outline" onClick={() => page.open("stop")}>
        <PowerOffIcon aria-hidden="true" />
        {formatMessage({ id: "admin.source.stop" })}
      </Button>
    );

  const isReady = canActivate(source);
  return (
    <div className="flex flex-col gap-1.5">
      <WriteError error={page.activationError} onRetry={page.activate} />
      <Button
        size="lg"
        disabled={!isReady}
        aria-describedby="activate-help"
        pendingLabel={
          page.isActivating && formatMessage({ id: "admin.loading.save" })
        }
        onClick={page.activate}
      >
        <PowerIcon aria-hidden="true" />
        {formatMessage({ id: "admin.source.activate" })}
      </Button>
      <p
        id="activate-help"
        className="text-center text-xs text-muted-foreground"
      >
        {formatMessage({
          id: isReady
            ? "admin.source.activate.ready"
            : "admin.source.activate.blocked",
        })}
      </p>
    </div>
  );
}
