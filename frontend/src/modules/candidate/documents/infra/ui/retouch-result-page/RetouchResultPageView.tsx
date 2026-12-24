import { CameraIcon, CheckIcon } from "lucide-react";

import { AppShellActionBar } from "@/components/app-shell";
import { RetouchPhotoIllustration } from "@/components/illustrations";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { QueryError } from "@/components/ui/query-error";
import { Skeleton } from "@/components/ui/skeleton";
import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { CvPaper } from "../components/CvPaper";
import { CvPhotoImage } from "../components/CvPhotoImage";
import { useRetouchResultPage } from "./useRetouchResultPage";

/** UC-046 : la retouche vue directement sur le CV, et le choix sur place. */
export function RetouchResultPageView() {
  const { formatMessage } = useI18n();
  const page = useRetouchResultPage();

  if (page.isError) {
    return (
      <QueryError
        error={page.queryError}
        onRetry={page.retry}
        isRetrying={page.isRetrying}
      />
    );
  }

  if (page.isLoading) {
    return (
      <section className="flex flex-1 flex-col gap-3">
        <Skeleton className="h-10 w-full rounded-xl" />
        <Skeleton className="aspect-[595/842] w-full" />
      </section>
    );
  }

  if (!page.version) {
    return (
      <section className="flex flex-1 flex-col items-center gap-3 surface px-4 py-4 text-center">
        <RetouchPhotoIllustration />
        <p className="text-sm text-muted-foreground">
          {formatMessage({ id: "documents.retouchResult.missing" })}
        </p>
        <Button type="button" size="lg" className="w-full" onClick={page.back}>
          <CameraIcon aria-hidden="true" />
          {formatMessage({ id: "documents.photo.title" })}
        </Button>
      </section>
    );
  }

  return (
    <section className="flex flex-1 flex-col gap-3">
      <h2 className="text-xl">
        {formatMessage({ id: "documents.retouchResult.title" })}
      </h2>
      <Tabs value={page.shown} onValueChange={(v) => page.show(String(v))}>
        <TabsList className="w-full">
          <TabsTrigger value="original">
            {formatMessage({ id: "documents.retouchResult.original" })}
          </TabsTrigger>
          <TabsTrigger value="retouched">
            {formatMessage({ id: "documents.retouchResult.after" })}
          </TabsTrigger>
        </TabsList>
      </Tabs>

      <div className="flex items-center gap-3">
        <CvPhotoImage
          variant={page.shown}
          version={page.version}
          alt=""
          className="size-24 shrink-0 rounded-xl border"
        />
        <div className="flex flex-col gap-1 text-sm">
          <p className="font-medium">
            {formatMessage({ id: "documents.retouchResult.onCv" })}
          </p>
          <p className="text-muted-foreground">
            {formatMessage({
              id: "documents.retouchResult.spent",
              values: { cost: page.cost },
            })}
          </p>
        </div>
      </div>

      <div className="-mx-3 bg-muted/60 px-3 py-3">
        <div className="mx-auto w-full max-w-72 md:max-w-md">
          {page.document && page.options ? (
            <CvPaper
              document={page.document}
              options={page.options}
              style={page.style}
              photoVersion={page.version}
              photoVariant={page.shown}
              label={formatMessage({ id: "documents.retouchResult.title" })}
            />
          ) : (
            <Skeleton className="aspect-[595/842] w-full" />
          )}
        </div>
      </div>

      {page.errorMessage && (
        <Alert variant="destructive">
          <AlertDescription>{page.errorMessage}</AlertDescription>
        </Alert>
      )}

      <AppShellActionBar>
        <Button
          type="button"
          size="lg"
          className="w-full md:w-auto md:px-8"
          disabled={page.pending}
          onClick={page.keepShown}
        >
          <CheckIcon aria-hidden="true" />
          {formatMessage({ id: "documents.retouchResult.keepShown" })}
        </Button>
      </AppShellActionBar>
    </section>
  );
}
