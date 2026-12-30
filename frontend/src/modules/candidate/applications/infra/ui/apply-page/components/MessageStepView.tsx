import {
  CheckIcon,
  MailIcon,
  MessageCircleIcon,
  PencilLineIcon,
} from "lucide-react";

import { Choice, ChoiceGroup } from "@/components/ui/choice-group";
import { Button } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import { SEND_CHANNELS } from "../../../../models/Application";
import { MessageFields } from "../../message-composer/components/MessageFields";
import { WrittenMessageView } from "../../written-message/WrittenMessageView";
import type { ApplyFlowBehavior } from "../useApplyFlow";
import { ApplyScreen, quietAction, StepLayout } from "./ApplyScreen";

const CHANNEL_ICON = { email: MailIcon, whatsapp: MessageCircleIcon };

/** UC-114 R4 : la manière d'envoyer, puis le message prêt à relire. */
export function MessageStepView({ flow }: { flow: ApplyFlowBehavior }) {
  const { formatMessage } = useI18n();
  const { message } = flow;
  return (
    <ApplyScreen
      header={flow.header}
      actions={
        <>
          {!message.isComplete && (
            <p role="status" className="text-center text-sm">
              {formatMessage({ id: "applications.apply.message.incomplete" })}
            </p>
          )}
          <Button
            size="lg"
            className="w-full"
            disabled={!message.isComplete}
            onClick={() => flow.confirm()}
          >
            <CheckIcon aria-hidden="true" />
            {formatMessage({ id: "applications.apply.message.confirm" })}
          </Button>
          {!flow.isCorrecting && (
            <Button
              variant="ghost"
              className={quietAction}
              onClick={flow.correct}
            >
              <PencilLineIcon aria-hidden="true" />
              {formatMessage({ id: "applications.apply.message.correct" })}
            </Button>
          )}
        </>
      }
    >
      <StepLayout
        title={formatMessage({ id: "applications.apply.message.title" })}
        hint={formatMessage({ id: "applications.apply.message.hint" })}
        aside={
          <ChoiceGroup
            aria-label={formatMessage({ id: "applications.compose.by" })}
            value={message.channel}
            onChange={message.selectChannel}
            className="grid grid-cols-2 gap-2.5"
          >
            {SEND_CHANNELS.map((channel) => {
              const Icon = CHANNEL_ICON[channel];
              return (
                <Choice
                  key={channel}
                  value={channel}
                  className="surface flex min-h-18 flex-col items-center justify-center gap-1 border-2 border-transparent font-semibold outline-none focus-visible:ring-3 focus-visible:ring-ring/40 data-pressed:border-primary"
                >
                  <Icon aria-hidden="true" className="size-6" />
                  {formatMessage({
                    id: `applications.apply.message.by.${channel}`,
                  })}
                </Choice>
              );
            })}
          </ChoiceGroup>
        }
      >
        <section
          aria-label={formatMessage({ id: "applications.compose.message" })}
          className="surface flex flex-col gap-3 p-3.5"
        >
          {flow.isCorrecting ? (
            <MessageFields message={message} />
          ) : (
            <Preview flow={flow} />
          )}
        </section>
        <WrittenMessageView
          writing={flow.writing}
          isEdited={message.isEdited}
        />
      </StepLayout>
    </ApplyScreen>
  );
}

function Preview({ flow }: { flow: ApplyFlowBehavior }) {
  const { formatMessage } = useI18n();
  const { content, channel } = flow.message;
  return (
    <>
      {flow.isRecipientAsked ? (
        <MessageFields message={flow.message} recipientOnly />
      ) : (
        <p className="text-sm break-words text-muted-foreground">
          {content.recipient ? (
            <>
              {formatMessage({ id: "applications.compose.to" })}{" "}
              <b className="font-semibold text-foreground">
                {content.recipient}
              </b>
            </>
          ) : (
            formatMessage({ id: "applications.apply.message.noPhone" })
          )}
        </p>
      )}
      {channel === "email" && (
        <p className="text-sm break-words text-muted-foreground">
          {formatMessage({ id: "applications.compose.subject" })}{" "}
          <b className="font-semibold text-foreground">{content.subject}</b>
        </p>
      )}
      <p
        className={cn(
          "leading-relaxed break-words whitespace-pre-line",
          channel === "email"
            ? "border-t pt-3"
            : "rounded-2xl rounded-bl-sm bg-success/12 p-3",
        )}
      >
        {content.body}
      </p>
    </>
  );
}
