import {
  CheckIcon,
  ChevronRightIcon,
  ClockIcon,
  DownloadIcon,
  LayoutTemplateIcon,
  LightbulbIcon,
  PencilIcon,
  PencilLineIcon,
  Trash2Icon,
  XIcon,
} from "lucide-react";
import { AppShellActionBar } from "@/components/app-shell";
import { Busy } from "@/components/feedback/Busy";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { ListGroup, ListRow } from "@/components/ui/list-group";
import {
  Popover,
  PopoverContent,
  PopoverDescription,
  PopoverTitle,
  PopoverTrigger,
} from "@/components/ui/popover";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
} from "@/components/ui/sheet";
import { Skeleton } from "@/components/ui/skeleton";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { CvPaper } from "@/modules/candidate/documents/infra/ui/components/CvPaper";

import type { GlobalCv } from "../../../../models/GlobalCv";
import { useCvOverview, type CvOverviewBehavior } from "./useCvOverview";
import { UpdateTailoredCvsSheetView } from "../../update-tailored-cvs/UpdateTailoredCvsSheetView";

/**
 * E08 : le CV global enregistré. L'aperçu, le nom, la date et le score, avec
 * Modifier et Supprimer à côté ; une ligne par section en dessous.
 */
export function CvOverviewView({ globalCv }: { globalCv: GlobalCv }) {
  const { formatMessage } = useI18n();
  const cv = useCvOverview(globalCv);

  return (
    <section className="flex flex-col gap-3">
      {cv.savedNotice && (
        <p
          role="status"
          className="flex items-center gap-2 rounded-xl bg-foreground px-3 py-2.5 text-sm text-background"
        >
          <CheckIcon className="size-5" aria-hidden="true" />
          {formatMessage({ id: "cvs.overview.saved" })}
        </p>
      )}

      <div className="grid grid-cols-1 gap-3 md:grid-cols-[minmax(0,1fr)_20rem] md:items-start">
        <div className="max-md:hidden">
          <Paper cv={cv} />
        </div>

        <div className="flex min-w-0 flex-col gap-3">
          <section className="overflow-hidden rounded-xl border bg-card">
            <div className="flex gap-3 p-3">
              <button
                type="button"
                className="w-28 shrink-0 md:hidden"
                aria-label={formatMessage({ id: "cvs.overview.openLayout" })}
                onClick={cv.openLayout}
              >
                <Paper cv={cv} />
              </button>
              <div className="flex min-w-0 flex-1 flex-col gap-2">
                <div className="flex flex-col">
                  <h1 className="truncate text-lg font-semibold">
                    {cv.fullName}
                  </h1>
                  <p className="truncate text-sm text-muted-foreground">
                    {cv.headline}
                  </p>
                </div>
                <p className="text-xs text-muted-foreground">
                  {formatMessage({
                    id: "cvs.overview.savedOn",
                    values: { date: cv.savedOn },
                  })}
                </p>
                <div className="flex flex-wrap items-center gap-2">
                  <Busy busy={cv.isRescoring}>
                    <p className="text-sm" aria-live="polite">
                      {formatMessage({
                        id: "cvs.overview.score",
                        values: { value: cv.score.value },
                      })}
                    </p>
                  </Busy>
                  {cv.advice.length > 0 && <ScoreAdvice cv={cv} />}
                </div>
              </div>
            </div>
            {cv.rows.length > 0 && (
              <ul>
                {cv.rows.map((row) => (
                  <li
                    key={row.section}
                    className="flex min-h-13 flex-col justify-center border-t px-3 py-1.5"
                  >
                    <span className="text-xs text-muted-foreground">
                      {formatMessage({ id: `cvs.sections.${row.section}` })} ·{" "}
                      {row.count}
                    </span>
                    <span className="truncate text-sm">{row.detail}</span>
                  </li>
                ))}
              </ul>
            )}
          </section>

          {cv.improveOffer && (
            <section className="flex flex-col gap-3 rounded-xl border bg-card p-3">
              <div className="flex items-start gap-3">
                <PencilLineIcon
                  className="mt-0.5 size-5 shrink-0"
                  aria-hidden="true"
                />
                <div className="flex flex-col gap-1">
                  <h2 className="text-sm font-medium">
                    {formatMessage({ id: "cvs.improve.offerTitle" })}
                  </h2>
                  <p className="text-sm text-muted-foreground">
                    {formatMessage({ id: "cvs.improve.offerText" })}
                  </p>
                </div>
              </div>
              <div className="flex gap-x-1">
                <Button
                  type="button"
                  variant="ghost"
                  className="h-11"
                  onClick={cv.improveOffer.later}
                >
                  <ClockIcon aria-hidden="true" />
                  {formatMessage({ id: "cvs.improve.later" })}
                </Button>
                <Button
                  type="button"
                  className="h-11 flex-1"
                  onClick={cv.improveOffer.start}
                >
                  {/* <PencilLineIcon aria-hidden="true" /> */}
                  {formatMessage({
                    id: "cvs.improve.offerButton",
                    values: { credits: cv.improveOffer.credits },
                  })}
                </Button>
              </div>
            </section>
          )}

          <ListGroup title={formatMessage({ id: "cvs.overview.actions" })}>
            <ListRow
              icon={PencilIcon}
              title={formatMessage({ id: "cvs.overview.edit" })}
              description={formatMessage({ id: "cvs.overview.editHint" })}
              trailing={<Chevron />}
              onClick={cv.edit}
            />
            <ListRow
              icon={LayoutTemplateIcon}
              title={formatMessage({ id: "cvs.overview.openLayout" })}
              description={formatMessage({ id: "cvs.overview.openLayoutHint" })}
              value={
                cv.paper.layout
                  ? formatMessage({
                      id: `documents.templates.${cv.paper.layout.template}`,
                    })
                  : undefined
              }
              trailing={<Chevron />}
              onClick={cv.openLayout}
            />
            <ListRow
              icon={Trash2Icon}
              tone="destructive"
              title={formatMessage({ id: "cvs.overview.delete" })}
              description={formatMessage({ id: "cvs.overview.deleteRowHint" })}
              onClick={cv.remove.ask}
            />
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

function Chevron() {
  return (
    <ChevronRightIcon
      className="size-5 text-muted-foreground"
      aria-hidden="true"
    />
  );
}

/** Les conseils du score, dans une bulle à côté du score (tant qu'il n'est pas à 100). */
function ScoreAdvice({ cv }: { cv: CvOverviewBehavior }) {
  const { formatMessage } = useI18n();
  return (
    <Popover>
      <PopoverTrigger
        render={<Button type="button" variant="outline" className="h-11" />}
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
  if (!cv.paper.options)
    return <Skeleton className="aspect-[595/842] w-full" />;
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
            disabled={remove.deleting}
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
