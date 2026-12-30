import { EyeIcon } from "lucide-react";

import { PageLoader } from "@/components/feedback/Loaders";
import { Button } from "@/components/ui/button";
import { QueryError } from "@/components/ui/query-error";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { ProjectsPanel } from "../projects/ProjectsPanel";
import { ProjectWindow } from "../projects/ProjectWindow";
import { JourneyScreen } from "./JourneyScreen";
import { SiteStep } from "./SiteStep";
import { StyleStep } from "./StyleStep";
import {
  usePortfolioJourney,
  type PortfolioJourneyBehavior,
} from "./usePortfolioJourney";

/** UC-116 : créer son portfolio pas à pas. */
export function PortfolioJourneyView() {
  const journey = usePortfolioJourney();
  const { formatMessage } = useI18n();
  const { mine } = journey;

  if (mine.isLoading || mine.isError || !mine.portfolio)
    return (
      <JourneyScreen journey={journey}>
        {mine.isLoading ? (
          <PageLoader label={formatMessage({ id: "loading.portfolio" })} />
        ) : (
          <QueryError
            error={mine.error}
            onRetry={mine.retry}
            isRetrying={mine.isFetching}
          />
        )}
      </JourneyScreen>
    );

  if (journey.step === "style") return <StyleStep journey={journey} />;
  if (journey.step === "site") return <SiteStep journey={journey} />;
  return <ProjectsStep journey={journey} />;
}

function ProjectsStep({ journey }: { journey: PortfolioJourneyBehavior }) {
  const { formatMessage } = useI18n();
  const count = journey.projects.projects.length;
  const next = () => journey.goTo("site");

  return (
    <JourneyScreen
      journey={journey}
      actions={
        count > 0 ? (
          <Button
            type="button"
            size="lg"
            className="w-full md:w-80"
            onClick={next}
          >
            <EyeIcon aria-hidden="true" />
            {formatMessage({ id: "portfolio.page.view" })}
          </Button>
        ) : (
          <Button
            type="button"
            size="lg"
            variant="ghost"
            className="w-full md:w-80"
            onClick={next}
          >
            {formatMessage({ id: "portfolio.journey.skip" })}
          </Button>
        )
      }
    >
      <h2 className="font-heading text-xl font-semibold text-balance">
        {formatMessage({
          id: "portfolio.journey.projectsTitle",
          values: { count },
        })}
      </h2>
      <ProjectsPanel projects={journey.projects} />
      <ProjectWindow projects={journey.projects} />
    </JourneyScreen>
  );
}
