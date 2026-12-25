import {
  CheckIcon,
  CopyIcon,
  FileTextIcon,
  MailIcon,
  MessageCircleIcon,
} from "lucide-react";
import { useId } from "react";

import { AppShellActionBar } from "@/components/app-shell";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button, buttonVariants } from "@/components/ui/button";
import { Checkbox } from "@/components/ui/checkbox";
import {
  Field,
  FieldDescription,
  FieldError,
  FieldLabel,
} from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { Textarea } from "@/components/ui/textarea";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import { SEND_CHANNELS, type SendChannel } from "../../../models/Application";
import { BODY_MAX, SUBJECT_MAX } from "../../../models/ApplicationMessage";
import { WrittenMessageView } from "../written-message/WrittenMessageView";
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
} as const;

/** La lettre dans son enveloppe : le message à relire, ce qui part avec, puis l'application qui l'envoie. */
export function MessageComposerView({
  title,
  ...options
}: MessageComposerOptions & { title: string }) {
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
            composer.selectChannel(value as SendChannel)
          }
        >
          <TabsList
            aria-label={formatMessage({ id: "applications.compose.by" })}
          >
            {SEND_CHANNELS.map((channel) => (
              <TabsTrigger key={channel} value={channel}>
                {formatMessage({ id: `applications.channel.${channel}` })}
              </TabsTrigger>
            ))}
          </TabsList>
        </Tabs>

        <section aria-labelledby={titleId}>
          <Sheet composer={composer} />
          <Envelope composer={composer} />
        </section>

        <CopyMessage composer={composer} />
        {composer.writing.isOffered && (
          <WrittenMessageView
            writing={composer.writing}
            isEdited={composer.isEdited}
          />
        )}
      </div>

      {/* Ce qui reste à faire se lit au-dessus des boutons, sans faire défiler la lettre. */}
      <AppShellActionBar>
        <Status composer={composer} />
        <Actions composer={composer} />
      </AppShellActionBar>
    </>
  );
}

type Props = { composer: MessageComposerBehavior };

/** Le message copié d'un geste, pour le coller ailleurs. */
function CopyMessage({ composer }: Props) {
  const { formatMessage } = useI18n();
  return (
    <div className="flex flex-col items-center gap-1">
      <Button
        type="button"
        variant="ghost"
        className="min-h-11 text-primary"
        disabled={composer.content.body.trim() === ""}
        onClick={composer.copyMessage}
      >
        <CopyIcon aria-hidden="true" />
        {formatMessage({ id: "applications.compose.copy" })}
      </Button>
      <p aria-live="polite" className="text-center text-sm">
        {composer.copy &&
          formatMessage({
            id:
              composer.copy === "done"
                ? "applications.compose.copied"
                : "applications.compose.copyRefused",
          })}
      </p>
    </div>
  );
}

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
          {composer.recipientState === "missing" && composer.offerHref && (
            <a
              href={composer.offerHref}
              target="_blank"
              rel="noopener noreferrer"
              className="inline-flex min-h-11 items-center text-[0.9375rem] font-semibold text-primary underline-offset-4 hover:underline"
            >
              {formatMessage({ id: "applications.compose.openOffer" })}
            </a>
          )}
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
          {formatMessage({ id: "applications.compose.consent" })}
        </p>
      </div>
    </div>
  );
}

/** Ce qui vient de se passer, ou ce qui bloque. */
function Status({ composer }: Props) {
  const { formatMessage } = useI18n();
  const problem =
    composer.errorMessage ??
    (composer.filesStatus === "failed"
      ? formatMessage({ id: "applications.compose.fileFailed" })
      : null);
  if (problem)
    return (
      <Alert variant="destructive" className="mb-2 max-w-md">
        <AlertDescription>{problem}</AlertDescription>
      </Alert>
    );
  if (!composer.opened) return null;
  return (
    <div role="status" className="flex max-w-md gap-2 pb-2 text-sm">
      <CheckIcon
        className="mt-0.5 size-5 shrink-0 text-success"
        aria-hidden="true"
      />
      <div>
        <p>
          {composer.opened === "shared"
            ? formatMessage({ id: "applications.compose.shared" })
            : formatMessage({
                id:
                  composer.channel === "email"
                    ? "applications.compose.preparedEmail"
                    : "applications.compose.preparedWhatsApp",
                values: { files: composer.letter?.isJoined ? 2 : 1 },
              })}
        </p>
        {composer.channel === "email" && composer.canOpen && (
          <a
            href={composer.gmailHref}
            target="_blank"
            rel="noopener noreferrer"
            className="inline-flex min-h-11 items-center font-semibold text-primary underline-offset-4 hover:underline"
          >
            {formatMessage({ id: "applications.compose.openGmail" })}
          </a>
        )}
      </div>
    </div>
  );
}

function Actions({ composer }: Props) {
  const { formatMessage } = useI18n();
  return (
    <div className="flex w-full gap-2 md:w-auto">
      <OpenAction composer={composer} />
      {composer.filesStatus !== "loading" && (
        <Button
          pendingLabel={
            composer.isSaving && formatMessage({ id: "loading.save" })
          }
          size="lg"
          variant={composer.opened ? "default" : "outline"}
          className="flex-auto px-3 md:px-6"
          disabled={!composer.canMarkSent}
          onClick={composer.markSent}
        >
          {formatMessage({ id: "applications.compose.markSent" })}
        </Button>
      )}
    </div>
  );
}

/** Ouvrir l'e-mail ou WhatsApp, le message écrit et les fichiers sur l'appareil. */
function OpenAction({ composer }: Props) {
  const { formatMessage } = useI18n();
  const variant = composer.opened ? "outline" : "default";
  const className = "flex-auto px-3 md:px-6";
  const isEmail = composer.channel === "email";
  const Icon = isEmail ? MailIcon : MessageCircleIcon;
  const label = (
    <>
      <Icon aria-hidden="true" className="max-[25rem]:hidden" />
      {formatMessage({
        id: isEmail
          ? "applications.compose.openEmail"
          : "applications.compose.openWhatsApp",
      })}
    </>
  );

  if (composer.filesStatus === "failed")
    return (
      <Button size="lg" className={className} onClick={composer.retryFiles}>
        {formatMessage({ id: "common.retry" })}
      </Button>
    );

  if (composer.filesStatus === "ready" && composer.canOpen && !composer.shares)
    return (
      <a
        href={composer.openHref}
        // L'e-mail s'ouvre depuis cette page : un onglet de plus resterait vide.
        target={isEmail ? undefined : "_blank"}
        rel="noopener noreferrer"
        onClick={composer.open}
        className={buttonVariants({ size: "lg", variant, className })}
      >
        {label}
      </a>
    );

  return (
    <Button
      size="lg"
      pendingLabel={
        composer.filesStatus === "loading" &&
        formatMessage({ id: "loading.file" })
      }
      variant={variant}
      className={className}
      disabled={composer.filesStatus === "loading" || !composer.canOpen}
      onClick={composer.share}
    >
      {label}
    </Button>
  );
}
