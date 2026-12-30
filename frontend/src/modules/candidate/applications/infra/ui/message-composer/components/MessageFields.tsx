import { useId } from "react";

import {
  Field,
  FieldDescription,
  FieldError,
  FieldLabel,
} from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { Textarea } from "@/components/ui/textarea";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import { BODY_MAX, SUBJECT_MAX } from "../../../../models/ApplicationMessage";
import type { MessageDraftBehavior } from "../useMessageDraft";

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

type Fields = Pick<
  MessageDraftBehavior,
  | "channel"
  | "content"
  | "recipientState"
  | "offerHref"
  | "setRecipient"
  | "setSubject"
  | "setBody"
  | "leaveRecipient"
>;

/**
 * À qui, l'objet et le message, à corriger sur place. `recipientOnly` : le
 * destinataire seul, quand l'annonce n'en donne pas.
 */
export function MessageFields({
  message,
  recipientOnly = false,
}: {
  message: Fields;
  recipientOnly?: boolean;
}) {
  const { formatMessage } = useI18n();
  const id = useId();
  const recipient = RECIPIENT[message.channel];
  const problem =
    message.recipientState === "invalid"
      ? recipient.invalid
      : message.recipientState === "missing"
        ? recipient.missing
        : null;
  return (
    <div className="flex flex-col gap-3">
      <Field className="gap-0">
        <FieldLabel
          htmlFor={`${id}-to`}
          className="text-[0.8125rem] font-normal text-muted-foreground"
        >
          {formatMessage({ id: recipient.label })}
        </FieldLabel>
        <Input
          key={message.channel}
          id={`${id}-to`}
          type={recipient.type}
          autoComplete="off"
          autoCapitalize="none"
          className={cn(lineClassName, "font-semibold")}
          value={message.content.recipient}
          onChange={(event) => message.setRecipient(event.target.value)}
          onBlur={message.leaveRecipient}
          aria-invalid={message.recipientState === "invalid"}
          aria-describedby={`${id}-hint`}
        />
        <div id={`${id}-hint`} className="pt-1">
          {problem && message.recipientState === "invalid" ? (
            <FieldError className="text-[0.8125rem]">
              {formatMessage({ id: problem })}
            </FieldError>
          ) : problem || recipient.hint ? (
            <FieldDescription className="text-[0.8125rem] leading-snug">
              {formatMessage({ id: problem ?? recipient.hint! })}
            </FieldDescription>
          ) : null}
          {message.recipientState === "missing" && message.offerHref && (
            <a
              href={message.offerHref}
              target="_blank"
              rel="noopener noreferrer"
              className="inline-flex min-h-11 items-center text-[0.9375rem] font-semibold text-primary underline-offset-4 hover:underline"
            >
              {formatMessage({ id: "applications.compose.openOffer" })}
            </a>
          )}
        </div>
      </Field>

      {!recipientOnly && message.channel === "email" && (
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
            value={message.content.subject}
            onChange={(event) =>
              message.setSubject(event.target.value.replace(/\n/g, " "))
            }
          />
        </Field>
      )}

      {!recipientOnly && (
        <Field className="gap-1">
          <FieldLabel htmlFor={`${id}-body`} className="sr-only">
            {formatMessage({ id: "applications.compose.message" })}
          </FieldLabel>
          <Textarea
            key={message.channel}
            id={`${id}-body`}
            maxLength={BODY_MAX}
            className={
              message.channel === "whatsapp"
                ? "rounded-2xl rounded-bl-sm border-transparent bg-success/12 p-3"
                : cn(lineClassName, "border-b-0 py-1 focus-visible:border-b-0")
            }
            value={message.content.body}
            onChange={(event) => message.setBody(event.target.value)}
          />
        </Field>
      )}
    </div>
  );
}
