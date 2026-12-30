import { CheckIcon, CopyIcon, GlobeIcon, PlusIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { ActionError } from "@/components/feedback/ActionError";
import { Button, buttonVariants } from "@/components/ui/button";
import { Modal } from "@/components/ui/modal";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import { AddressPanel } from "../address/AddressPanel";
import { DrawnCheck } from "../components/DrawnCheck";
import { LivePreview } from "../components/LivePreview";
import { JourneyScreen } from "./JourneyScreen";
import type { PortfolioJourneyBehavior } from "./usePortfolioJourney";

type Props = { journey: PortfolioJourneyBehavior };

/** UC-116 R6 : le portfolio en entier, son adresse, la mise en ligne. */
export function SiteStep({ journey }: Props) {
  const { formatMessage } = useI18n();
  const preview = journey.mine.preview();

  return (
    <JourneyScreen journey={journey} actions={<PublishBar journey={journey} />}>
      {preview ? (
        <LivePreview
          site={preview.site}
          label={formatMessage({ id: "portfolio.preview.label" })}
          autoScroll
          className="h-[calc(100dvh-22rem)] min-h-72 rounded-2xl border shadow-sm md:h-[calc(100dvh-17rem)]"
        />
      ) : (
        <div className="surface p-4 text-center">
          {formatMessage({ id: "portfolio.needCv" })}
        </div>
      )}
      <Modal
        open={journey.isAddressOpen}
        onClose={journey.closeAddress}
        title={formatMessage({ id: "portfolio.page.address" })}
      >
        <AddressPanel
          address={journey.address}
          onSaved={journey.closeAddress}
        />
      </Modal>
    </JourneyScreen>
  );
}

function PublishBar({ journey }: Props) {
  const { formatMessage } = useI18n();
  const { address, mine } = journey;
  const hasProjects = journey.projects.projects.length > 0;
  const action = "w-full md:w-80";

  if (mine.needsCv)
    return (
      <Link
        to={candidatePaths.globalCv}
        className={cn(buttonVariants({ size: "lg" }), action)}
      >
        {formatMessage({ id: "portfolio.needCvAction" })}
      </Link>
    );

  if (address.isOnline && address.phase === "idle")
    return (
      <div className="flex w-full flex-col gap-2 md:items-end">
        <p role="status" className="w-full md:text-right">
          <span className="flex items-center gap-1 font-semibold md:justify-end">
            <CheckIcon className="size-5 text-success" aria-hidden="true" />
            {formatMessage({ id: "portfolio.journey.online" })}
          </span>
          <span className="text-sm wrap-anywhere text-muted-foreground select-all">
            {address.shownUrl}
          </span>
        </p>
        <div className="flex w-full gap-2 md:w-auto">
          <Button
            type="button"
            size="lg"
            variant="outline"
            className="flex-1"
            onClick={address.copy}
          >
            <CopyIcon aria-hidden="true" />
            {formatMessage({ id: "portfolio.address.copy" })}
          </Button>
          <Link
            to={candidatePaths.home}
            className={buttonVariants({ size: "lg", className: "flex-1" })}
          >
            {formatMessage({ id: "portfolio.journey.finish" })}
          </Link>
        </div>
      </div>
    );

  return (
    <div className="flex w-full flex-col gap-2 md:items-end">
      <div className="w-full md:text-right">
        <p className="font-semibold">
          {formatMessage({ id: "portfolio.journey.here" })}
        </p>
        {hasProjects ? (
          <>
            <p className="flex flex-wrap items-center gap-x-2 text-sm md:justify-end">
              <span className="wrap-anywhere text-muted-foreground">
                {address.shownUrl}
              </span>
              <Button
                type="button"
                variant="link"
                className="px-1"
                onClick={journey.openAddress}
              >
                {formatMessage({ id: "portfolio.journey.change" })}
              </Button>
            </p>
            <p className="text-xs text-muted-foreground">
              {formatMessage({ id: "portfolio.address.always" })}
            </p>
            {address.status.kind === "taken" && (
              <p role="alert" className="text-sm text-destructive">
                {formatMessage({ id: "portfolio.address.taken" })}
              </p>
            )}
          </>
        ) : (
          <p className="text-sm text-muted-foreground">
            {formatMessage({ id: "portfolio.journey.needProject" })}
          </p>
        )}
      </div>
      <ActionError
        message={!journey.isAddressOpen && address.errorMessage}
        onRetry={address.retry && (() => void address.retry?.())}
      />
      {!hasProjects ? (
        <Button
          type="button"
          size="lg"
          className={action}
          onClick={() => journey.goTo("projects")}
        >
          <PlusIcon aria-hidden="true" />
          {formatMessage({ id: "portfolio.projects.add" })}
        </Button>
      ) : address.phase === "done" ? (
        <Button type="button" size="lg" className={action} disabled>
          <DrawnCheck />
          {formatMessage({ id: "portfolio.publish.done" })}
        </Button>
      ) : (
        <Button
          type="button"
          size="lg"
          className={action}
          disabled={!address.canPublish && address.status.kind !== "checking"}
          pendingLabel={
            address.phase === "sending"
              ? formatMessage({ id: "loading.publish" })
              : address.status.kind === "checking" &&
                formatMessage({ id: "loading.addressCheck" })
          }
          onClick={address.publish}
        >
          <GlobeIcon aria-hidden="true" />
          {formatMessage({ id: "portfolio.publish.submit" })}
        </Button>
      )}
    </div>
  );
}
