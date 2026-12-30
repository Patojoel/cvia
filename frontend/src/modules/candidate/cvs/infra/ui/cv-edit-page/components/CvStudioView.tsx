import { CheckIcon, RefreshCwIcon, Trash2Icon } from "lucide-react";
import { useRef } from "react";

import { ActionError } from "@/components/feedback/ActionError";
import { PaperLoader } from "@/components/feedback/Loaders";
import {
  AppShellActionBar,
  AppShellHeaderTitle,
  AppShellHero,
} from "@/components/app-shell";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
} from "@/components/ui/sheet";
import { ScrollArea } from "@/components/ui/scroll-area";
import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { ResumeApplyLink } from "@/modules/candidate/applications/infra/ui/components/ResumeApplyLink";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { CvPaper } from "@/modules/candidate/documents/infra/ui/components/CvPaper";
import { useScrollToSection } from "@/modules/candidate/documents/infra/ui/components/useScrollToSection";
import { cn } from "@/shared/lib/utils";

import { CvDocumentEditor } from "../../cv-editor/CvDocumentEditor";
import { CvImproveSheetView } from "../../cv-improve/CvImproveSheetView";
import {
  useCvStudio,
  type CvStudioBehavior,
  type StudioTarget,
} from "./useCvStudio";

/** Sur téléphone, les onglets sont posés sur le bleu de l'en-tête. */
const tabClassName =
  "max-md:text-header-foreground max-md:data-active:text-sidebar-primary-foreground dark:max-md:data-active:text-foreground";

/**
 * L'éditeur avec aperçu. Téléphone : onglets Modifier et Aperçu dans
 * l'en-tête. Ordinateur : le formulaire et le CV côte à côte.
 */
export function CvStudioView({ target }: { target: StudioTarget }) {
  const { formatMessage } = useI18n();
  const studio = useCvStudio(target);
  const paper = useRef<HTMLDivElement>(null);
  useScrollToSection(paper, studio.highlight);

  return (
    <section className="flex flex-1 flex-col gap-3">
      <AppShellHeaderTitle>
        {formatMessage({
          id: studio.isTailored ? "cvs.edit.tailoredTitle" : "cvs.edit.title",
        })}
      </AppShellHeaderTitle>
      <AppShellHero className="lg:hidden">
        <Tabs
          value={studio.tab}
          onValueChange={(value) => studio.chooseTab(String(value))}
        >
          <TabsList className="bg-header-muted md:bg-muted">
            <TabsTrigger value="edit" className={tabClassName}>
              {formatMessage({ id: "cvs.edit.tabEdit" })}
            </TabsTrigger>
            <TabsTrigger value="preview" className={tabClassName}>
              {formatMessage({ id: "cvs.edit.tabPreview" })}
            </TabsTrigger>
          </TabsList>
        </Tabs>
      </AppShellHero>

      <ResumeApplyLink />

      <p className="text-[0.8125rem] text-muted-foreground">
        {formatMessage({
          id: studio.isTailored ? "cvs.edit.tailoredIntro" : "cvs.edit.intro",
        })}
      </p>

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
            flagged={studio.linksToFix ? ["identity"] : []}
          />
        </div>
        <div
          className={cn(
            "flex flex-col gap-2 lg:sticky lg:top-18",
            studio.tab === "edit" && "max-lg:hidden",
          )}
        >
          <ScrollArea
            viewportRef={paper}
            aria-label={formatMessage({ id: "cvs.edit.previewLabel" })}
            className="rounded-2xl lg:max-h-[calc(100dvh-12rem)]"
          >
            <Paper studio={studio} />
          </ScrollArea>
          <p className="text-xs text-muted-foreground">
            {formatMessage({ id: "cvs.edit.previewNote" })}
          </p>
        </div>
      </div>

      <AppShellActionBar>
        <div className="flex w-full items-center gap-3 md:w-auto">
          <span
            className="flex flex-1 items-center gap-1 text-[0.8125rem] text-muted-foreground"
            aria-live="polite"
          >
            {!studio.dirty && (
              <CheckIcon className="size-4" aria-hidden="true" />
            )}
            {formatMessage({
              id: studio.dirty ? "cvs.edit.unsaved" : "cvs.edit.upToDate",
            })}
          </span>
          <Button
            type="button"
            size="lg"
            className="px-7"
            disabled={!studio.dirty}
            pendingLabel={
              studio.saving && formatMessage({ id: "loading.save" })
            }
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

/** Tout le CV, la section en cours de saisie encadrée. */
function Paper({ studio }: { studio: CvStudioBehavior }) {
  const { formatMessage } = useI18n();
  if (!studio.paper.options) return <PaperLoader />;
  return (
    <CvPaper
      document={studio.document}
      options={{ ...studio.paper.options, language: studio.cvLanguage }}
      style={studio.paper.style}
      photoVersion={studio.paper.photoVersion}
      highlight={studio.highlight}
      fullLength
      label={formatMessage({ id: "cvs.edit.previewLabel" })}
    />
  );
}

function SaveAlerts({ studio }: { studio: CvStudioBehavior }) {
  const { formatMessage } = useI18n();
  if (studio.linksToFix) return <ActionError message={studio.errorMessage} />;
  if (studio.saveState === "error")
    return (
      <ActionError message={studio.errorMessage} onRetry={studio.retryAction} />
    );
  if (studio.saveState !== "conflict") return null;
  return (
    <Alert variant="destructive">
      <AlertDescription className="flex flex-col gap-3">
        {studio.errorMessage}
        <Button
          type="button"
          variant="outline"
          onClick={() => void studio.reload()}
        >
          <RefreshCwIcon aria-hidden="true" />
          {formatMessage({ id: "cvs.global.reload" })}
        </Button>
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
            pendingLabel={
              studio.saving && formatMessage({ id: "loading.save" })
            }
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
