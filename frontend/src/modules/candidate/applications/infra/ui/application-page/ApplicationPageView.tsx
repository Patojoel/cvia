import {
  BriefcaseBusinessIcon,
  CalendarClockIcon,
  CheckIcon,
  ChevronRightIcon,
  FileTextIcon,
  SaveIcon,
  SendIcon,
  Trash2Icon,
} from "lucide-react";
import { useId } from "react";
import { Link } from "react-router-dom";

import { MascotFace } from "@/components/mascot";
import { PageLoader } from "@/components/feedback/Loaders";
import {
  AppShellActionBar,
  AppShellHeaderTitle,
  AppShellHero,
} from "@/components/app-shell";
import { Alert, AlertDescription } from "@/components/ui/alert";
import {
  Accordion,
  AccordionContent,
  AccordionItem,
  AccordionTrigger,
} from "@/components/ui/accordion";
import { Button, buttonVariants } from "@/components/ui/button";
import { FieldDescription } from "@/components/ui/field";
import {
  ListGroup,
  ListRow,
  ListRowBody,
  listRowClassName,
} from "@/components/ui/list-group";
import { QueryError } from "@/components/ui/query-error";
import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { Textarea } from "@/components/ui/textarea";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { APPLICATION_STAGES } from "../../../models/Application";
import { DateBlock } from "../components/DateBlock";
import { StageBar } from "../components/StageBar";
import { DeleteApplicationSheet } from "./components/DeleteApplicationSheet";
import { InterviewSheet } from "./components/InterviewSheet";
import {
  useApplicationPage,
  type ApplicationPageBehavior,
} from "./useApplicationPage";

/** UC-091 : une candidature, de son envoi à la réponse. */
export function ApplicationPageView() {
  const { formatMessage } = useI18n();
  const page = useApplicationPage();

  if (page.isLoading)
    return <PageLoader label={formatMessage({ id: "loading.application" })} />;
  if (page.isError || !page.application)
    return (
      <QueryError
        error={page.error}
        onRetry={page.retry}
        isRetrying={page.isRetrying}
      />
    );

  return (
    <section className="flex flex-1 flex-col gap-3">
      <AppShellHeaderTitle>{page.title}</AppShellHeaderTitle>
      <AppShellHero overlap>
        <p className="text-center text-sm md:text-left md:text-muted-foreground">
          {page.sentLine}
        </p>
      </AppShellHero>

      <div className="grid grid-cols-1 gap-3 md:grid-cols-2 md:items-start md:gap-4">
        <div className="flex min-w-0 flex-col gap-3">
          <Progress page={page} />
          {page.errorMessage && (
            <Alert variant="destructive">
              <AlertDescription>{page.errorMessage}</AlertDescription>
            </Alert>
          )}
          {page.isFollowUpDue && (
            <section className="flex flex-col gap-1 rounded-3xl bg-highlight p-4 text-highlight-foreground">
              <h2 className="text-lg leading-tight font-bold">
                {formatMessage({ id: "applications.detail.followUpDue" })}
              </h2>
              <p className="text-sm leading-snug">
                {formatMessage({ id: "applications.detail.followUpText" })}
              </p>
            </section>
          )}
          <Note page={page} />
        </div>

        <div className="flex min-w-0 flex-col gap-3">
          <Messages page={page} />
          <ListGroup>
            <LinkRow
              to={page.offerHref}
              icon={BriefcaseBusinessIcon}
              tone="purple"
              title={formatMessage({ id: "applications.detail.offer" })}
            />
            <LinkRow
              to={page.cvHref}
              icon={FileTextIcon}
              tone="blue"
              title={formatMessage({ id: "applications.detail.cv" })}
            />
            <ListRow
              icon={Trash2Icon}
              tone="destructive"
              title={formatMessage({ id: "applications.detail.delete" })}
              onClick={page.deleteSheet.open}
            />
          </ListGroup>
        </div>
      </div>

      {page.followUpHref && (
        <AppShellActionBar>
          <Link
            to={page.followUpHref}
            className={buttonVariants({
              size: "lg",
              variant: page.isFollowUpDue ? "default" : "outline",
              className: "w-full md:w-auto md:px-8",
            })}
          >
            <SendIcon aria-hidden="true" />
            {formatMessage({ id: "applications.list.followUp" })}
          </Link>
        </AppShellActionBar>
      )}

      <InterviewSheet
        sheet={page.interviewSheet}
        isSaving={page.pending === "step"}
        errorMessage={page.errorMessage}
      />
      <DeleteApplicationSheet
        sheet={page.deleteSheet}
        isDeleting={page.pending === "delete"}
        errorMessage={page.errorMessage}
      />
    </section>
  );
}

type Props = { page: ApplicationPageBehavior };

/** Où en est la candidature : le candidat le note d'un toucher. */
function Progress({ page }: Props) {
  const { formatMessage } = useI18n();
  const titleId = useId();
  if (!page.application) return null;
  const { stage } = page.application;
  return (
    <section className="surface flex flex-col gap-3 p-3 md:p-4">
      <div className="flex min-h-6 items-center justify-between gap-3">
        <h2 id={titleId} className="text-base font-semibold">
          {formatMessage({ id: "applications.detail.where" })}
        </h2>
        {page.pending === "step" && (
          <span role="status" className="flex items-center gap-1.5 text-sm">
            <MascotFace />
            {formatMessage({ id: "loading.save" })}
          </span>
        )}
      </div>
      <StageBar stage={stage} />
      <Tabs
        value={stage}
        onValueChange={(value) => page.chooseStage(String(value))}
      >
        <TabsList aria-labelledby={titleId} className="auto-cols-auto">
          {APPLICATION_STAGES.map((option) => (
            <TabsTrigger
              key={option}
              value={option}
              disabled={page.pending !== null}
              className="px-1.5 text-[0.8125rem]"
            >
              {formatMessage({
                id: `applications.detail.${option === "sent" ? "waiting" : option}`,
              })}
            </TabsTrigger>
          ))}
        </TabsList>
      </Tabs>
      {page.interviewDate && (
        <div className="flex items-center gap-3 rounded-2xl bg-highlight p-3 text-highlight-foreground">
          <DateBlock
            date={page.interviewDate}
            className="bg-highlight-foreground text-white"
          />
          <div className="flex min-w-0 flex-1 flex-col items-start">
            <p className="text-lg leading-tight font-bold">
              {formatMessage({
                id: "applications.list.interviewAt",
                values: { time: page.interviewTime },
              })}
            </p>
            <button
              type="button"
              onClick={page.interviewSheet.open}
              className="inline-flex min-h-11 items-center gap-1.5 rounded-md text-sm font-semibold underline underline-offset-4 outline-none focus-visible:ring-3 focus-visible:ring-ring"
            >
              <CalendarClockIcon aria-hidden="true" className="size-4" />
              {formatMessage({ id: "applications.detail.changeDate" })}
            </button>
          </div>
        </div>
      )}
      <p className="text-sm text-muted-foreground" aria-live="polite">
        {formatMessage({ id: `applications.detail.hint.${stage}` })}
      </p>
    </section>
  );
}

function Note({ page }: Props) {
  const { formatMessage } = useI18n();
  const id = useId();
  const { note } = page;
  return (
    <section className="surface flex flex-col gap-2 p-3 md:p-4">
      <label htmlFor={id} className="text-base font-semibold">
        {formatMessage({ id: "applications.detail.note" })}
      </label>
      <Textarea
        id={id}
        className="min-h-20"
        maxLength={note.max}
        placeholder={formatMessage({
          id: "applications.detail.notePlaceholder",
        })}
        value={note.value}
        onChange={(event) => note.write(event.target.value)}
        aria-describedby={`${id}-hint`}
      />
      <div className="flex min-h-11 items-center justify-between gap-3">
        <FieldDescription id={`${id}-hint`} aria-live="polite">
          {note.isSaved && !note.isChanged ? (
            <span className="inline-flex items-center gap-1.5 text-success">
              <CheckIcon aria-hidden="true" className="size-4" />
              {formatMessage({ id: "applications.detail.noteSaved" })}
            </span>
          ) : (
            formatMessage({ id: "applications.detail.noteHint" })
          )}
        </FieldDescription>
        {note.isChanged && (
          <Button
            pendingLabel={
              page.pending === "note" && formatMessage({ id: "loading.save" })
            }
            variant="secondary"
            disabled={page.pending !== null}
            onClick={note.save}
          >
            <SaveIcon aria-hidden="true" />
            {formatMessage({ id: "applications.detail.saveNote" })}
          </Button>
        )}
      </div>
    </section>
  );
}

/** Les messages partis, repliés : le candidat s'y réfère avant un appel. */
function Messages({ page }: Props) {
  const { formatMessage } = useI18n();
  return (
    <section className="flex flex-col gap-2">
      <h2 className="px-1 text-base font-semibold">
        {formatMessage({ id: "applications.detail.messages" })}
      </h2>
      <Accordion>
        {page.sends.map((send) => (
          <AccordionItem key={send.id} value={send.id}>
            <AccordionTrigger>
              <span className="flex min-w-0 flex-col">
                <span>{send.label}</span>
                <span className="text-[0.8125rem] font-normal text-muted-foreground">
                  {formatMessage({
                    id: `applications.channel.${send.channel}`,
                  })}
                  , {send.date}
                </span>
              </span>
            </AccordionTrigger>
            <AccordionContent className="flex flex-col gap-2">
              <p className="font-medium break-all text-foreground">
                {send.recipient ||
                  (send.channel === "whatsapp"
                    ? formatMessage({ id: "applications.detail.noRecipient" })
                    : "")}
              </p>
              {send.subject && (
                <p className="font-semibold text-foreground">{send.subject}</p>
              )}
              <p className="wrap-break-word whitespace-pre-line">{send.body}</p>
            </AccordionContent>
          </AccordionItem>
        ))}
      </Accordion>
    </section>
  );
}

function LinkRow({
  to,
  icon,
  tone,
  title,
}: {
  to: string;
  icon: typeof FileTextIcon;
  tone: "blue" | "purple";
  title: string;
}) {
  return (
    <li className="not-last:border-b">
      <Link to={to} className={listRowClassName}>
        <ListRowBody
          icon={icon}
          iconTone={tone}
          title={title}
          trailing={
            <ChevronRightIcon
              aria-hidden="true"
              className="size-5 shrink-0 text-muted-foreground"
            />
          }
        />
      </Link>
    </li>
  );
}
