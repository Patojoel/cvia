import {
  CheckIcon,
  ChevronRightIcon,
  DownloadIcon,
  LayoutTemplateIcon,
  LightbulbIcon,
  PencilIcon,
  PencilLineIcon,
  Trash2Icon,
  XIcon,
} from "lucide-react";
import { PaperLoader } from "@/components/feedback/Loaders";
import {
  AppShellActionBar,
  AppShellHeaderAction,
  AppShellHero,
  headerButtonClassName,
} from "@/components/app-shell";
import { Busy } from "@/components/feedback/Busy";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { ListGroup, listRowClassName } from "@/components/ui/list-group";
import {
  Popover,
  PopoverContent,
  PopoverDescription,
  PopoverTitle,
  PopoverTrigger,
} from "@/components/ui/popover";
import { Progress } from "@/components/ui/progress";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
} from "@/components/ui/sheet";
import { Tile, TileGrid } from "@/components/ui/tile-grid";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { CvPaper } from "@/modules/candidate/documents/infra/ui/components/CvPaper";
import { cn } from "@/shared/lib/utils";

import type { GlobalCv } from "../../../../models/GlobalCv";
import { useCvOverview, type CvOverviewBehavior } from "./useCvOverview";
import { UpdateTailoredCvsSheetView } from "../../update-tailored-cvs/UpdateTailoredCvsSheetView";

/**
 * E08 : le CV global enregistré. L'aperçu, le nom et le score, les actions en
 * tuiles, puis une ligne par section, qui s'ouvre dans l'éditeur.
 */
export function CvOverviewView({ globalCv }: { globalCv: GlobalCv }) {
  const { formatMessage } = useI18n();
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

      <AppShellHero overlap />

      {cv.savedNotice && (
        <p
          role="status"
          className="flex items-center gap-2 rounded-xl bg-foreground px-3 py-2.5 text-sm text-background"
        >
          <CheckIcon className="size-5" aria-hidden="true" />
          {formatMessage({ id: "cvs.overview.saved" })}
        </p>
      )}

      <div className="grid grid-cols-1 gap-3 md:grid-cols-[minmax(0,1fr)_22rem] md:items-start md:gap-4">
        <div className="max-md:hidden">
          <Paper cv={cv} />
        </div>

        <div className="flex min-w-0 flex-col gap-3">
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
              <Busy busy={cv.isRescoring} className="flex flex-col gap-1.5">
                <p className="flex items-baseline justify-between">
                  <span className="text-[0.8125rem] text-muted-foreground">
                    {formatMessage({ id: "cvs.overview.scoreLabel" })}
                  </span>
                  <span
                    className="text-lg font-semibold tabular-nums"
                    aria-live="polite"
                  >
                    {formatMessage({
                      id: "cvs.score",
                      values: { score: cv.score.value },
                    })}
                  </span>
                </p>
                <Progress
                  value={cv.score.value}
                  tone={cv.scoreTone}
                  aria-label={formatMessage({ id: "cvs.overview.scoreLabel" })}
                />
              </Busy>
              {cv.advice.length > 0 && <ScoreAdvice cv={cv} />}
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
              detail={formatMessage(
                cv.improve
                  ? { id: "cvs.cost", values: { count: cv.improve.credits } }
                  : { id: "cvs.overview.tile.improveEmpty" },
              )}
              disabled={!cv.improve}
              onClick={cv.improve?.start}
            />
          </TileGrid>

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
            onClick={cv.openLayout}
          >
            <DownloadIcon aria-hidden="true" />
            {formatMessage({ id: "documents.actions.download" })}
          </Button>
        </div>
      </AppShellActionBar>

      <DeleteSheet remove={cv.remove} />
      <UpdateTailoredCvsSheetView update={cv.updates} />
    </section>
  );
}

/** Les conseils du score, dans une bulle à côté du score (tant qu'il n'est pas à 100). */
function ScoreAdvice({ cv }: { cv: CvOverviewBehavior }) {
  const { formatMessage } = useI18n();
  return (
    <Popover>
      <PopoverTrigger
        render={
          <Button
            type="button"
            className="bg-highlight/25 text-warning hover:bg-highlight/35"
          />
        }
      >
        <LightbulbIcon aria-hidden="true" />
        {formatMessage({
          id: "cvs.overview.adviceButton",
          values: { count: cv.advice.length },
        })}
      </PopoverTrigger>
      <PopoverContent>
        <PopoverTitle>
          {formatMessage({ id: "cvs.overview.tips" })}
        </PopoverTitle>
        <PopoverDescription>
          {formatMessage({ id: "cvs.overview.adviceText" })}
        </PopoverDescription>
        <ul className="flex flex-col">
          {cv.advice.map((advice) => (
            <li
              key={advice.tip}
              className="flex flex-col gap-2 border-t py-3 first:border-t-0 first:pt-0"
            >
              <span className="flex items-start gap-2">
                <LightbulbIcon
                  className="mt-0.5 size-5 shrink-0 text-muted-foreground"
                  aria-hidden="true"
                />
                {formatMessage({ id: `cvs.tips.${advice.tip}` })}
              </span>
              {(advice.edit || advice.improve) && (
                <span className="ml-7 flex flex-wrap gap-2">
                  {advice.edit && (
                    <Button
                      type="button"
                      variant="outline"
                      className="h-11"
                      onClick={advice.edit}
                    >
                      <PencilIcon aria-hidden="true" />
                      {formatMessage({ id: "cvs.overview.adviceEdit" })}
                    </Button>
                  )}
                  {advice.improve && (
                    <Button
                      type="button"
                      variant="outline"
                      className="h-11"
                      onClick={advice.improve.start}
                    >
                      <PencilLineIcon aria-hidden="true" />
                      {formatMessage({
                        id: "cvs.improve.sectionButton",
                        values: { credits: advice.improve.credits },
                      })}
                    </Button>
                  )}
                </span>
              )}
            </li>
          ))}
        </ul>
      </PopoverContent>
    </Popover>
  );
}

function Paper({ cv }: { cv: CvOverviewBehavior }) {
  const { formatMessage } = useI18n();
  if (!cv.paper.options) return <PaperLoader />;
  return (
    <CvPaper
      document={cv.document}
      options={cv.paper.options}
      style={cv.paper.style}
      photoVersion={cv.paper.photoVersion}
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
          {remove.errorMessage && (
            <Alert variant="destructive">
              <AlertDescription>{remove.errorMessage}</AlertDescription>
            </Alert>
          )}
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
