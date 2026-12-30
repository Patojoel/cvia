import { CheckIcon, PencilLineIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { PaperLoader } from "@/components/feedback/Loaders";
import { Button, buttonVariants } from "@/components/ui/button";
import { QueryError } from "@/components/ui/query-error";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { CvPaper } from "@/modules/candidate/documents/infra/ui/components/CvPaper";

import type { ApplyFlowBehavior } from "../useApplyFlow";
import { ApplyScreen, quietAction, StepLayout } from "./ApplyScreen";
import { useCvStep } from "./useCvStep";

export function CvStepView({ flow }: { flow: ApplyFlowBehavior }) {
  const { formatMessage } = useI18n();
  const cv = useCvStep(flow);
  return (
    <ApplyScreen
      header={flow.header}
      actions={
        <>
          <Button
            size="lg"
            className="w-full"
            disabled={!cv.canConfirm}
            onClick={cv.confirm}
          >
            <CheckIcon aria-hidden="true" />
            {formatMessage({ id: "applications.apply.cv.confirm" })}
          </Button>
          <Link
            to={cv.correctHref}
            onClick={cv.leave}
            className={buttonVariants({
              variant: "ghost",
              className: quietAction,
            })}
          >
            <PencilLineIcon aria-hidden="true" />
            {formatMessage({ id: "applications.apply.cv.correct" })}
          </Link>
        </>
      }
    >
      <StepLayout
        title={formatMessage({ id: "applications.apply.cv.title" })}
        hint={formatMessage({
          id: cv.isTailored
            ? "applications.apply.cv.tailored"
            : "applications.apply.cv.global",
        })}
      >
        {cv.view === "error" ? (
          <QueryError
            error={cv.error}
            onRetry={cv.retry}
            isRetrying={cv.isRetrying}
          />
        ) : cv.view === "preview" && cv.paper ? (
          <CvPaper
            {...cv.paper}
            fullLength
            label={formatMessage({ id: "applications.apply.cv.preview" })}
          />
        ) : (
          <PaperLoader />
        )}
      </StepLayout>
    </ApplyScreen>
  );
}
