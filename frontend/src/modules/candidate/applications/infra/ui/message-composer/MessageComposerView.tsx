import {
  CheckIcon,
  DownloadIcon,
  ExternalLinkIcon,
  FileTextIcon,
  MailIcon,
  MessageCircleIcon,
  SendIcon,
} from "lucide-react";
import { useId } from "react";
import { Link } from "react-router-dom";

import { AppShellActionBar } from "@/components/app-shell";
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert";
import { Button, buttonVariants } from "@/components/ui/button";
import { Checkbox } from "@/components/ui/checkbox";
import {
  Field,
  FieldDescription,
  FieldError,
  FieldLabel,
} from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { Spinner } from "@/components/ui/spinner";
import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { Textarea } from "@/components/ui/textarea";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import {
  APPLICATION_CHANNELS,
  type ApplicationChannel,
} from "../../../models/Application";
import { BODY_MAX, SUBJECT_MAX } from "../../../models/ApplicationMessage";
import {
  useMessageComposer,
  type MessageComposerBehavior,
  type MessageComposerOptions,
} from "./useMessageComposer";

/** Un champ écrit sur la feuille : une ligne sous le texte, pas de cadre. */
const lineClassName =
  "rounded-none border-0 border-b bg-transparent px-0 focus-visible:ring-0 focus-visible:border-primary focus-visible:border-b-2 aria-invalid:ring-0";

const RECIPIENT = {
  email: {
    type: "email",
    label: "applications.compose.to",
    hint: null,
    missing: "applications.compose.emailMissing",
    invalid: "applications.compose.invalidEmail",
  },
  whatsapp: {
    type: "tel",
    label: "applications.compose.toPhone",
    hint: "applications.compose.toPhoneHint",
    missing: null,
    invalid: "applications.compose.invalidPhone",
  },
  site: {
    type: "url",
    label: "applications.compose.toSite",
    hint: "applications.compose.toSiteHint",
    missing: null,
    invalid: "applications.compose.invalidSite",
  },
} as const;

/** La lettre dans son enveloppe : le message à relire, ce qui part avec, puis l'envoi. */
export function MessageComposerView({
  title,
  sendLabel,
  ...options
}: MessageComposerOptions & { title: string; sendLabel: string }) {
  const { formatMessage } = useI18n();
  const composer = useMessageComposer(options);
  const titleId = useId();

  return (
    <>
      <div className="mx-auto flex w-full max-w-2xl flex-col gap-3">
        <h2 id={titleId} className="text-2xl leading-tight font-bold">
          {title}
        </h2>
        <Tabs
          value={composer.channel}
          onValueChange={(value) =>
            composer.selectChannel(value as ApplicationChannel)
          }
        >
          <TabsList
            aria-label={formatMessage({ id: "applications.compose.by" })}
          >
            {APPLICATION_CHANNELS.map((channel) => (
              <TabsTrigger key={channel} value={channel}>
                {formatMessage({ id: `applications.channel.${channel}` })}
              </TabsTrigger>
            ))}
          </TabsList>
        </Tabs>

        {composer.needsEmail && (
          <Alert role="note" className="surface border-0">
            <MailIcon aria-hidden="true" />
            <AlertTitle>
              {formatMessage({ id: "applications.compose.noEmailTitle" })}
            </AlertTitle>
            <AlertDescription>
              {formatMessage({ id: "applications.compose.noEmailText" })}
            </AlertDescription>
          </Alert>
        )}

        <section aria-labelledby={titleId}>
          <Sheet composer={composer} />
          <Envelope composer={composer} />
        </section>

        <Status composer={composer} />
      </div>

      <AppShellActionBar>
        <Actions composer={composer} sendLabel={sendLabel} />
      </AppShellActionBar>
    </>
  );
}

type Props = { composer: MessageComposerBehavior };

/** La feuille : à qui, l'objet et le message, à corriger sur place. */
function Sheet({ composer }: Props) {
  const { formatMessage } = useI18n();
  const id = useId();
  const recipient = RECIPIENT[composer.channel];
  const problem =
    composer.recipientState === "invalid"
      ? recipient.invalid
      : composer.recipientState === "missing"
        ? recipient.missing
        : null;
  return (
    <div className="surface mx-3 flex flex-col gap-3 rounded-b-none px-4 pt-3 pb-14">
      <Field className="gap-0">
        <FieldLabel
          htmlFor={`${id}-to`}
          className="text-[0.8125rem] font-normal text-muted-foreground"
        >
          {formatMessage({ id: recipient.label })}
        </FieldLabel>
        <Input
          key={composer.channel}
          id={`${id}-to`}
          type={recipient.type}
          autoComplete="off"
          autoCapitalize="none"
          className={cn(lineClassName, "font-semibold")}
          value={composer.content.recipient}
          onChange={(event) => composer.setRecipient(event.target.value)}
          onBlur={composer.leaveRecipient}
          aria-invalid={composer.recipientState === "invalid"}
          aria-describedby={`${id}-hint`}
        />
        <div id={`${id}-hint`} className="pt-1">
          {problem && composer.recipientState === "invalid" ? (
            <FieldError className="text-[0.8125rem]">
              {formatMessage({ id: problem })}
            </FieldError>
          ) : problem || recipient.hint ? (
            <FieldDescription className="text-[0.8125rem] leading-snug">
              {formatMessage({ id: problem ?? recipient.hint! })}
            </FieldDescription>
          ) : null}
        </div>
      </Field>

      {composer.channel === "email" && (
        <Field className="gap-0">
          <FieldLabel
            htmlFor={`${id}-subject`}
            className="text-[0.8125rem] font-normal text-muted-foreground"
          >
            {formatMessage({ id: "applications.compose.subject" })}
          </FieldLabel>
          <Textarea
            id={`${id}-subject`}
            rows={1}
            maxLength={SUBJECT_MAX}
            className={cn(
              lineClassName,
              "min-h-12 py-2 text-[1.0625rem] leading-snug font-bold",
            )}
            value={composer.content.subject}
            onChange={(event) =>
              composer.setSubject(event.target.value.replace(/\n/g, " "))
            }
          />
        </Field>
      )}

      <Field className="gap-1">
        <FieldLabel htmlFor={`${id}-body`} className="sr-only">
          {formatMessage({ id: "applications.compose.message" })}
        </FieldLabel>
        <Textarea
          key={composer.channel}
          id={`${id}-body`}
          maxLength={BODY_MAX}
          className={
            composer.channel === "whatsapp"
              ? "rounded-2xl rounded-bl-sm border-transparent bg-success/12 p-3"
              : cn(lineClassName, "border-b-0 py-1 focus-visible:border-b-0")
          }
          value={composer.content.body}
          onChange={(event) => composer.setBody(event.target.value)}
        />
      </Field>
    </div>
  );
}

const attachmentClassName =
  "flex min-h-13 min-w-0 flex-1 items-center gap-2.5 rounded-2xl px-3 text-[0.9375rem] font-semibold";

/** L'enveloppe : le CV et la lettre qui partent avec le message. */
function Envelope({ composer }: Props) {
  const { formatMessage } = useI18n();
  return (
    <div className="relative -mt-11 text-header-foreground">
      <svg
        viewBox="0 0 336 48"
        preserveAspectRatio="none"
        aria-hidden="true"
        className="block h-12 w-full"
      >
        <path d="M0 0L168 44 336 0V48H0z" className="fill-header" />
        <path
          d="M0 0L168 44 336 0"
          fill="none"
          strokeWidth="2"
          vectorEffect="non-scaling-stroke"
          className="stroke-header-foreground/45"
        />
      </svg>
      <div className="-mt-px flex flex-col gap-2.5 rounded-b-3xl bg-header px-3 pt-1 pb-4">
        <div className="flex gap-2">
          <span
            className={cn(
              attachmentClassName,
              "bg-highlight text-highlight-foreground",
            )}
          >
            <FileTextIcon className="size-5 shrink-0" aria-hidden="true" />
            {formatMessage({
              id: composer.isTailored
                ? "applications.compose.adaptedCv"
                : "applications.compose.globalCv",
            })}
          </span>
          {composer.letter && (
            <label
              className={cn(
                attachmentClassName,
                "bg-card text-card-foreground",
              )}
            >
              <Checkbox
                checked={composer.letter.isJoined}
                onCheckedChange={composer.letter.set}
              />
              {formatMessage({ id: "applications.compose.letter" })}
            </label>
          )}
        </div>
        <p className="text-center text-sm">
          {formatMessage({ id: "applications.compose.consent" })}{" "}
          {composer.replyTo &&
            formatMessage({
              id: "applications.compose.replyTo",
              values: { email: composer.replyTo },
            })}
        </p>
      </div>
    </div>
  );
}

/** Ce qui vient de se passer, ou ce qui bloque. */
function Status({ composer }: Props) {
  const { formatMessage } = useI18n();
  if (composer.errorMessage || composer.fileFailed)
    return (
      <Alert variant="destructive">
        <AlertDescription>
          {composer.errorMessage ??
            formatMessage({ id: "applications.compose.fileFailed" })}
        </AlertDescription>
      </Alert>
    );
  if (!composer.prepared) return null;
  return (
    <Alert role="status" className="surface border-0">
      <CheckIcon aria-hidden="true" />
      <AlertDescription>
        {formatMessage({
          id:
            composer.prepared === "shared"
              ? "applications.compose.shared"
              : composer.channel === "site"
                ? "applications.compose.preparedSite"
                : "applications.compose.preparedWhatsApp",
        })}
      </AlertDescription>
    </Alert>
  );
}

function Actions({ composer, sendLabel }: Props & { sendLabel: string }) {
  const { formatMessage } = useI18n();

  if (composer.needsEmail)
    return (
      <Link
        to={composer.profileHref}
        className={buttonVariants({
          size: "lg",
          className: "w-full md:w-auto md:px-8",
        })}
      >
        <MailIcon aria-hidden="true" />
        {formatMessage({ id: "applications.compose.noEmailAction" })}
      </Link>
    );

  if (composer.channel === "email")
    return (
      <Button
        size="lg"
        className="w-full md:w-auto md:px-8"
        disabled={!composer.canSend}
        onClick={composer.send}
      >
        {composer.pending === "send" ? (
          <Spinner />
        ) : (
          <SendIcon aria-hidden="true" />
        )}
        {sendLabel}
      </Button>
    );

  return (
    <div className="flex w-full gap-2 md:w-auto">
      <OpenAction composer={composer} />
      <Button
        size="lg"
        variant={composer.prepared ? "default" : "outline"}
        className="flex-auto px-3 md:px-6"
        disabled={!composer.canSend}
        onClick={composer.send}
      >
        {composer.pending === "send" && <Spinner />}
        {formatMessage({ id: "applications.compose.markSent" })}
      </Button>
    </div>
  );
}

/** Ouvrir WhatsApp ou leur page, avec le CV prêt sur le téléphone. */
function OpenAction({ composer }: Props) {
  const { formatMessage } = useI18n();
  const isWhatsApp = composer.channel === "whatsapp";
  const variant = composer.prepared ? "outline" : "default";
  const className = "flex-auto px-3 md:px-6";
  const Icon = isWhatsApp ? MessageCircleIcon : ExternalLinkIcon;
  const label = formatMessage({
    id: isWhatsApp
      ? "applications.compose.openWhatsApp"
      : composer.openHref
        ? "applications.compose.openSite"
        : "applications.compose.prepare",
  });

  if (composer.openHref && !composer.shares && composer.canOpen)
    return (
      <a
        href={composer.openHref}
        target="_blank"
        rel="noopener noreferrer"
        onClick={composer.prepare}
        className={buttonVariants({ size: "lg", variant, className })}
      >
        <Icon aria-hidden="true" className="max-[25rem]:hidden" />
        {label}
      </a>
    );

  return (
    <Button
      size="lg"
      variant={variant}
      className={className}
      disabled={!composer.canOpen}
      onClick={composer.shares ? composer.share : composer.prepare}
    >
      {composer.pending === "file" ? (
        <Spinner />
      ) : composer.openHref ? (
        <Icon aria-hidden="true" className="max-[25rem]:hidden" />
      ) : (
        <DownloadIcon aria-hidden="true" />
      )}
      {label}
    </Button>
  );
}
