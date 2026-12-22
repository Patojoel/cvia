import { BrushIcon, CameraIcon, ImageIcon, WalletIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { AppShellActionBar } from "@/components/app-shell";
import { RetouchPhotoIllustration } from "@/components/illustrations";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button, buttonVariants } from "@/components/ui/button";
import { QueryError } from "@/components/ui/query-error";
import { Skeleton } from "@/components/ui/skeleton";
import { Switch } from "@/components/ui/switch";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { CvPhotoImage } from "../components/CvPhotoImage";
import { useRetouchPage } from "./useRetouchPage";

/** UC-046 : la retouche professionnelle, son option, son prix avant le clic. */
export function RetouchPageView() {
  const { formatMessage } = useI18n();
  const page = useRetouchPage();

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
      <section className="flex flex-col gap-4">
        <Skeleton className="h-8 w-2/3" />
        <Skeleton className="mx-auto aspect-square w-40 rounded-2xl" />
      </section>
    );
  }

  if (!page.photoVersion) {
    return (
      <section className="flex flex-col items-center gap-3 rounded-xl border bg-card px-4 py-4 text-center">
        <RetouchPhotoIllustration />
        <p className="text-sm text-muted-foreground">
          {formatMessage({ id: "documents.errors.CV_PHOTO_NOT_FOUND" })}
        </p>
        <Button
          type="button"
          size="lg"
          className="w-full"
          onClick={page.addPhoto}
        >
          <CameraIcon aria-hidden="true" />
          {formatMessage({ id: "documents.photo.emptyTitle" })}
        </Button>
      </section>
    );
  }

  return (
    <section className="flex flex-col gap-4">
      <div className="flex flex-col gap-2">
        <h1 className="text-xl">
          {formatMessage({ id: "documents.retouch.heading" })}
        </h1>
        <p className="text-sm text-muted-foreground">
          {formatMessage({ id: "documents.retouch.intro" })}
        </p>
      </div>

      <figure className="flex flex-col items-center gap-2">
        <CvPhotoImage
          variant="original"
          version={page.photoVersion}
          alt={formatMessage({ id: "documents.retouch.before" })}
          className="w-40 rounded-2xl border"
        />
        <figcaption className="text-xs text-muted-foreground">
          {formatMessage({ id: "documents.retouch.before" })}
        </figcaption>
      </figure>

      <ul className="overflow-hidden rounded-xl border bg-card">
        <li className="flex min-h-14 items-center gap-3 border-b px-4 py-3 text-sm">
          <span className="flex-1">
            {formatMessage({ id: "documents.retouch.base" })}
          </span>
          <span className="text-xs text-muted-foreground">
            {formatMessage({ id: "documents.retouch.included" })}
          </span>
        </li>
        <li>
          <label className="flex min-h-14 cursor-pointer items-center gap-3 px-4 py-3 text-sm">
            <span className="flex-1">
              {formatMessage({ id: "documents.retouch.attire" })}
            </span>
            <Switch checked={page.attire} onCheckedChange={page.toggleAttire} />
          </label>
        </li>
      </ul>

      <p className="text-xs text-muted-foreground">
        {formatMessage({ id: "documents.retouch.privacy" })}
      </p>

      {!page.canAfford && page.balance !== null && (
        <Alert>
          <AlertDescription className="flex flex-col gap-3">
            {formatMessage({
              id: "documents.retouch.notEnough",
              values: { cost: page.cost, balance: page.balance },
            })}
            <Link
              to={page.topUp}
              className={buttonVariants({ variant: "outline" })}
            >
              <WalletIcon aria-hidden="true" />
              {formatMessage({ id: "documents.retouch.topUp" })}
            </Link>
          </AlertDescription>
        </Alert>
      )}

      {page.errorMessage && (
        <Alert variant="destructive">
          <AlertDescription>{page.errorMessage}</AlertDescription>
        </Alert>
      )}

      <AppShellActionBar>
        <div className="flex w-full flex-col gap-2 md:w-auto md:flex-row">
          <Button
            type="button"
            size="lg"
            className="w-full md:w-auto md:px-8"
            disabled={!page.canAfford || page.pending}
            onClick={page.start}
          >
            <BrushIcon aria-hidden="true" />
            {formatMessage({
              id: "documents.retouch.button",
              values: { cost: page.cost },
            })}
          </Button>
          <Button
            type="button"
            size="lg"
            variant="ghost"
            className="w-full md:w-auto"
            onClick={page.keep}
          >
            <ImageIcon aria-hidden="true" />
            {formatMessage({ id: "documents.retouch.keep" })}
          </Button>
        </div>
      </AppShellActionBar>
    </section>
  );
}
