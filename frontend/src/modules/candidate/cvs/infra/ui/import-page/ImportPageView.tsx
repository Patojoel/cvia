import { CameraIcon, FileUpIcon, WalletIcon } from "lucide-react";
import { useRef } from "react";
import { Link } from "react-router-dom";

import { AppShellActionBar } from "@/components/app-shell";
import {
  ImportFileIllustration,
  PaperCvPhotoIllustration,
} from "@/components/illustrations";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button, buttonVariants } from "@/components/ui/button";
import { Spinner } from "@/components/ui/spinner";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import { useImportPage } from "./useImportPage";

/** UC-034 : importer un ancien CV (fichier ou photo) ; 3 crédits rendus si la lecture échoue. */
export function ImportPageView() {
  const { formatMessage } = useI18n();
  const page = useImportPage();
  const input = useRef<HTMLInputElement>(null);
  const Illustration = page.isPhoto
    ? PaperCvPhotoIllustration
    : ImportFileIllustration;

  return (
    <section className="flex flex-col gap-4">
      <div className="flex flex-col items-center gap-3 text-center">
        <Illustration />
        <h1 className="text-xl">
          {formatMessage({
            id: page.isPhoto ? "cvs.import.photoTitle" : "cvs.import.title",
          })}
        </h1>
        <p className="text-sm text-muted-foreground">
          {formatMessage({ id: "cvs.import.body" })}
        </p>
      </div>

      <input
        ref={input}
        type="file"
        className="sr-only"
        accept={page.accept}
        capture={page.isPhoto ? "environment" : undefined}
        aria-label={formatMessage({ id: "cvs.import.choose" })}
        onChange={(event) => page.choose(event.target.files?.[0] ?? null)}
      />
      <Button
        type="button"
        variant="outline"
        size="lg"
        onClick={() => input.current?.click()}
      >
        {page.isPhoto ? <CameraIcon /> : <FileUpIcon />}
        {formatMessage({
          id: page.isPhoto ? "cvs.import.takePhoto" : "cvs.import.choose",
        })}
      </Button>
      <p className="text-center text-xs text-muted-foreground">
        {formatMessage({
          id: page.isPhoto ? "cvs.import.photoHint" : "cvs.import.fileHint",
        })}
      </p>

      {page.file && (
        <div className="rounded-xl border bg-card px-4 py-3">
          <p className="truncate text-sm font-medium">{page.file.name}</p>
          <p
            className={
              page.problem
                ? "text-xs text-destructive"
                : "text-xs text-muted-foreground"
            }
          >
            {page.problem
              ? formatMessage({ id: `cvs.import.problems.${page.problem}` })
              : formatMessage({
                  id: "cvs.import.ready",
                  values: { size: page.fileSize },
                })}
          </p>
        </div>
      )}

      <Link
        to={page.isPhoto ? candidatePaths.cvImport : candidatePaths.cvPhoto}
        className={buttonVariants({
          variant: "link",
          className: "self-center",
        })}
      >
        <CameraIcon aria-hidden="true" />
        {formatMessage({
          id: page.isPhoto ? "cvs.import.useFile" : "cvs.import.usePhoto",
        })}
      </Link>

      <p className="text-sm text-muted-foreground">
        {formatMessage({ id: "cvs.import.refund" })}
      </p>
      {page.balance !== undefined && (
        <p className="flex justify-between rounded-xl border bg-card px-4 py-3 text-sm">
          <span>
            {formatMessage({
              id: "cvs.balance",
              values: { count: page.balance },
            })}
          </span>
          <span className="text-muted-foreground">
            {formatMessage({
              id: "cvs.balanceAfter",
              values: { count: page.balanceAfter ?? 0 },
            })}
          </span>
        </p>
      )}
      {!page.canAfford && page.balance !== undefined && (
        <Alert>
          <AlertDescription className="flex flex-col gap-3">
            {formatMessage({ id: "cvs.guided.notEnough" })}
            <Link
              to={candidatePaths.credits}
              className={buttonVariants({ variant: "outline" })}
            >
              <WalletIcon aria-hidden="true" />
              {formatMessage({ id: "cvs.topUp" })}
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
        <Button
          size="lg"
          className="w-full md:w-auto md:px-8"
          disabled={!page.canStart}
          onClick={page.start}
        >
          {page.pending && <Spinner />}
          {formatMessage({
            id: "cvs.import.start",
            values: {
              cost: formatMessage({
                id: "cvs.cost",
                values: { count: page.cost },
              }),
            },
          })}
        </Button>
      </AppShellActionBar>
    </section>
  );
}
