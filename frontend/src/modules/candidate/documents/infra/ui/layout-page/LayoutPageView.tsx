import {
  BrushIcon,
  ChevronRightIcon,
  DownloadIcon,
  FileTextIcon,
  Share2Icon,
} from "lucide-react";

import { ActionError } from "@/components/feedback/ActionError";
import { PaperLoader } from "@/components/feedback/Loaders";
import { AppShellActionBar } from "@/components/app-shell";
import { Busy } from "@/components/feedback/Busy";
import { Button } from "@/components/ui/button";
import { QueryError } from "@/components/ui/query-error";
import { RadioGroup, RadioGroupItem } from "@/components/ui/radio-group";
import { Switch } from "@/components/ui/switch";
import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useCreditPrice } from "@/modules/candidate/credits/infra/ui/credit-price/useCreditPrice";

import { CvPhotoImage } from "../components/CvPhotoImage";
import { StylePanelView } from "./components/StylePanelView";
import { useLayoutPage, type LayoutPageBehavior } from "./useLayoutPage";

/**
 * Mise en page sur un seul écran : l'aperçu exact en haut, les réglages en
 * dessous, et le téléchargement ou le partage dans la barre du bas.
 */
export function LayoutPageView() {
  const { formatMessage } = useI18n();
  const page = useLayoutPage();

  if (page.isError) {
    return (
      <QueryError
        error={page.queryError}
        onRetry={page.retry}
        isRetrying={page.isRetrying}
      />
    );
  }

  return (
    <section className="flex flex-1 flex-col gap-3 md:grid md:grid-cols-[minmax(0,1fr)_22rem] md:content-start md:items-start md:gap-4">
      <div className="-mx-3 bg-muted/60 px-3 py-3 md:sticky md:top-18 md:mx-0 md:rounded-xl">
        <div className="mx-auto w-full max-w-72 md:max-w-md">
          {page.isLoading || page.preview.isLoading ? (
            <PaperLoader />
          ) : page.preview.isError ? (
            <QueryError
              error={page.preview.error}
              onRetry={page.preview.retry}
              isRetrying={page.preview.isRefreshing}
            />
          ) : (
            <Busy busy={page.preview.isRefreshing}>
              <img
                src={page.preview.url}
                alt={formatMessage({ id: "documents.template.previewAlt" })}
                className="aspect-[210/297] w-full border bg-white shadow-sm"
              />
            </Busy>
          )}
        </div>
      </div>

      <div className="flex flex-col gap-3">
        <h2 className="sr-only">
          {formatMessage({ id: "documents.actions.title" })}
        </h2>
        <Tabs
          value={page.panel}
          onValueChange={(value) => page.choosePanel(String(value))}
        >
          <TabsList className="w-full">
            {(["template", "style", "format", "photo", "titles"] as const).map(
              (panel) => (
                <TabsTrigger key={panel} value={panel}>
                  {formatMessage({ id: `documents.layout.${panel}` })}
                </TabsTrigger>
              ),
            )}
          </TabsList>
        </Tabs>

        {page.panel === "template" && <TemplatePanel page={page} />}
        {page.panel === "style" && <StylePanelView />}
        {page.panel === "format" && <FormatPanel page={page} />}
        {page.panel === "photo" && <PhotoPanel page={page} />}
        {page.panel === "titles" && <TitlesPanel page={page} />}

        <ActionError message={page.errorMessage} onRetry={page.retryAction} />
        {page.done && (
          <p role="status" className="text-sm text-muted-foreground">
            {formatMessage({ id: `documents.download.${page.done}` })}
          </p>
        )}
      </div>

      <AppShellActionBar className="md:col-span-2">
        <div className="flex w-full gap-2 md:w-auto">
          <Button
            pendingLabel={
              page.pending === "pdf" && formatMessage({ id: "loading.pdf" })
            }
            type="button"
            size="lg"
            className="flex-1 md:flex-none md:px-8"
            disabled={page.pending !== null}
            onClick={page.downloadPdf}
          >
            <DownloadIcon aria-hidden="true" />
            {formatMessage({ id: "documents.layout.pdf" })}
          </Button>
          <Button
            pendingLabel={
              page.pending === "docx" && formatMessage({ id: "loading.word" })
            }
            type="button"
            size="lg"
            variant="outline"
            disabled={page.pending !== null}
            onClick={page.downloadWord}
          >
            <FileTextIcon aria-hidden="true" />
            {formatMessage({ id: "documents.download.word" })}
          </Button>
          <Button
            type="button"
            size="icon"
            className="size-12 shrink-0"
            variant="outline"
            aria-label={formatMessage({ id: "documents.download.share" })}
            disabled={page.pending !== null}
            pendingLabel={
              page.pending === "share" && formatMessage({ id: "loading.file" })
            }
            onClick={page.share}
          >
            <Share2Icon aria-hidden="true" />
          </Button>
        </div>
      </AppShellActionBar>
    </section>
  );
}

function TemplatePanel({ page }: { page: LayoutPageBehavior }) {
  const { formatMessage } = useI18n();
  return (
    <div className="flex flex-col gap-2">
      {page.template && (
        <Tabs
          value={page.template}
          onValueChange={(value) => page.chooseTemplate(String(value))}
        >
          <TabsList className="w-full">
            {page.templates.map((template) => (
              <TabsTrigger key={template} value={template}>
                {formatMessage({ id: `documents.templates.${template}` })}
              </TabsTrigger>
            ))}
          </TabsList>
        </Tabs>
      )}
      <p className="text-xs text-muted-foreground">
        {formatMessage({ id: "documents.template.free" })}
      </p>
    </div>
  );
}

function FormatPanel({ page }: { page: LayoutPageBehavior }) {
  const { formatMessage } = useI18n();
  return (
    <div className="flex flex-col gap-2">
      <RadioGroup
        value={page.format ?? undefined}
        onValueChange={(value) => page.chooseFormat(String(value))}
        aria-label={formatMessage({ id: "documents.format.heading" })}
        className="gap-0 overflow-hidden surface"
      >
        {page.formats.map((format) => (
          <label
            key={format}
            className="flex min-h-13 cursor-pointer items-start gap-3 px-3 py-2.5 not-last:border-b"
          >
            <RadioGroupItem value={format} className="mt-0.5" />
            <span className="flex flex-col">
              <span className="text-sm font-medium">
                {formatMessage({ id: `documents.formats.${format}.name` })}
              </span>
              <span className="text-xs text-muted-foreground">
                {formatMessage({ id: `documents.formats.${format}.hint` })}
              </span>
            </span>
          </label>
        ))}
      </RadioGroup>
      {page.country && page.suggested && (
        <p className="text-xs text-muted-foreground">
          {formatMessage({
            id: "documents.format.suggested",
            values: {
              country: page.country,
              format: formatMessage({
                id: `documents.formats.${page.suggested}.name`,
              }),
            },
          })}
        </p>
      )}
    </div>
  );
}

function PhotoPanel({ page }: { page: LayoutPageBehavior }) {
  const { formatMessage } = useI18n();
  const creditPrice = useCreditPrice();
  const { photo } = page;
  return (
    <div className="overflow-hidden surface">
      <button
        type="button"
        className="flex min-h-14 w-full items-center gap-3 px-3 py-2 text-left"
        onClick={photo.edit}
      >
        {photo.version ? (
          <CvPhotoImage
            variant="current"
            version={photo.version}
            alt=""
            className="size-11 rounded-full"
          />
        ) : null}
        <span className="flex flex-1 flex-col">
          <span className="text-sm font-medium">
            {formatMessage({ id: "documents.actions.photo" })}
          </span>
          <span className="text-xs text-muted-foreground">
            {formatMessage({
              id: !photo.exists
                ? "documents.actions.noPhoto"
                : photo.retouched
                  ? "documents.actions.retouchedPhoto"
                  : "documents.actions.originalPhoto",
            })}
          </span>
        </span>
        <ChevronRightIcon
          className="size-5 text-muted-foreground"
          aria-hidden="true"
        />
      </button>
      <label className="flex min-h-14 items-center gap-3 border-t px-3 py-2">
        <span className="flex flex-1 flex-col">
          <span className="text-sm font-medium">
            {formatMessage({ id: "documents.template.showPhoto" })}
          </span>
          <span className="text-xs text-muted-foreground">
            {formatMessage({
              id: !photo.allowed
                ? "documents.template.photoForbidden"
                : photo.exists
                  ? "documents.template.photoAllowed"
                  : "documents.template.photoMissing",
            })}
          </span>
        </span>
        <Switch
          checked={photo.allowed && photo.exists && photo.shown}
          disabled={!photo.allowed || !photo.exists}
          onCheckedChange={photo.toggle}
          aria-label={formatMessage({ id: "documents.template.showPhoto" })}
        />
      </label>
      {photo.exists && (
        <button
          type="button"
          className="flex min-h-14 w-full items-center gap-3 border-t px-3 py-2 text-left"
          onClick={photo.retouch}
        >
          <BrushIcon
            className="size-5 text-muted-foreground"
            aria-hidden="true"
          />
          <span className="flex flex-1 flex-col">
            <span className="text-sm font-medium">
              {formatMessage({ id: "documents.photo.retouch" })}
            </span>
            <span className="text-xs text-muted-foreground">
              {formatMessage({
                id: "documents.photo.retouchHint",
                values: { price: creditPrice(photo.retouchCost).label },
              })}
            </span>
          </span>
          <ChevronRightIcon
            className="size-5 text-muted-foreground"
            aria-hidden="true"
          />
        </button>
      )}
    </div>
  );
}

function TitlesPanel({ page }: { page: LayoutPageBehavior }) {
  const { formatMessage } = useI18n();
  return (
    <div className="flex flex-col gap-2">
      <Tabs
        value={page.language}
        onValueChange={(value) => page.chooseLanguage(String(value))}
      >
        <TabsList className="w-full">
          <TabsTrigger value="fr">
            {formatMessage({ id: "documents.download.fr" })}
          </TabsTrigger>
          <TabsTrigger value="en">
            {formatMessage({ id: "documents.download.en" })}
          </TabsTrigger>
        </TabsList>
      </Tabs>
      <p className="text-xs text-muted-foreground">
        {formatMessage({ id: "documents.layout.titlesHint" })}
      </p>
    </div>
  );
}
