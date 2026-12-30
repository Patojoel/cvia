import {
  CheckIcon,
  CopyIcon,
  DownloadIcon,
  FileTextIcon,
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

import { ActionError } from "@/components/feedback/ActionError";
import { Mascot } from "@/components/mascot";
import {
  PageLoader,
  BlockLoader,
  TaskLoader,
} from "@/components/feedback/Loaders";
import {
  AppShellActionBar,
  AppShellHeaderTitle,
  AppShellHero,
} from "@/components/app-shell";
import { CoverLetterIllustration } from "@/components/illustrations";
import { Button } from "@/components/ui/button";
import { Field, FieldDescription, FieldLabel } from "@/components/ui/field";
import { QueryError } from "@/components/ui/query-error";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
} from "@/components/ui/sheet";
import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { Textarea } from "@/components/ui/textarea";
import { Tile, TileGrid } from "@/components/ui/tile-grid";
import { ResumeApplyLink } from "@/modules/candidate/applications/infra/ui/components/ResumeApplyLink";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { CreditPrice } from "@/modules/candidate/credits/infra/ui/credit-price/CreditPrice";
import { useCreditPrice } from "@/modules/candidate/credits/infra/ui/credit-price/useCreditPrice";
import { TopUpAction } from "@/modules/candidate/credits/infra/ui/top-up/TopUpAction";

import { LETTER_TONES } from "../../../models/CoverLetter";
import { PaidRetry } from "../components/PaidRetry";
import { useLetterPage, type LetterPageBehavior } from "./useLetterPage";

/** UC-062 : la lettre de motivation d'un CV adapté, de sa demande à son envoi. */
export function LetterPageView() {
  const { formatMessage } = useI18n();
  const page = useLetterPage();

  if (page.isLoading)
    return <PageLoader label={formatMessage({ id: "loading.letterOpen" })} />;

  if (page.isError)
    return (
      <QueryError
        error={page.loadError}
        onRetry={page.retry}
        isRetrying={page.isRetrying}
      />
    );

  return (
    <section className="flex flex-1 flex-col gap-3">
      <AppShellHeaderTitle>
        {formatMessage({ id: "cvs.letter.title" })}
      </AppShellHeaderTitle>
      <AppShellHero overlap={page.isReady && !page.edit.isEditing}>
        <p className="text-center text-sm md:text-left md:text-muted-foreground">
          {page.isReady
            ? formatMessage({
                id: "cvs.letter.meta",
                values: {
                  tone: formatMessage({
                    id: `cvs.letter.tone.${page.letterTone}`,
                  }),
                  date: page.updatedOn,
                },
              })
            : page.cvTitle}
        </p>
      </AppShellHero>

      <ResumeApplyLink />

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
    <div className="flex flex-1 flex-col items-center gap-3 py-4 text-center">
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
          {formatMessage({ id: "cvs.letter.write" })}
          <CreditPrice cost={page.requestSheet.cost} />
        </Button>
      </AppShellActionBar>
    </div>
  );
}

function Writing() {
  const { formatMessage } = useI18n();
  return (
    <TaskLoader
      mood="write"
      label={formatMessage({ id: "cvs.letter.writing.title" })}
      hint={formatMessage({ id: "cvs.letter.writing.text" })}
    />
  );
}

function Failed({ page }: { page: LetterPageBehavior }) {
  const { formatMessage } = useI18n();
  return (
    <div className="flex flex-1 flex-col gap-3">
      <Mascot mood="sorry" className="mx-auto w-32" />
      {/* Un seul message ; la feuille ouverte montre elle-même son refus. */}
      <ActionError
        message={
          (!page.requestSheet.isOpen && page.errorMessage) || page.failure
        }
      />
      <p className="text-center text-sm text-muted-foreground">
        {formatMessage({ id: "cvs.letter.failed.refund" })}
      </p>
      <AppShellActionBar>
        <div className="flex w-full flex-col gap-2 md:w-auto md:flex-row">
          <PaidRetry
            cost={page.writeAgain.cost}
            sending={page.writeAgain.sending}
            onRetry={page.writeAgain.run}
            className="md:w-auto md:px-8"
          />
          <Button
            size="lg"
            variant="outline"
            className="w-full md:w-auto md:px-8"
            onClick={page.requestSheet.open}
          >
            <SlidersHorizontalIcon aria-hidden="true" />
            {formatMessage({ id: "cvs.letter.changeTone" })}
          </Button>
        </div>
      </AppShellActionBar>
    </div>
  );
}

function Ready({ page, body }: { page: LetterPageBehavior; body: string }) {
  const { formatMessage } = useI18n();
  const creditPrice = useCreditPrice();
  const textId = useId();
  const busy = page.pending !== null;

  return (
    <div className="flex flex-1 flex-col gap-3">
      {page.failure && (
        <>
          <ActionError
            message={`${page.failure} ${formatMessage({ id: "cvs.letter.failed.kept" })}`}
          />
          <PaidRetry
            cost={page.writeAgain.cost}
            sending={page.writeAgain.sending}
            onRetry={page.writeAgain.run}
          />
        </>
      )}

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
          <ActionError message={page.errorMessage} onRetry={page.retryAction} />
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
              pendingLabel={
                page.pending === "save" && formatMessage({ id: "loading.save" })
              }
            >
              <CheckIcon aria-hidden="true" />
              {formatMessage({ id: "cvs.letter.editSave" })}
            </Button>
          </div>
        </form>
      ) : (
        <>
          <article className="surface p-4 text-sm leading-relaxed break-words whitespace-pre-line">
            {body}
          </article>

          <TileGrid>
            <Tile
              icon={PencilLineIcon}
              tone="blue"
              label={formatMessage({ id: "cvs.letter.edit" })}
              onClick={page.edit.start}
              disabled={busy}
            />
            <Tile
              icon={page.copied ? CheckIcon : CopyIcon}
              tone="teal"
              label={formatMessage({
                id: page.copied ? "cvs.letter.copied" : "cvs.letter.copy",
              })}
              onClick={page.copy}
              disabled={busy}
            />
            {page.shareHref && (
              <Tile
                icon={Share2Icon}
                tone="green"
                label={formatMessage({ id: "cvs.letter.whatsapp" })}
                render={
                  <a
                    href={page.shareHref}
                    target="_blank"
                    rel="noopener noreferrer"
                  />
                }
              />
            )}
            <Tile
              icon={SlidersHorizontalIcon}
              tone="orange"
              label={formatMessage({ id: "cvs.letter.changeTone" })}
              detail={creditPrice(page.requestSheet.cost).label}
              onClick={page.requestSheet.open}
              disabled={busy}
            />
            <Tile
              icon={HistoryIcon}
              tone="purple"
              label={formatMessage({ id: "cvs.letter.versions" })}
              onClick={page.versionsSheet.open}
              disabled={busy}
            />
            <Tile
              icon={FileTextIcon}
              tone="pink"
              label={formatMessage({ id: "cvs.letter.seeCv" })}
              render={<Link to={page.cvHref} />}
            />
          </TileGrid>

          <ActionError message={page.errorMessage} onRetry={page.retryAction} />

          <AppShellActionBar>
            <div className="flex w-full gap-2 md:justify-end">
              <Button
                pendingLabel={
                  page.pending === "docx" &&
                  formatMessage({ id: "loading.word" })
                }
                size="lg"
                variant="outline"
                className="w-24 md:w-auto"
                disabled={busy}
                onClick={page.downloadWord}
              >
                {formatMessage({ id: "cvs.letter.word" })}
              </Button>
              <Button
                pendingLabel={
                  page.pending === "pdf" && formatMessage({ id: "loading.pdf" })
                }
                className="min-w-0 flex-1 px-3 md:flex-none md:px-6"
                size="lg"
                disabled={busy}
                onClick={page.downloadPdf}
              >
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
          <ActionError message={page.errorMessage} onRetry={page.retryAction} />
          {sheet.canAfford ? (
            <Button
              pendingLabel={
                page.pending === "request" &&
                formatMessage({ id: "loading.letter" })
              }
              size="lg"
              disabled={page.pending === "request"}
              onClick={sheet.confirm}
              aria-describedby="letter-balance"
            >
              <MailIcon aria-hidden="true" />
              {formatMessage({ id: "cvs.letter.write" })}
              <CreditPrice cost={sheet.cost} />
            </Button>
          ) : (
            <TopUpAction aria-describedby="letter-balance" />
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
          {sheet.isLoading && (
            <BlockLoader label={formatMessage({ id: "loading.versions" })} />
          )}
          <ActionError message={page.errorMessage} onRetry={page.retryAction} />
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
                    pendingLabel={
                      sheet.restoringId === row.id &&
                      formatMessage({ id: "loading.restore" })
                    }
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
