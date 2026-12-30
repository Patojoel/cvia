import { CheckIcon } from "lucide-react";
import { useId } from "react";

import { ActionError } from "@/components/feedback/ActionError";
import { Button } from "@/components/ui/button";
import { Field, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { ModalActions } from "@/components/ui/modal";
import { Switch } from "@/components/ui/switch";
import { Textarea } from "@/components/ui/textarea";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type { MySiteBehavior } from "../useMySite";
import { useTexts } from "./useTexts";

export function TextsPanel({
  mine,
  onSaved,
}: {
  mine: MySiteBehavior;
  onSaved: () => void;
}) {
  const { formatMessage } = useI18n();
  const texts = useTexts(mine, onSaved);
  const id = useId();

  return (
    <>
      <Field>
        <FieldLabel htmlFor={`${id}-headline`}>
          {formatMessage({ id: "portfolio.texts.headline" })}
        </FieldLabel>
        <Input
          id={`${id}-headline`}
          value={texts.headline}
          placeholder={texts.job}
          maxLength={texts.limits.headline}
          aria-describedby={`${id}-headline-hint`}
          onChange={(event) => texts.changeHeadline(event.target.value)}
        />
        <p id={`${id}-headline-hint`} className="text-xs text-muted-foreground">
          {formatMessage({ id: "portfolio.texts.headlineHint" })}
        </p>
      </Field>
      <Field>
        <FieldLabel htmlFor={`${id}-intro`}>
          {formatMessage({ id: "portfolio.texts.intro" })}
        </FieldLabel>
        <Textarea
          id={`${id}-intro`}
          value={texts.intro}
          placeholder={texts.summary}
          maxLength={texts.limits.intro}
          aria-describedby={`${id}-intro-hint`}
          onChange={(event) => texts.changeIntro(event.target.value)}
        />
        <p id={`${id}-intro-hint`} className="text-xs text-muted-foreground">
          {formatMessage({ id: "portfolio.texts.introHint" })}
        </p>
      </Field>

      <fieldset className="surface flex shrink-0 flex-col px-3">
        <legend className="sr-only">
          {formatMessage({ id: "portfolio.texts.sections" })}
        </legend>
        {texts.sections.map(({ value, isShown }) => (
          <label
            key={value}
            className="flex min-h-13 items-center justify-between gap-3 not-last:border-b"
          >
            <span id={`${id}-${value}`}>
              {formatMessage({ id: `portfolio.texts.section.${value}` })}
            </span>
            <Switch
              aria-labelledby={`${id}-${value}`}
              checked={isShown}
              onCheckedChange={() => texts.toggle(value)}
            />
          </label>
        ))}
      </fieldset>

      <ModalActions>
        <ActionError message={texts.errorMessage} onRetry={texts.retry} />
        <Button
          type="button"
          size="lg"
          pendingLabel={texts.isSaving && formatMessage({ id: "loading.save" })}
          onClick={texts.save}
        >
          <CheckIcon aria-hidden="true" />
          {formatMessage({ id: "portfolio.texts.save" })}
        </Button>
      </ModalActions>
    </>
  );
}
