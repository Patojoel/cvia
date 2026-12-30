import {
  CheckIcon,
  CopyIcon,
  DownloadIcon,
  ExternalLinkIcon,
  FileTextIcon,
  PaperclipIcon,
  SendIcon,
} from "lucide-react";
import { useCallback, type ReactNode } from "react";

import { ActionError } from "@/components/feedback/ActionError";
import { Button, buttonVariants } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import type { ApplyFlowBehavior } from "../useApplyFlow";
import { ApplyScreen, quietAction, StepLayout } from "./ApplyScreen";
import { useSendStep, type SendStepBehavior } from "./useSendStep";

export function SendStepView({ flow }: { flow: ApplyFlowBehavior }) {
  const { formatMessage } = useI18n();
  const send = useSendStep(flow);
  return (
    <ApplyScreen header={flow.header} actions={<Actions send={send} />}>
      <StepLayout
        title={formatMessage({ id: "applications.apply.send.title" })}
        hint={formatMessage({ id: "applications.apply.send.hint" })}
        aside={
          <p className="surface p-3 text-sm break-words">
            {send.recipient
              ? formatMessage({
                  id: "applications.apply.send.recipient",
                  values: { recipient: send.recipient },
                })
              : formatMessage({ id: "applications.apply.send.contactLater" })}
          </p>
        }
      >
        <ol className="flex flex-col gap-2.5">
          <DownloadGesture send={send} />
          <OpenGesture send={send} />
          <JoinGesture send={send} />
        </ol>
      </StepLayout>
    </ApplyScreen>
  );
}

type Props = { send: SendStepBehavior };

/** Un geste numéroté : fait (coché), en cours (mis en avant), ou à venir. */
function Gesture({
  number,
  title,
  isDone,
  isCurrent,
  children,
}: {
  number: number;
  title: string;
  isDone: boolean;
  isCurrent: boolean;
  children?: ReactNode;
}) {
  const { formatMessage } = useI18n();
  // Au retour de l'e-mail ou de WhatsApp, le geste à faire est sous les yeux.
  const reveal = useCallback(
    (element: HTMLLIElement | null) => {
      if (isCurrent && number > 1)
        element?.scrollIntoView({ block: "nearest" });
    },
    [isCurrent, number],
  );
  return (
    <li
      ref={reveal}
      aria-current={isCurrent ? "step" : undefined}
      className={cn(
        "surface flex scroll-mb-36 gap-3 border-2 border-transparent p-3",
        isCurrent && "border-primary",
      )}
    >
      <span
        className={cn(
          "flex size-8.5 shrink-0 items-center justify-center rounded-full font-bold",
          isDone
            ? "bg-success text-white"
            : isCurrent
              ? "bg-primary text-primary-foreground"
              : "bg-secondary text-secondary-foreground",
        )}
      >
        {isDone ? (
          <>
            <CheckIcon className="size-5" strokeWidth={3} aria-hidden="true" />
            <span className="sr-only">
              {formatMessage({ id: "applications.apply.send.done" })}
            </span>
          </>
        ) : (
          number
        )}
      </span>
      <div className="flex min-w-0 flex-1 flex-col gap-2">
        <h3 className="flex min-h-8.5 items-center text-[1.0625rem] leading-tight font-semibold">
          {title}
        </h3>
        {children}
      </div>
    </li>
  );
}

function DownloadGesture({ send }: Props) {
  const { formatMessage } = useI18n();
  return (
    <Gesture
      number={1}
      title={formatMessage({ id: "applications.apply.send.download.title" })}
      isDone={send.isDownloaded}
      isCurrent={send.gesture === 1}
    >
      <ul className="flex flex-col gap-2">
        {send.fileNames.map((name) => (
          <li
            key={name}
            className="flex min-h-10 items-center gap-2 rounded-xl bg-muted px-2.5 py-1 text-sm font-medium"
          >
            <FileTextIcon className="size-5 shrink-0" aria-hidden="true" />
            <span className="min-w-0 break-words">{name}</span>
          </li>
        ))}
      </ul>
      {send.filesStatus === "failed" ? (
        <ActionError
          message={formatMessage({ id: "applications.compose.fileFailed" })}
          onRetry={send.retryFiles}
        />
      ) : (
        <Button
          size="lg"
          variant={send.isDownloaded ? "ghost" : "default"}
          className={cn(send.isDownloaded && "min-h-11 text-primary")}
          disabled={send.filesStatus === "loading"}
          pendingLabel={
            send.filesStatus === "loading" &&
            formatMessage({ id: "loading.file" })
          }
          onClick={send.download}
        >
          <DownloadIcon aria-hidden="true" />
          {formatMessage({
            id: send.isDownloaded
              ? "applications.apply.send.download.again"
              : "applications.apply.send.download.action",
          })}
        </Button>
      )}
    </Gesture>
  );
}

function OpenGesture({ send }: Props) {
  const { formatMessage } = useI18n();
  const isEmail = send.channel === "email";
  const isOffered = send.gesture > 1 || send.isOpened;
  const variant = send.isOpened ? "ghost" : "default";
  const className = cn(send.isOpened && "min-h-11 text-primary");
  const label = (
    <>
      <ExternalLinkIcon aria-hidden="true" />
      {formatMessage({
        id: send.isOpened
          ? "applications.apply.send.open.again"
          : "applications.apply.send.open.action",
      })}
    </>
  );
  return (
    <Gesture
      number={2}
      title={formatMessage({
        id: isEmail
          ? "applications.apply.send.open.email"
          : "applications.apply.send.open.whatsapp",
      })}
      isDone={send.isOpened}
      isCurrent={send.gesture === 2}
    >
      {isOffered && (
        <>
          {!send.isOpened && (
            <p className="text-sm text-muted-foreground">
              {formatMessage({ id: "applications.apply.send.open.hint" })}
            </p>
          )}
          {send.shares ? (
            <Button
              size="lg"
              variant={variant}
              className={className}
              disabled={send.filesStatus !== "ready"}
              onClick={send.share}
            >
              {label}
            </Button>
          ) : (
            <a
              href={send.openHref}
              // L'e-mail s'ouvre depuis cette page : un onglet de plus resterait vide.
              target={isEmail ? undefined : "_blank"}
              rel="noopener noreferrer"
              onClick={send.open}
              className={buttonVariants({ size: "lg", variant, className })}
            >
              {label}
            </a>
          )}
          {isEmail && (
            <a
              href={send.gmailHref}
              target="_blank"
              rel="noopener noreferrer"
              onClick={send.open}
              className={buttonVariants({
                variant: "ghost",
                className: "min-h-11 text-primary max-md:hidden",
              })}
            >
              {formatMessage({ id: "applications.apply.send.open.gmail" })}
            </a>
          )}
        </>
      )}
    </Gesture>
  );
}

function JoinGesture({ send }: Props) {
  const { formatMessage } = useI18n();
  return (
    <Gesture
      number={3}
      title={formatMessage({ id: "applications.apply.send.join.title" })}
      isDone={false}
      isCurrent={send.gesture === 3}
    >
      <p className="flex items-center gap-2 text-sm text-muted-foreground">
        <span className="flex size-10 shrink-0 items-center justify-center rounded-full bg-secondary text-secondary-foreground">
          <PaperclipIcon className="size-5" aria-hidden="true" />
        </span>
        {formatMessage({
          id: send.isShared
            ? "applications.apply.send.join.shared"
            : `applications.apply.send.join.${send.channel}`,
        })}
      </p>
    </Gesture>
  );
}

function Actions({ send }: Props) {
  const { formatMessage } = useI18n();
  return (
    <>
      <ActionError message={send.errorMessage} onRetry={send.retryAction} />
      {send.canSayItIsSent && (
        <Button
          size="lg"
          className="w-full"
          disabled={!send.canMarkSent}
          pendingLabel={send.isSaving && formatMessage({ id: "loading.save" })}
          onClick={send.markSent}
        >
          <SendIcon aria-hidden="true" />
          {formatMessage({ id: "applications.compose.markSent" })}
        </Button>
      )}
      <Button
        variant="ghost"
        className={quietAction}
        onClick={send.copyMessage}
      >
        <CopyIcon aria-hidden="true" />
        {formatMessage({ id: "applications.compose.copy" })}
      </Button>
      <p aria-live="polite" className="text-center text-sm empty:hidden">
        {send.copy &&
          formatMessage({
            id:
              send.copy === "done"
                ? "applications.compose.copied"
                : "applications.compose.copyRefused",
          })}
      </p>
    </>
  );
}
