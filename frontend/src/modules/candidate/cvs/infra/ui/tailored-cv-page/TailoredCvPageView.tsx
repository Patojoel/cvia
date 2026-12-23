import {
  CopyIcon,
  DownloadIcon,
  FileTextIcon,
  HistoryIcon,
  MailIcon,
  PencilLineIcon,
  RotateCcwIcon,
  SquarePenIcon,
  SaveIcon,
  Trash2Icon,
  XIcon,
} from "lucide-react";
import { useId } from "react";
import { Link } from "react-router-dom";

import { AppShellActionBar } from "@/components/app-shell";
import { TailorCvIllustration } from "@/components/illustrations";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button, buttonVariants } from "@/components/ui/button";
import { Field, FieldDescription, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { QueryError } from "@/components/ui/query-error";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
} from "@/components/ui/sheet";
import { Skeleton } from "@/components/ui/skeleton";
import { Spinner } from "@/components/ui/spinner";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { CvPaper } from "@/modules/candidate/documents/infra/ui/components/CvPaper";

import { PushToGlobalSheetView } from "../push-to-global/PushToGlobalSheetView";

import {
  useTailoredCvPage,
  type TailoredCvPageBehavior,
} from "./useTailoredCvPage";

/** E11, E12 : le CV adapté, de sa génération à son téléchargement. */
export function TailoredCvPageView() {
  const { formatMessage } = useI18n();
  const page = useTailoredCvPage();

  if (page.isLoading)
    return (
      <section className="flex flex-col gap-4">
        <Skeleton className="h-8 w-2/3" />
        <Skeleton className="aspect-[595/842] w-full rounded-xl" />
      </section>
    );

  if (page.isError)
    return (
      <QueryError
        error={page.error}
        onRetry={page.retry}
        isRetrying={page.isRetrying}
      />
    );

  if (page.isGenerating)
    return (
      <section className="flex flex-col items-center gap-4 py-6 text-center">
        <TailorCvIllustration />
        <Spinner className="size-8" />
        <h1 className="text-xl" aria-live="polite">
          {formatMessage({ id: "cvs.tailored.generating.title" })}
        </h1>
        <p className="text-sm text-muted-foreground">
          {formatMessage({ id: "cvs.tailored.generating.text" })}
        </p>
      </section>
    );

  if (page.failure !== null)
    return (
      <section className="flex flex-col gap-4 py-6">
        <h1 className="text-center text-xl">
          {formatMessage({ id: "cvs.tailored.failed.title" })}
        </h1>
        <Alert variant="destructive">
          <AlertDescription>{page.failure}</AlertDescription>
        </Alert>
        <p className="text-center text-sm text-muted-foreground">
          {formatMessage({ id: "cvs.tailored.failed.refund" })}
        </p>
        <AppShellActionBar>
          <Link
            to={page.offerHref}
            className={buttonVariants({
              size: "lg",
              className: "w-full md:w-auto md:px-8",
            })}
          >
            <FileTextIcon aria-hidden="true" />
            {formatMessage({ id: "cvs.tailored.failed.back" })}
          </Link>
        </AppShellActionBar>
      </section>
    );

  if (!page.cv || !page.document) return null;

  return (
    <section className="flex flex-col gap-4">
      <div className="flex flex-col gap-1">
        <h1 className="text-xl">{page.cv.title}</h1>
        <p className="text-sm text-muted-foreground">
          {formatMessage({
            id: "cvs.tailored.createdOn",
            values: { date: page.createdOn },
          })}
        </p>
      </div>

      <div className="grid grid-cols-1 gap-4 md:grid-cols-[minmax(0,1fr)_20rem] md:items-start">
        {page.paper.options ? (
          <CvPaper
            document={page.document}
            options={page.paper.options}
            style={page.paper.style}
            photoVersion={page.paper.photoVersion}
            label={formatMessage({ id: "cvs.tailored.previewLabel" })}
          />
        ) : (
          <Skeleton className="aspect-[595/842] w-full" />
        )}

        <div className="flex flex-col gap-3">
          <Scores page={page} />
          <Actions page={page} />
          {page.errorMessage && (
            <Alert variant="destructive">
              <AlertDescription>{page.errorMessage}</AlertDescription>
            </Alert>
          )}
        </div>
      </div>

      <AppShellActionBar>
        <div className="flex w-full flex-col gap-2 md:flex-row md:justify-end">
          <Button
            size="lg"
            variant="outline"
            disabled={page.pending !== null}
            onClick={page.downloadWord}
          >
            <DownloadIcon aria-hidden="true" />
            {formatMessage({ id: "cvs.tailored.word" })}
          </Button>
          <Button
            size="lg"
            disabled={page.pending !== null}
            onClick={page.downloadPdf}
          >
            <DownloadIcon aria-hidden="true" />
            {formatMessage({ id: "cvs.tailored.pdf" })}
          </Button>
        </div>
      </AppShellActionBar>

      <RenameSheet rename={page.rename} pending={page.pending === "rename"} />
      <DeleteSheet
        remove={page.remove}
        pending={page.pending === "delete"}
        errorMessage={page.errorMessage}
      />
      <VersionsSheet page={page} />
      <PushToGlobalSheetView push={page.push} />
    </section>
  );
}

function Scores({ page }: { page: TailoredCvPageBehavior }) {
  const { formatMessage } = useI18n();
  return (
    <div className="flex flex-col gap-3 rounded-xl border bg-card p-4">
      <h2 className="text-base font-medium">
        {formatMessage({ id: "cvs.tailored.scoreTitle" })}
      </h2>
      <dl className="grid grid-cols-2 gap-3 text-center">
        <div className="rounded-xl bg-muted px-3 py-2">
          <dt className="text-xs text-muted-foreground">
            {formatMessage({ id: "cvs.tailored.scoreBefore" })}
          </dt>
          <dd className="text-2xl font-semibold">{page.scoreBefore ?? 0}</dd>
        </div>
        <div className="rounded-xl bg-muted px-3 py-2">
          <dt className="text-xs text-muted-foreground">
            {formatMessage({ id: "cvs.tailored.scoreAfter" })}
          </dt>
          <dd className="text-2xl font-semibold">{page.scoreAfter ?? 0}</dd>
        </div>
      </dl>
      {page.gain > 0 && (
        <p className="text-sm">
          {formatMessage({
            id: "cvs.tailored.gain",
            values: { gain: page.gain },
          })}
        </p>
      )}
      {page.missing.length > 0 && (
        <div className="flex flex-col gap-1">
          <p className="text-sm font-medium">
            {formatMessage({ id: "cvs.tailored.missingTitle" })}
          </p>
          <ul className="flex flex-wrap gap-1.5">
            {page.missing.map((skill) => (
              <li key={skill} className="rounded-md border px-2 py-1 text-sm">
                {skill}
              </li>
            ))}
          </ul>
          <p className="text-xs text-muted-foreground">
            {formatMessage({ id: "cvs.tailored.missingHint" })}
          </p>
        </div>
      )}
    </div>
  );
}

function Actions({ page }: { page: TailoredCvPageBehavior }) {
  const { formatMessage } = useI18n();
  const tile = buttonVariants({
    variant: "outline",
    size: "lg",
    className: "h-auto flex-col py-2",
  });
  return (
    <div className="grid grid-cols-3 gap-2">
      <Link to={page.editHref} className={tile}>
        <SquarePenIcon aria-hidden="true" />
        {formatMessage({ id: "cvs.tailored.edit" })}
      </Link>
      <Link to={page.letterHref} className={tile}>
        <MailIcon aria-hidden="true" />
        {formatMessage({ id: "cvs.tailored.letter" })}
      </Link>
      <Button
        variant="outline"
        size="lg"
        className="h-auto flex-col py-2"
        onClick={page.versions.open}
        disabled={page.pending !== null}
      >
        <HistoryIcon aria-hidden="true" />
        {formatMessage({ id: "cvs.tailored.versions" })}
      </Button>
      <Button
        variant="outline"
        size="lg"
        className="h-auto flex-col py-2"
        onClick={page.rename.open}
        disabled={page.pending !== null}
      >
        <PencilLineIcon aria-hidden="true" />
        {formatMessage({ id: "cvs.tailored.rename" })}
      </Button>
      <Button
        variant="outline"
        size="lg"
        className="h-auto flex-col py-2"
        onClick={page.duplicate}
        disabled={page.pending !== null}
      >
        <CopyIcon aria-hidden="true" />
        {formatMessage({ id: "cvs.tailored.duplicate" })}
      </Button>
      <Button
        variant="outline"
        size="lg"
        className="h-auto flex-col py-2 text-destructive"
        onClick={page.remove.open}
        disabled={page.pending !== null}
      >
        <Trash2Icon aria-hidden="true" />
        {formatMessage({ id: "cvs.tailored.delete" })}
      </Button>
    </div>
  );
}

function RenameSheet({
  rename,
  pending,
}: {
  rename: TailoredCvPageBehavior["rename"];
  pending: boolean;
}) {
  const { formatMessage } = useI18n();
  const inputId = useId();
  return (
    <Sheet open={rename.isOpen} onOpenChange={rename.setOpen}>
      <SheetContent side="bottom" className="mx-auto max-w-2xl rounded-t-2xl">
        <SheetHeader>
          <SheetTitle>
            {formatMessage({ id: "cvs.tailored.renameTitle" })}
          </SheetTitle>
          <SheetDescription>
            {formatMessage({ id: "cvs.tailored.renameText" })}
          </SheetDescription>
        </SheetHeader>
        <form
          className="flex flex-col gap-3 px-4 pb-6"
          onSubmit={(event) => {
            event.preventDefault();
            rename.confirm();
          }}
        >
          <Field>
            <FieldLabel htmlFor={inputId}>
              {formatMessage({ id: "cvs.tailored.titleLabel" })}
            </FieldLabel>
            <Input
              id={inputId}
              value={rename.title}
              maxLength={rename.max}
              onChange={(event) => rename.setTitle(event.target.value)}
              aria-invalid={!rename.isValid}
            />
            <FieldDescription>
              {formatMessage({
                id: "cvs.tailored.titleHint",
                values: { max: rename.max },
              })}
            </FieldDescription>
          </Field>
          <Button type="submit" size="lg" disabled={!rename.isValid || pending}>
            <SaveIcon aria-hidden="true" />
            {formatMessage({ id: "cvs.tailored.renameConfirm" })}
          </Button>
        </form>
      </SheetContent>
    </Sheet>
  );
}

function DeleteSheet({
  remove,
  pending,
  errorMessage,
}: {
  remove: TailoredCvPageBehavior["remove"];
  pending: boolean;
  errorMessage: string | null;
}) {
  const { formatMessage } = useI18n();
  return (
    <Sheet open={remove.isOpen} onOpenChange={remove.setOpen}>
      <SheetContent side="bottom" className="mx-auto max-w-2xl rounded-t-2xl">
        <SheetHeader>
          <SheetTitle>
            {formatMessage({ id: "cvs.tailored.deleteTitle" })}
          </SheetTitle>
          <SheetDescription>
            {formatMessage({ id: "cvs.tailored.deleteText" })}
          </SheetDescription>
        </SheetHeader>
        <div className="flex flex-col gap-3 px-4 pb-6">
          {errorMessage && (
            <Alert variant="destructive">
              <AlertDescription>{errorMessage}</AlertDescription>
            </Alert>
          )}
          <Button
            type="button"
            size="lg"
            variant="destructive"
            disabled={pending}
            onClick={remove.confirm}
          >
            <Trash2Icon aria-hidden="true" />
            {formatMessage({ id: "cvs.tailored.deleteConfirm" })}
          </Button>
          <Button
            type="button"
            size="lg"
            variant="outline"
            onClick={() => remove.setOpen(false)}
          >
            <XIcon aria-hidden="true" />
            {formatMessage({ id: "cvs.tailored.deleteCancel" })}
          </Button>
        </div>
      </SheetContent>
    </Sheet>
  );
}

function VersionsSheet({ page }: { page: TailoredCvPageBehavior }) {
  const { formatMessage } = useI18n();
  const sheet = page.versions;
  return (
    <Sheet open={sheet.isOpen} onOpenChange={sheet.setOpen}>
      <SheetContent side="bottom" className="mx-auto max-w-2xl rounded-t-2xl">
        <SheetHeader>
          <SheetTitle>
            {formatMessage({ id: "cvs.versions.cvTitle" })}
          </SheetTitle>
          <SheetDescription>
            {formatMessage({ id: "cvs.versions.text" })}
          </SheetDescription>
        </SheetHeader>
        <div className="flex max-h-[60vh] flex-col gap-2 overflow-y-auto px-4 pb-6">
          {sheet.isLoading && <Skeleton className="h-14 w-full" />}
          {page.errorMessage && (
            <Alert variant="destructive">
              <AlertDescription>{page.errorMessage}</AlertDescription>
            </Alert>
          )}
          <ul className="flex flex-col divide-y rounded-xl border">
            {sheet.rows.map((row, index) => (
              <li
                key={row.id}
                className="flex min-h-14 items-center gap-3 px-3 py-2"
              >
                <HistoryIcon
                  className="size-5 shrink-0 text-muted-foreground"
                  aria-hidden="true"
                />
                <span className="flex flex-1 flex-col text-sm">
                  <span className="font-medium">
                    {formatMessage({ id: `cvs.versions.reason.${row.reason}` })}
                  </span>
                  <span className="text-muted-foreground">
                    {index === 0
                      ? formatMessage({
                          id: "cvs.versions.current",
                          values: { date: row.date },
                        })
                      : row.date}
                  </span>
                </span>
                {row.canRestore && (
                  <Button
                    variant="outline"
                    disabled={page.pending !== null}
                    onClick={() => sheet.restore(row.id)}
                  >
                    <RotateCcwIcon aria-hidden="true" />
                    {formatMessage({ id: "cvs.versions.restore" })}
                  </Button>
                )}
              </li>
            ))}
          </ul>
        </div>
      </SheetContent>
    </Sheet>
  );
}
