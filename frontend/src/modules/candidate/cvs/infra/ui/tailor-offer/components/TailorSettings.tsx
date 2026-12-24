import { InfoIcon } from "lucide-react";
import type { ReactNode } from "react";

import { Alert, AlertDescription } from "@/components/ui/alert";
import { Checkbox } from "@/components/ui/checkbox";
import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { LETTER_TONES } from "../../../../models/CoverLetter";
import { TAILOR_LANGUAGES } from "../../../../models/TailoredCv";
import type { TailorOfferBehavior } from "../useTailorOffer";

/** La langue du CV et l'option « lettre de motivation » (UC-062). */
export function TailorSettings({
  tailor,
  children,
}: {
  tailor: TailorOfferBehavior;
  children?: ReactNode;
}) {
  const { formatMessage } = useI18n();
  return (
    <section className="surface flex flex-col gap-2 p-3.5 md:p-4">
      <h3 className="text-base">
        {formatMessage({ id: "tailoring.settings.title" })}
      </h3>
      {!tailor.hasNoGlobalCv && (
        <div className="flex items-center justify-between gap-3">
          <span id="tailor-language" className="text-[0.9375rem] font-medium">
            {formatMessage({ id: "cvs.tailor.language" })}
          </span>
          <Tabs
            value={tailor.language}
            onValueChange={(value) => tailor.selectLanguage(String(value))}
          >
            <TabsList aria-labelledby="tailor-language">
              {TAILOR_LANGUAGES.map((language) => (
                <TabsTrigger key={language} value={language} className="px-4">
                  {formatMessage({ id: `cvs.tailor.language.${language}` })}
                </TabsTrigger>
              ))}
            </TabsList>
          </Tabs>
        </div>
      )}

      {tailor.hasNoGlobalCv ? (
        <Note text={formatMessage({ id: "cvs.tailor.noGlobal" })} />
      ) : (
        <div className="flex flex-col gap-2 border-t pt-1.5">
          <label className="flex min-h-13 items-center gap-3">
            <span className="flex min-w-0 flex-1 flex-col">
              <span className="text-[0.9375rem] font-medium">
                {formatMessage({ id: "tailoring.settings.letter" })}
              </span>
              <span className="text-[0.8125rem] text-muted-foreground">
                {formatMessage({
                  id: "tailoring.settings.letterHint",
                  values: { cost: tailor.letterCost },
                })}
              </span>
            </span>
            <Checkbox
              checked={tailor.withLetter}
              onCheckedChange={(checked) => tailor.setWithLetter(checked)}
            />
          </label>
          {tailor.withLetter && (
            <Tabs
              value={tailor.letterTone}
              onValueChange={(value) => tailor.selectLetterTone(String(value))}
            >
              <TabsList
                aria-label={formatMessage({ id: "cvs.letter.tone" })}
                className="w-full"
              >
                {LETTER_TONES.map((tone) => (
                  <TabsTrigger key={tone} value={tone}>
                    {formatMessage({ id: `cvs.letter.tone.${tone}` })}
                  </TabsTrigger>
                ))}
              </TabsList>
            </Tabs>
          )}
        </div>
      )}

      {tailor.alreadyTailored && (
        <Note text={formatMessage({ id: "cvs.tailor.already" })} />
      )}
      {tailor.errorMessage && (
        <Alert variant="destructive">
          <AlertDescription>{tailor.errorMessage}</AlertDescription>
        </Alert>
      )}
      {children}
    </section>
  );
}

function Note({ text }: { text: string }) {
  return (
    <p className="flex gap-2 rounded-xl bg-muted px-3 py-2.5 text-sm">
      <InfoIcon className="size-5 shrink-0" aria-hidden="true" />
      {text}
    </p>
  );
}
