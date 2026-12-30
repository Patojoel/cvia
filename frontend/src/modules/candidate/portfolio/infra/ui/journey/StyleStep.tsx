import { CheckIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { ActionError } from "@/components/feedback/ActionError";
import { Button, buttonVariants } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import { LivePreview } from "../components/LivePreview";
import { TemplatePicker } from "../style/StylePickers";
import { useStyle } from "../style/useStyle";
import { JourneyScreen } from "./JourneyScreen";
import type { PortfolioJourneyBehavior } from "./usePortfolioJourney";

export function StyleStep({ journey }: { journey: PortfolioJourneyBehavior }) {
  const { formatMessage } = useI18n();
  const style = useStyle(journey.mine, () => journey.goTo("projects"));

  return (
    <JourneyScreen
      journey={journey}
      actions={
        <div className="flex w-full flex-col gap-1 md:w-80">
          <ActionError message={style.errorMessage} onRetry={style.retry} />
          <Button
            type="button"
            size="lg"
            className="w-full"
            pendingLabel={
              style.isSaving && formatMessage({ id: "loading.save" })
            }
            onClick={() => style.save("journey")}
          >
            <CheckIcon aria-hidden="true" />
            {formatMessage({
              id: "portfolio.style.take",
              values: { name: style.templateName },
            })}
          </Button>
        </div>
      }
    >
      <div className="flex flex-col gap-3 lg:grid lg:grid-cols-[24rem_minmax(0,1fr)] lg:grid-rows-[auto_1fr] lg:gap-x-6">
        <div className="lg:col-start-1">
          <h2 className="font-heading text-xl font-semibold text-balance">
            {formatMessage({ id: "portfolio.style.question" })}
          </h2>
          {style.preview?.isExample && (
            <p className="text-sm text-muted-foreground">
              {formatMessage({ id: "portfolio.style.examples" })}
            </p>
          )}
        </div>
        <div className="min-w-0 lg:col-start-2 lg:row-span-2 lg:row-start-1">
          {style.preview ? (
            <LivePreview
              site={style.preview.site}
              label={formatMessage({ id: "portfolio.preview.label" })}
              autoScroll
              className="h-[min(42dvh,30rem)] min-h-64 rounded-2xl border shadow-sm lg:h-[calc(100dvh-16rem)]"
            />
          ) : (
            <div className="surface flex flex-col items-center gap-3 p-4 text-center">
              <p>{formatMessage({ id: "portfolio.needCv" })}</p>
              <Link
                to={candidatePaths.globalCv}
                className={buttonVariants({ variant: "outline", size: "lg" })}
              >
                {formatMessage({ id: "portfolio.needCvAction" })}
              </Link>
            </div>
          )}
        </div>
        <div className="min-w-0 lg:col-start-1">
          <TemplatePicker style={style} />
        </div>
      </div>
    </JourneyScreen>
  );
}
