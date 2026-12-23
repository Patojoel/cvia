import {
  CheckIcon,
  CoinsIcon,
  CopyIcon,
  DownloadIcon,
  HistoryIcon,
  MailIcon,
  PencilLineIcon,
  RotateCcwIcon,
  Share2Icon,
  SlidersHorizontalIcon,
  XIcon,
} from "lucide-react";
import { useId } from "react";
import { Link } from "react-router-dom";

import { AppShellActionBar } from "@/components/app-shell";
import { CoverLetterIllustration } from "@/components/illustrations";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button, buttonVariants } from "@/components/ui/button";
import { Field, FieldDescription, FieldLabel } from "@/components/ui/field";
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
import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { Textarea } from "@/components/ui/textarea";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { LETTER_TONES } from "../../../models/CoverLetter";
import { useLetterPage, type LetterPageBehavior } from "./useLetterPage";

/** UC-062 : la lettre de motivation d'un CV adapté, de sa demande à son envoi. */
export function LetterPageView() {
  const { formatMessage } = useI18n();
  const page = useLetterPage();

  if (page.isLoading)
    return (
      <section className="flex flex-col gap-4">
        <Skeleton className="h-8 w-2/3" />
        <Skeleton className="h-80 w-full rounded-xl" />
      </section>
    );

  if (page.isError)
    return (
      <QueryError
        error={page.loadError}
        onRetry={page.retry}
        isRetrying={page.isRetrying}
      />
    );

  return (
    <section className="flex flex-col gap-4">
      <div className="flex flex-col gap-1">
        <h1 className="text-xl">{formatMessage({ id: "cvs.letter.title" })}</h1>
        <Link
          to={page.cvHref}
          className="text-sm text-muted-foreground underline"
        >
          {page.cvTitle}
        </Link>
      </div>

      {page.hasNoLetter ? (
        <NoLetter page={page} />
      ) : page.isWriting ? (
        <Writing />
      ) : page.body === null ? (
        <Failed page={page} />
      ) : (
        <Ready page={page} body={page.body} />
      )}

      <RequestSheet page={page} />
      <VersionsSheet page={page} />
    </section>
  );
}

function NoLetter({ page }: { page: LetterPageBehavior }) {
  const { formatMessage } = useI18n();
  return (
    <div className="flex flex-col items-center gap-3 py-4 text-center">
      <CoverLetterIllustration />
      <h2 className="text-base font-medium">
        {formatMessage({ id: "cvs.letter.empty.title" })}
      </h2>
      <p className="text-sm text-muted-foreground">
        {formatMessage({ id: "cvs.letter.empty.text" })}
      </p>
      <AppShellActionBar>
        <Button
          size="lg"
          className="w-full md:w-auto md:px-8"
          disabled={!page.cvReady}
          onClick={page.requestSheet.open}
        >
          <MailIcon aria-hidden="true" />
          {formatMessage({
            id: "cvs.letter.write",
            values: { count: page.requestSheet.cost },
          })}
        </Button>
      </AppShellActionBar>
    </div>
  );
}

function Writing() {
  const { formatMessage } = useI18n();
  return (
    <div className="flex flex-col items-center gap-4 py-6 text-center">
      <CoverLetterIllustration />
      <Spinner className="size-8" />
      <h2 className="text-base font-medium" aria-live="polite">
        {formatMessage({ id: "cvs.letter.writing.title" })}
      </h2>
      <p className="text-sm text-muted-foreground">
        {formatMessage({ id: "cvs.letter.writing.text" })}
      </p>
    </div>
  );
}

function Failed({ page }: { page: LetterPageBehavior }) {
  const { formatMessage } = useI18n();
  return (
    <div className="flex flex-col gap-4">
      <Alert variant="destructive">
        <AlertDescription>{page.failure}</AlertDescription>
      </Alert>
      <p className="text-center text-sm text-muted-foreground">
        {formatMessage({ id: "cvs.letter.failed.refund" })}
      </p>
      <AppShellActionBar>
        <Button
          size="lg"
          className="w-full md:w-auto md:px-8"
          onClick={page.requestSheet.open}
        >
          <RotateCcwIcon aria-hidden="true" />
          {formatMessage({ id: "cvs.letter.failed.retry" })}
        </Button>
      </AppShellActionBar>
    </div>
  );
}

function Ready({ page, body }: { page: LetterPageBehavior; body: string }) {
  const { formatMessage } = useI18n();
  const textId = useId();
  const busy = page.pending !== null;

  return (
    <div className="flex flex-col gap-4">
      {page.failure && (
        <Alert variant="destructive">
          <AlertDescription>
            {page.failure} {formatMessage({ id: "cvs.letter.failed.kept" })}
          </AlertDescription>
        </Alert>
      )}

      <p className="text-sm text-muted-foreground">
        {formatMessage({
          id: "cvs.letter.meta",
          values: {
            tone: formatMessage({ id: `cvs.letter.tone.${page.letterTone}` }),
            date: page.updatedOn,
          },
        })}
      </p>

      {page.edit.isEditing ? (
        <form
          className="flex flex-col gap-3"
          onSubmit={(event) => {
            event.preventDefault();
            page.edit.save();
          }}
        >
          <Field>
            <FieldLabel htmlFor={textId}>
              {formatMessage({ id: "cvs.letter.editLabel" })}
            </FieldLabel>
            <Textarea
              id={textId}
              value={page.edit.draft}
              rows={16}
              maxLength={page.edit.max}
              onChange={(event) => page.edit.change(event.target.value)}
              aria-invalid={!page.edit.isValid}
            />
            <FieldDescription>
              {formatMessage({
                id: "cvs.letter.editHint",
                values: { count: page.edit.draft.length, max: page.edit.max },
              })}
            </FieldDescription>
          </Field>
          {page.errorMessage && (
            <Alert variant="destructive">
              <AlertDescription>{page.errorMessage}</AlertDescription>
            </Alert>
          )}
          <div className="grid grid-cols-2 gap-2">
            <Button
              type="button"
              size="lg"
              variant="outline"
              onClick={page.edit.cancel}
            >
              <XIcon aria-hidden="true" />
              {formatMessage({ id: "cvs.letter.editCancel" })}
            </Button>
            <Button
              type="submit"
              size="lg"
              disabled={!page.edit.isValid || !page.edit.isChanged || busy}
            >
              <CheckIcon aria-hidden="true" />
              {formatMessage({ id: "cvs.letter.editSave" })}
            </Button>
          </div>
        </form>
      ) : (
        <>
          <article className="rounded-xl border bg-card p-4 text-sm leading-relaxed whitespace-pre-line">
            {body}
          </article>

          <div className="grid grid-cols-3 gap-2">
            <ActionButton
              icon={<PencilLineIcon aria-hidden="true" />}
              label={formatMessage({ id: "cvs.letter.edit" })}
              onClick={page.edit.start}
              disabled={busy}
            />
            <ActionButton
              icon={
                page.copied ? (
                  <CheckIcon aria-hidden="true" />
                ) : (
                  <CopyIcon aria-hidden="true" />
                )
              }
              label={formatMessage({
                id: page.copied ? "cvs.letter.copied" : "cvs.letter.copy",
              })}
              onClick={page.copy}
              disabled={busy}
            />
            {page.shareHref && (
              <a
                href={page.shareHref}
                target="_blank"
                rel="noopener noreferrer"
                className={buttonVariants({
                  variant: "outline",
                  size: "lg",
                  className: "h-auto flex-col py-2",
                })}
              >
                <Share2Icon aria-hidden="true" />
                {formatMessage({ id: "cvs.letter.whatsapp" })}
              </a>
            )}
            <ActionButton
              icon={<SlidersHorizontalIcon aria-hidden="true" />}
              label={formatMessage({ id: "cvs.letter.changeTone" })}
              onClick={page.requestSheet.open}
              disabled={busy}
            />
            <ActionButton
              icon={<HistoryIcon aria-hidden="true" />}
              label={formatMessage({ id: "cvs.letter.versions" })}
              onClick={page.versionsSheet.open}
              disabled={busy}
            />
          </div>

          {page.errorMessage && (
            <Alert variant="destructive">
              <AlertDescription>{page.errorMessage}</AlertDescription>
            </Alert>
          )}

          <AppShellActionBar>
            <div className="flex w-full flex-col gap-2 md:flex-row md:justify-end">
              <Button
                size="lg"
                variant="outline"
                disabled={busy}
                onClick={page.downloadWord}
              >
                <DownloadIcon aria-hidden="true" />
                {formatMessage({ id: "cvs.letter.word" })}
              </Button>
              <Button size="lg" disabled={busy} onClick={page.downloadPdf}>
                <DownloadIcon aria-hidden="true" />
                {formatMessage({ id: "cvs.letter.pdf" })}
              </Button>
            </div>
          </AppShellActionBar>
        </>
      )}
    </div>
  );
}

function ActionButton({
  icon,
  label,
  onClick,
  disabled,
}: {
  icon: React.ReactNode;
  label: string;
  onClick: () => void;
  disabled: boolean;
}) {
  return (
    <Button
      variant="outline"
      size="lg"
      className="h-auto flex-col py-2"
      onClick={onClick}
      disabled={disabled}
    >
      {icon}
      {label}
    </Button>
  );
}

function RequestSheet({ page }: { page: LetterPageBehavior }) {
  const { formatMessage } = useI18n();
  const sheet = page.requestSheet;
  return (
    <Sheet open={sheet.isOpen} onOpenChange={sheet.setOpen}>
      <SheetContent side="bottom" className="mx-auto max-w-2xl rounded-t-2xl">
        <SheetHeader>
          <SheetTitle>
            {formatMessage({
              id: page.body
                ? "cvs.letter.rewriteTitle"
                : "cvs.letter.requestTitle",
            })}
          </SheetTitle>
          <SheetDescription>
            {formatMessage({
              id: page.body
                ? "cvs.letter.rewriteText"
                : "cvs.letter.requestText",
            })}
          </SheetDescription>
        </SheetHeader>
        <div className="flex flex-col gap-3 px-4 pb-6">
          <span id="letter-tone" className="text-sm">
            {formatMessage({ id: "cvs.letter.tone" })}
          </span>
          <Tabs
            value={sheet.tone}
            onValueChange={(value) => sheet.chooseTone(String(value))}
          >
            <TabsList aria-labelledby="letter-tone" className="w-full">
              {LETTER_TONES.map((tone) => (
                <TabsTrigger key={tone} value={tone}>
                  {formatMessage({ id: `cvs.letter.tone.${tone}` })}
                </TabsTrigger>
              ))}
            </TabsList>
          </Tabs>
          <p className="text-sm text-muted-foreground">
            {formatMessage({ id: `cvs.letter.toneHint.${sheet.tone}` })}
          </p>
          {page.errorMessage && (
            <Alert variant="destructive">
              <AlertDescription>{page.errorMessage}</AlertDescription>
            </Alert>
          )}
          {sheet.canAfford ? (
            <Button
              size="lg"
              disabled={page.pending === "request"}
              onClick={sheet.confirm}
              aria-describedby="letter-balance"
            >
              {page.pending === "request" ? (
                <Spinner />
              ) : (
                <MailIcon aria-hidden="true" />
              )}
              {formatMessage({
                id: "cvs.letter.write",
                values: { count: sheet.cost },
              })}
            </Button>
          ) : (
            <Link
              to={sheet.creditsHref}
              className={buttonVariants({ size: "lg" })}
              aria-describedby="letter-balance"
            >
              <CoinsIcon aria-hidden="true" />
              {formatMessage({ id: "cvs.tailor.topUp" })}
            </Link>
          )}
          {sheet.balance !== null && (
            <p
              id="letter-balance"
              className="text-center text-xs text-muted-foreground"
            >
              {formatMessage({
                id: sheet.canAfford
                  ? "cvs.tailor.balance"
                  : "cvs.tailor.notEnough",
                values: { balance: sheet.balance, cost: sheet.cost },
              })}
            </p>
          )}
        </div>
      </SheetContent>
    </Sheet>
  );
}

function VersionsSheet({ page }: { page: LetterPageBehavior }) {
  const { formatMessage } = useI18n();
  const sheet = page.versionsSheet;
  return (
    <Sheet open={sheet.isOpen} onOpenChange={sheet.setOpen}>
      <SheetContent side="bottom" className="mx-auto max-w-2xl rounded-t-2xl">
        <SheetHeader>
          <SheetTitle>
            {formatMessage({ id: "cvs.versions.letterTitle" })}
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
                    {row.tone &&
                      ` · ${formatMessage({ id: `cvs.letter.tone.${row.tone}` })}`}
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
