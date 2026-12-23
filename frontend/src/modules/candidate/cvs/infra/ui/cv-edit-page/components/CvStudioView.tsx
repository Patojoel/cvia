import {
  CheckIcon,
  RefreshCwIcon,
  RotateCwIcon,
  Trash2Icon,
  XIcon,
} from "lucide-react";

import { AppShellActionBar } from "@/components/app-shell";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
} from "@/components/ui/sheet";
import { Skeleton } from "@/components/ui/skeleton";
import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { CvPaper } from "@/modules/candidate/documents/infra/ui/components/CvPaper";
import { cn } from "@/shared/lib/utils";

import { CvDocumentEditor } from "../../cv-editor/CvDocumentEditor";
import { CvImproveSheetView } from "../../cv-improve/CvImproveSheetView";
import {
  useCvStudio,
  type CvStudioBehavior,
  type StudioTarget,
} from "./useCvStudio";

/**
 * L'éditeur avec aperçu. Téléphone : onglets Modifier et Aperçu, vignette du
 * CV dans la barre du bas. Ordinateur : le formulaire et le CV côte à côte.
 */
export function CvStudioView({ target }: { target: StudioTarget }) {
  const { formatMessage } = useI18n();
  const studio = useCvStudio(target);

  return (
    <section className="flex flex-1 flex-col gap-3">
      <div className="flex items-center gap-1">
        <Button
          type="button"
          variant="ghost"
          size="icon"
          className="-ml-2 size-11"
          aria-label={formatMessage({ id: "cvs.edit.close" })}
          onClick={studio.close}
        >
          <XIcon className="size-5" aria-hidden="true" />
        </Button>
        <h1 className="flex-1 text-xl">
          {formatMessage({
            id: studio.isTailored ? "cvs.edit.tailoredTitle" : "cvs.edit.title",
          })}
        </h1>
        <span
          className="flex items-center gap-1 text-xs text-muted-foreground"
          aria-live="polite"
        >
          {!studio.dirty && <CheckIcon className="size-4" aria-hidden="true" />}
          {formatMessage({
            id: studio.dirty ? "cvs.edit.unsaved" : "cvs.edit.upToDate",
          })}
        </span>
      </div>

      <p className="text-sm text-muted-foreground">
        {formatMessage({
          id: studio.isTailored ? "cvs.edit.tailoredIntro" : "cvs.edit.intro",
        })}
      </p>

      <Tabs
        value={studio.tab}
        onValueChange={(value) => studio.chooseTab(String(value))}
        className="lg:hidden"
      >
        <TabsList className="w-full">
          <TabsTrigger value="edit">
            {formatMessage({ id: "cvs.edit.tabEdit" })}
          </TabsTrigger>
          <TabsTrigger value="preview">
            {formatMessage({ id: "cvs.edit.tabPreview" })}
          </TabsTrigger>
        </TabsList>
      </Tabs>

      {studio.restored && (
        <p role="status" className="text-sm text-muted-foreground">
          {formatMessage({ id: "cvs.edit.restored" })}
        </p>
      )}
      <SaveAlerts studio={studio} />

      <div className="grid flex-1 grid-cols-1 items-start gap-4 lg:grid-cols-2">
        <div
          className={cn("min-w-0", studio.tab === "preview" && "max-lg:hidden")}
        >
          <CvDocumentEditor
            document={studio.document}
            onChange={studio.change}
            onImprove={studio.improveSection}
            defaultOpen={studio.openSections}
          />
        </div>
        <div
          className={cn(
            "flex flex-col gap-2 lg:sticky lg:top-18",
            studio.tab === "edit" && "max-lg:hidden",
          )}
        >
          <Paper studio={studio} highlight />
          <p className="text-xs text-muted-foreground">
            {formatMessage({ id: "cvs.edit.previewNote" })}
          </p>
        </div>
      </div>

      <AppShellActionBar>
        <div className="flex w-full items-center gap-2 md:w-auto">
          {studio.tab === "edit" && (
            <button
              type="button"
              className="flex h-14 shrink-0 items-center gap-2 rounded-xl border bg-card px-1 pr-2 text-left text-xs lg:hidden"
              aria-label={formatMessage({ id: "cvs.edit.openPreview" })}
              onClick={studio.showPreview}
            >
              <span className="w-9">
                <Paper studio={studio} />
              </span>
              <span className="flex flex-col leading-tight">
                <span className="font-medium">
                  {formatMessage({ id: "cvs.edit.tabPreview" })}
                </span>
                <span className="text-muted-foreground">
                  {formatMessage({ id: "cvs.edit.live" })}
                </span>
              </span>
            </button>
          )}
          <Button
            type="button"
            size="lg"
            className="flex-1 md:flex-none md:px-8"
            disabled={!studio.dirty || studio.saving}
            onClick={studio.save}
          >
            <CheckIcon aria-hidden="true" />
            {formatMessage({ id: "cvs.edit.save" })}
          </Button>
        </div>
      </AppShellActionBar>

      <LeaveSheet studio={studio} />
      <CvImproveSheetView improve={studio.improve} />
    </section>
  );
}

function Paper({
  studio,
  highlight = false,
}: {
  studio: CvStudioBehavior;
  highlight?: boolean;
}) {
  const { formatMessage } = useI18n();
  if (!studio.paper.options)
    return <Skeleton className="aspect-[595/842] w-full" />;
  return (
    <CvPaper
      document={studio.document}
      options={{ ...studio.paper.options, language: studio.cvLanguage }}
      style={studio.paper.style}
      photoVersion={studio.paper.photoVersion}
      highlight={highlight ? studio.highlight : null}
      label={formatMessage({ id: "cvs.edit.previewLabel" })}
    />
  );
}

function SaveAlerts({ studio }: { studio: CvStudioBehavior }) {
  const { formatMessage } = useI18n();
  if (studio.saveState !== "conflict" && studio.saveState !== "error")
    return null;
  return (
    <Alert variant="destructive">
      <AlertDescription className="flex flex-col gap-3">
        {studio.errorMessage}
        {studio.saveState === "conflict" ? (
          <Button
            type="button"
            variant="outline"
            onClick={() => void studio.reload()}
          >
            <RefreshCwIcon aria-hidden="true" />
            {formatMessage({ id: "cvs.global.reload" })}
          </Button>
        ) : (
          <Button type="button" variant="outline" onClick={studio.save}>
            <RotateCwIcon aria-hidden="true" />
            {formatMessage({ id: "common.retry" })}
          </Button>
        )}
      </AlertDescription>
    </Alert>
  );
}

function LeaveSheet({ studio }: { studio: CvStudioBehavior }) {
  const { formatMessage } = useI18n();
  return (
    <Sheet
      open={studio.leave.isAsking}
      onOpenChange={(open) => {
        if (!open) studio.leave.stay();
      }}
    >
      <SheetContent side="bottom" className="mx-auto max-w-2xl rounded-t-2xl">
        <SheetHeader>
          <SheetTitle>
            {formatMessage({ id: "cvs.edit.leaveTitle" })}
          </SheetTitle>
          <SheetDescription>
            {formatMessage({ id: "cvs.edit.leaveText" })}
          </SheetDescription>
        </SheetHeader>
        <div className="flex flex-col gap-2 px-4 pb-6">
          <Button
            type="button"
            size="lg"
            disabled={studio.saving}
            onClick={() => void studio.leave.saveAndLeave()}
          >
            <CheckIcon aria-hidden="true" />
            {formatMessage({ id: "cvs.edit.save" })}
          </Button>
          <Button
            type="button"
            size="lg"
            variant="outline"
            className="text-destructive"
            onClick={studio.leave.discard}
          >
            <Trash2Icon aria-hidden="true" />
            {formatMessage({ id: "cvs.edit.leaveDiscard" })}
          </Button>
        </div>
      </SheetContent>
    </Sheet>
  );
}
