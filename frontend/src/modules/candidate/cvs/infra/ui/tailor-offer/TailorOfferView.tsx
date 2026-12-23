import {
  CoinsIcon,
  FilePenLineIcon,
  InfoIcon,
  MessageCircleQuestionIcon,
} from "lucide-react";
import { Link } from "react-router-dom";

import { AppShellActionBar } from "@/components/app-shell";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button, buttonVariants } from "@/components/ui/button";
import { Checkbox } from "@/components/ui/checkbox";
import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { LETTER_TONES } from "../../../models/CoverLetter";
import {
  TAILOR_LANGUAGES,
  type TailorLanguage,
} from "../../../models/TailoredCv";
import { useTailorOffer } from "./useTailorOffer";

export interface TailorOfferViewProps {
  offerId: string;
  offerLanguage: TailorLanguage;
}

/**
 * UC-060 : la langue du CV, l'option « Avec la lettre » (UC-062), puis
 * « Générer mon CV · 3 crédits » en bas d'écran, avec le solde ; sans assez de
 * crédits, le bouton mène à la recharge. Sans CV global (UC-063), le bouton
 * mène aux questions ciblées.
 */
export function TailorOfferView({
  offerId,
  offerLanguage,
}: TailorOfferViewProps) {
  const { formatMessage } = useI18n();
  const tailor = useTailorOffer(offerId, offerLanguage);

  return (
    <section className="flex flex-col gap-3 rounded-xl border bg-card p-4">
      <h2 className="text-base font-medium">
        {formatMessage({ id: "cvs.tailor.title" })}
      </h2>
      <p className="text-sm text-muted-foreground">
        {formatMessage({ id: "cvs.tailor.text" })}
      </p>

      <div className="flex flex-col gap-2">
        <span id="tailor-language" className="text-sm">
          {formatMessage({ id: "cvs.tailor.language" })}
        </span>
        <Tabs
          value={tailor.language}
          onValueChange={(value) => tailor.selectLanguage(String(value))}
        >
          <TabsList aria-labelledby="tailor-language">
            {TAILOR_LANGUAGES.map((language) => (
              <TabsTrigger key={language} value={language}>
                {formatMessage({ id: `cvs.tailor.language.${language}` })}
              </TabsTrigger>
            ))}
          </TabsList>
        </Tabs>
      </div>

      {tailor.hasNoGlobalCv ? (
        <p className="flex gap-2 rounded-xl bg-muted px-3 py-2.5 text-sm">
          <InfoIcon className="size-5 shrink-0" aria-hidden="true" />
          {formatMessage({ id: "cvs.tailor.noGlobal" })}
        </p>
      ) : (
        <div className="flex flex-col gap-3 rounded-xl border p-3">
          <label className="flex min-h-11 items-center gap-3 text-sm">
            <Checkbox
              checked={tailor.withLetter}
              onCheckedChange={(checked) => tailor.setWithLetter(checked)}
            />
            <span className="flex flex-col">
              <span className="font-medium">
                {formatMessage({ id: "cvs.tailor.withLetter" })}
              </span>
              <span className="text-muted-foreground">
                {formatMessage({ id: "cvs.tailor.withLetterHint" })}
              </span>
            </span>
          </label>
          {tailor.withLetter && (
            <div className="flex flex-col gap-2">
              <span id="tailor-letter-tone" className="text-sm">
                {formatMessage({ id: "cvs.letter.tone" })}
              </span>
              <Tabs
                value={tailor.letterTone}
                onValueChange={(value) =>
                  tailor.selectLetterTone(String(value))
                }
              >
                <TabsList
                  aria-labelledby="tailor-letter-tone"
                  className="w-full"
                >
                  {LETTER_TONES.map((tone) => (
                    <TabsTrigger key={tone} value={tone}>
                      {formatMessage({ id: `cvs.letter.tone.${tone}` })}
                    </TabsTrigger>
                  ))}
                </TabsList>
              </Tabs>
            </div>
          )}
        </div>
      )}

      {tailor.alreadyTailored && (
        <p className="flex gap-2 rounded-xl bg-muted px-3 py-2.5 text-sm">
          <InfoIcon className="size-5 shrink-0" aria-hidden="true" />
          {formatMessage({ id: "cvs.tailor.already" })}
        </p>
      )}

      {tailor.errorMessage && (
        <Alert variant="destructive">
          <AlertDescription>{tailor.errorMessage}</AlertDescription>
        </Alert>
      )}

      <AppShellActionBar>
        <div className="flex w-full flex-col gap-1 md:items-end">
          {tailor.hasNoGlobalCv && tailor.canAfford ? (
            <Link
              to={tailor.guidedHref}
              className={buttonVariants({
                size: "lg",
                className: "w-full md:w-auto md:px-8",
              })}
              aria-describedby="tailor-balance"
            >
              <MessageCircleQuestionIcon aria-hidden="true" />
              {formatMessage({
                id: "cvs.tailor.guidedCta",
                values: { count: tailor.cost },
              })}
            </Link>
          ) : tailor.canAfford ? (
            <Button
              size="lg"
              className="w-full md:w-auto md:px-8"
              disabled={tailor.sending || tailor.isCheckingGlobalCv}
              onClick={tailor.generate}
              aria-describedby="tailor-balance"
            >
              <FilePenLineIcon aria-hidden="true" />
              {formatMessage({
                id: "offers.tailor.cta",
                values: { count: tailor.cost },
              })}
            </Button>
          ) : (
            <Link
              to={tailor.creditsHref}
              className={buttonVariants({
                size: "lg",
                className: "w-full md:w-auto md:px-8",
              })}
              aria-describedby="tailor-balance"
            >
              <CoinsIcon aria-hidden="true" />
              {formatMessage({ id: "cvs.tailor.topUp" })}
            </Link>
          )}
          {tailor.balance !== null && (
            <p
              id="tailor-balance"
              className="text-center text-xs text-muted-foreground md:text-right"
            >
              {formatMessage({
                id: tailor.canAfford
                  ? "cvs.tailor.balance"
                  : "cvs.tailor.notEnough",
                values: { balance: tailor.balance, cost: tailor.cost },
              })}
            </p>
          )}
        </div>
      </AppShellActionBar>
    </section>
  );
}
