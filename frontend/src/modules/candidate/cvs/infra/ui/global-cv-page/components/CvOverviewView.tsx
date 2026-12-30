import {
  ChevronRightIcon,
  DownloadIcon,
  LayoutTemplateIcon,
  PencilIcon,
  PencilLineIcon,
  Trash2Icon,
  XIcon,
} from "lucide-react";
import { ActionError } from "@/components/feedback/ActionError";
import { PaperLoader } from "@/components/feedback/Loaders";
import {
  AppShellActionBar,
  AppShellHeaderAction,
  AppShellHero,
  headerButtonClassName,
} from "@/components/app-shell";
import { Button } from "@/components/ui/button";
import { ListGroup, listRowClassName } from "@/components/ui/list-group";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
} from "@/components/ui/sheet";
import { Tile, TileGrid } from "@/components/ui/tile-grid";
import { ResumeApplyLink } from "@/modules/candidate/applications/infra/ui/components/ResumeApplyLink";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useCreditPrice } from "@/modules/candidate/credits/infra/ui/credit-price/useCreditPrice";
import { ShareLinkView } from "@/modules/candidate/sharing/infra/ui/share-link/ShareLinkView";
import { CvPaper } from "@/modules/candidate/documents/infra/ui/components/CvPaper";
import { StickyPaper } from "@/modules/candidate/documents/infra/ui/components/StickyPaper";
import { cn } from "@/shared/lib/utils";

import type { GlobalCv } from "../../../../models/GlobalCv";
import { useCvOverview, type CvOverviewBehavior } from "./useCvOverview";
import { PartRow } from "../../score/components/PartRow";
import { ScoreNotice } from "../../score/components/ScoreNotice";
import { ScoreNumber } from "../../score/components/ScoreNumber";
import { TranslateCvView } from "../../translate-cv/TranslateCvView";
import { UpdateTailoredCvsSheetView } from "../../update-tailored-cvs/UpdateTailoredCvsSheetView";

/**
 * E08, UC-095 : le CV global enregistré. La note, ce qui est à reprendre et le
 * détail, puis l'aperçu, les actions en tuiles et une ligne par section.
 */
export function CvOverviewView({ globalCv }: { globalCv: GlobalCv }) {
  const { formatMessage } = useI18n();
  const creditPrice = useCreditPrice();
  const cv = useCvOverview(globalCv);

  return (
    <section className="flex flex-1 flex-col gap-3">
      <AppShellHeaderAction>
        <button
          type="button"
          className={cn(headerButtonClassName, "text-destructive")}
          aria-label={formatMessage({ id: "cvs.overview.delete" })}
          onClick={cv.remove.ask}
        >
          <Trash2Icon aria-hidden="true" />
        </button>
      </AppShellHeaderAction>

      <AppShellHero overlap>
        <ScoreNumber
          value={cv.score.value}
          caption={formatMessage({
            id: "score.cv.caption",
            values: { count: cv.weaknesses.length },
          })}
        />
      </AppShellHero>

      <ResumeApplyLink />

      <div className="grid grid-cols-1 gap-3 md:grid-cols-[minmax(0,1fr)_22rem] md:items-start md:gap-4">
        <StickyPaper
          label={formatMessage({ id: "cvs.overview.previewLabel" })}
          className="max-md:hidden"
        >
          <Paper cv={cv} fullLength />
        </StickyPaper>

        <div className="flex min-w-0 flex-col gap-3">
          <ScoreNotice
            phase={cv.score.phase}
            value={cv.score.value}
            subject="cv"
            retry={cv.score.retry}
            isRetrying={cv.score.isRetrying}
          />
          <ToFix cv={cv} />
          <Detail cv={cv} />

          <section className="surface flex gap-3 p-3">
            <button
              type="button"
              className="w-23 shrink-0 self-start overflow-hidden rounded-lg border md:hidden"
              aria-label={formatMessage({ id: "cvs.overview.openLayout" })}
              onClick={cv.openLayout}
            >
              <Paper cv={cv} />
            </button>
            <div className="flex min-w-0 flex-1 flex-col justify-between gap-2">
              <div className="flex flex-col">
                <h2 className="truncate text-lg font-semibold">
                  {cv.fullName}
                </h2>
                <p className="truncate text-[0.8125rem] text-muted-foreground">
                  {cv.headline}
                </p>
                <p className="text-xs text-muted-foreground">
                  {formatMessage({
                    id: "cvs.overview.savedOn",
                    values: { date: cv.savedOn },
                  })}
                </p>
              </div>
            </div>
          </section>

          <TileGrid>
            <Tile
              icon={PencilIcon}
              tone="blue"
              label={formatMessage({ id: "cvs.overview.tile.edit" })}
              detail={formatMessage({ id: "common.free" })}
              onClick={cv.edit}
            />
            <Tile
              icon={LayoutTemplateIcon}
              tone="pink"
              label={formatMessage({ id: "cvs.overview.tile.layout" })}
              detail={formatMessage({ id: "cvs.overview.tile.layoutHint" })}
              onClick={cv.openLayout}
            />
            <Tile
              icon={PencilLineIcon}
              tone="purple"
              label={formatMessage({ id: "cvs.overview.tile.improve" })}
              detail={
                cv.improve
                  ? creditPrice(cv.improve.credits).label
                  : formatMessage({ id: "cvs.overview.tile.improveEmpty" })
              }
              disabled={!cv.improve}
              onClick={cv.improve?.start}
            />
          </TileGrid>

          <ShareLinkView page={{ kind: "cv", tailoredCvId: null }} />

          <TranslateCvView sourceCvId={null} language={cv.language} />

          <ListGroup title={formatMessage({ id: "cvs.overview.content" })}>
            {cv.rows.map((row) => (
              <li key={row.section} className="not-last:border-b">
                <button
                  type="button"
                  className={listRowClassName}
                  onClick={row.open}
                >
                  <span className="flex min-w-0 flex-1 flex-col">
                    <span className="text-[0.9375rem] font-medium">
                      {formatMessage({ id: `cvs.sections.${row.section}` })}
                    </span>
                    <span className="truncate text-[0.8125rem] text-muted-foreground">
                      {row.detail ||
                        formatMessage({ id: "cvs.overview.nothingYet" })}
                    </span>
                  </span>
                  {row.count > 0 ? (
                    <span className="text-sm font-semibold tabular-nums">
                      {row.count}
                    </span>
                  ) : (
                    <span className="text-sm font-semibold text-primary">
                      {formatMessage({ id: "cvs.overview.add" })}
                    </span>
                  )}
                  <ChevronRightIcon
                    className="size-4.5 shrink-0 text-muted-foreground"
                    aria-hidden="true"
                  />
                </button>
              </li>
            ))}
          </ListGroup>
        </div>
      </div>

      <AppShellActionBar>
        <div className="flex w-full md:w-auto">
          <Button
            type="button"
            size="lg"
            className="flex-1 md:flex-none md:px-8"
            onClick={cv.fix ?? cv.openLayout}
          >
            {cv.fix ? (
              <PencilIcon aria-hidden="true" />
            ) : (
              <DownloadIcon aria-hidden="true" />
            )}
            {formatMessage({
              id: cv.fix ? "score.cv.fixButton" : "documents.actions.download",
            })}
          </Button>
        </div>
      </AppShellActionBar>

      <DeleteSheet remove={cv.remove} />
      <UpdateTailoredCvsSheetView update={cv.updates} />
    </section>
  );
}

/** R12, R13 : chaque ligne faible, pourquoi, et un toucher pour la corriger. */
function ToFix({ cv }: { cv: CvOverviewBehavior }) {
  const { formatMessage } = useI18n();
  if (cv.weaknesses.length === 0) return null;
  return (
    // Le titre est dans la carte : au-dessus, il tomberait sur le bleu de l'en-tête.
    <section className="surface overflow-hidden pt-3">
      <h2 className="px-3 pb-1 text-base font-semibold">
        {formatMessage({ id: "score.cv.toFix" })}
      </h2>
      <ul>
        {cv.weaknesses.map((weakness) => (
          <li key={weakness.key} className="not-last:border-b">
            <button
              type="button"
              className={listRowClassName}
              onClick={weakness.open}
            >
              <span className="flex min-w-0 flex-1 flex-col">
                <span className="text-[0.9375rem] font-medium break-words">
                  {weakness.text
                    ? formatMessage({
                        id: "score.row.quote",
                        values: { text: weakness.text },
                      })
                    : formatMessage({
                        id: `score.weak.${weakness.code}.title`,
                      })}
                </span>
                <span className="text-[0.8125rem] text-muted-foreground">
                  {formatMessage({ id: `score.weak.${weakness.code}.text` })}
                </span>
              </span>
              <ChevronRightIcon
                className="size-5 shrink-0 text-muted-foreground"
                aria-hidden="true"
              />
            </button>
          </li>
        ))}
      </ul>
    </section>
  );
}

function Detail({ cv }: { cv: CvOverviewBehavior }) {
  const { formatMessage } = useI18n();
  if (cv.parts.length === 0) return null;
  return (
    <section className="surface px-3 pt-3 pb-1">
      <h2 className="text-base font-semibold">
        {formatMessage({ id: "score.cv.detail" })}
      </h2>
      <ul>
        {cv.parts.map((part) => (
          <PartRow
            key={part.code}
            label={formatMessage({ id: `score.cvPart.${part.code}` })}
            points={part.points}
            max={part.max}
          />
        ))}
      </ul>
    </section>
  );
}

/** `fullLength` : tout le CV ; sinon sa première page, en petite image. */
function Paper({
  cv,
  fullLength = false,
}: {
  cv: CvOverviewBehavior;
  fullLength?: boolean;
}) {
  const { formatMessage } = useI18n();
  if (!cv.paper.options) return <PaperLoader />;
  return (
    <CvPaper
      document={cv.document}
      options={cv.paper.options}
      style={cv.paper.style}
      photoVersion={cv.paper.photoVersion}
      fullLength={fullLength}
      label={formatMessage({ id: "cvs.overview.previewLabel" })}
    />
  );
}

function DeleteSheet({ remove }: { remove: CvOverviewBehavior["remove"] }) {
  const { formatMessage } = useI18n();
  return (
    <Sheet open={remove.isAsking} onOpenChange={remove.setOpen}>
      <SheetContent side="bottom" className="mx-auto max-w-2xl rounded-t-2xl">
        <SheetHeader>
          <SheetTitle>
            {formatMessage({ id: "cvs.overview.deleteTitle" })}
          </SheetTitle>
          <SheetDescription>
            {formatMessage({ id: "cvs.overview.deleteText" })}
          </SheetDescription>
        </SheetHeader>
        <div className="flex flex-col gap-3 px-4 pb-6">
          <p className="rounded-xl bg-muted px-3 py-2.5 text-sm">
            {formatMessage({ id: "cvs.overview.deleteHint" })}
          </p>
          <ActionError
            message={remove.errorMessage}
            onRetry={remove.retryAction}
          />
          <Button
            type="button"
            size="lg"
            variant="destructive"
            pendingLabel={
              remove.deleting && formatMessage({ id: "loading.delete" })
            }
            onClick={remove.confirm}
          >
            <Trash2Icon aria-hidden="true" />
            {formatMessage({ id: "cvs.overview.deleteConfirm" })}
          </Button>
          <Button
            type="button"
            size="lg"
            variant="outline"
            onClick={() => remove.setOpen(false)}
          >
            <XIcon aria-hidden="true" />
            {formatMessage({ id: "cvs.overview.deleteCancel" })}
          </Button>
        </div>
      </SheetContent>
    </Sheet>
  );
}
