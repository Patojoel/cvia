import { PenLineIcon } from "lucide-react";
import { useId } from "react";

import { ActionError } from "@/components/feedback/ActionError";
import { BlockLoader } from "@/components/feedback/Loaders";
import {
  Accordion,
  AccordionContent,
  AccordionItem,
  AccordionTrigger,
} from "@/components/ui/accordion";
import { Button } from "@/components/ui/button";
import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { CreditPrice } from "@/modules/candidate/credits/infra/ui/credit-price/CreditPrice";
import { TopUpAction } from "@/modules/candidate/credits/infra/ui/top-up/TopUpAction";

import { PaidRetry } from "../../../../cvs/infra/ui/components/PaidRetry";
import {
  LETTER_TONES,
  type LetterTone,
} from "../../../../cvs/models/CoverLetter";
import type { WrittenMessageBehavior } from "./useWrittenMessage";

/** UC-098 : sous le message proposé, faire écrire un message sur mesure. */
export function WrittenMessageView({
  writing,
  isEdited,
}: {
  writing: WrittenMessageBehavior;
  /** Le candidat a retouché le message : on le prévient qu'il sera remplacé. */
  isEdited: boolean;
}) {
  const { formatMessage } = useI18n();
  const hintId = useId();
  const isShort = !writing.canAfford && writing.balance !== null;

  return (
    <div className="flex flex-col gap-2">
      {writing.isWriting && (
        <BlockLoader
          mood="write"
          label={formatMessage({ id: "loading.writtenMessage" })}
        />
      )}
      {writing.written && (
        <p role="status" className="px-1 text-sm font-semibold">
          {formatMessage({ id: "applications.written.ready" })}
        </p>
      )}
      {writing.errorMessage ? (
        <ActionError
          message={writing.errorMessage}
          onRetry={writing.retryAction}
        />
      ) : (
        writing.hasFailed && (
          <>
            <ActionError
              message={formatMessage({ id: "applications.written.failed" })}
            />
            <PaidRetry
              cost={writing.cost}
              sending={writing.isSending}
              onRetry={writing.write}
            />
          </>
        )
      )}
      {writing.isUnreadable && (
        <ActionError
          message={formatMessage({ id: "applications.written.unreadable" })}
          onRetry={writing.retryRead}
          isRetrying={writing.isRereading}
        />
      )}
      <Accordion>
        <AccordionItem value="write">
          <AccordionTrigger>
            <PenLineIcon className="size-5 shrink-0" aria-hidden="true" />
            {formatMessage({ id: "applications.written.title" })}
          </AccordionTrigger>
          <AccordionContent className="flex flex-col gap-2">
            <Tabs
              value={writing.tone}
              onValueChange={(value) => writing.setTone(value as LetterTone)}
            >
              <TabsList aria-label={formatMessage({ id: "cvs.letter.tone" })}>
                {LETTER_TONES.map((tone) => (
                  <TabsTrigger key={tone} value={tone}>
                    {formatMessage({ id: `cvs.letter.tone.${tone}` })}
                  </TabsTrigger>
                ))}
              </TabsList>
            </Tabs>
            <p>
              {formatMessage({ id: `cvs.letter.toneHint.${writing.tone}` })}
            </p>
            {isEdited && (
              <p className="font-semibold text-foreground">
                {formatMessage({ id: "applications.written.willReplace" })}
              </p>
            )}
            {isShort ? (
              <TopUpAction
                variant="outline"
                className="w-full"
                aria-describedby={hintId}
              />
            ) : (
              <Button
                type="button"
                size="lg"
                variant="outline"
                className="w-full"
                disabled={!writing.canAfford || writing.isWriting}
                pendingLabel={
                  writing.isSending &&
                  formatMessage({ id: "loading.writtenMessageSend" })
                }
                aria-describedby={hintId}
                onClick={writing.write}
              >
                <PenLineIcon aria-hidden="true" />
                {formatMessage({ id: "applications.written.action" })}
                <CreditPrice cost={writing.cost} />
              </Button>
            )}
            <p id={hintId} className="text-center text-xs">
              {formatMessage({
                id: isShort
                  ? "applications.written.notEnough"
                  : "applications.written.refund",
              })}
            </p>
          </AccordionContent>
        </AccordionItem>
      </Accordion>
    </div>
  );
}
