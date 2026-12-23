import {
  CameraIcon,
  ImageUpIcon,
  LinkIcon,
  ScanSearchIcon,
  TextIcon,
} from "lucide-react";
import { useId, useRef } from "react";

import { AppShellActionBar } from "@/components/app-shell";
import {
  OfferCaptureIllustration,
  OfferLinkIllustration,
  OfferTextIllustration,
} from "@/components/illustrations";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import {
  Field,
  FieldDescription,
  FieldError,
  FieldLabel,
} from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { Spinner } from "@/components/ui/spinner";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { Textarea } from "@/components/ui/textarea";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { OFFER_SOURCE_TABS } from "../../../models/offerInput";
import { useNewOfferPage } from "./useNewOfferPage";

const TAB_ICONS = {
  link: LinkIcon,
  capture: CameraIcon,
  text: TextIcon,
} as const;
const ILLUSTRATIONS = {
  link: OfferLinkIllustration,
  capture: OfferCaptureIllustration,
  text: OfferTextIllustration,
} as const;

/** Nouvelle offre (PRD E09) : Lien, Capture ou Texte. La lecture est gratuite (OFF-05). */
export function NewOfferPageView() {
  const { formatMessage } = useI18n();
  const page = useNewOfferPage();
  const input = useRef<HTMLInputElement>(null);
  const ids = { link: useId(), text: useId(), problem: useId(), hint: useId() };
  const problem = page.problemMessage;

  return (
    <section className="flex flex-1 flex-col gap-5">
      <h1 className="text-xl">{formatMessage({ id: "pages.offer.intro" })}</h1>

      <Tabs
        value={page.tab}
        onValueChange={(value) => page.selectTab(String(value))}
      >
        <TabsList>
          {OFFER_SOURCE_TABS.map((value) => {
            const Icon = TAB_ICONS[value];
            return (
              <TabsTrigger key={value} value={value}>
                <Icon aria-hidden="true" />
                {formatMessage({ id: `pages.offer.${value}.tab` })}
              </TabsTrigger>
            );
          })}
        </TabsList>

        {OFFER_SOURCE_TABS.map((value) => {
          const Illustration = ILLUSTRATIONS[value];
          return (
            <TabsContent
              key={value}
              value={value}
              className="flex flex-col gap-4"
            >
              <div className="flex flex-col items-center gap-2 text-center">
                <Illustration />
                <h2 className="text-lg">
                  {formatMessage({ id: `pages.offer.${value}.title` })}
                </h2>
                <p className="max-w-sm text-sm text-muted-foreground">
                  {formatMessage({ id: `pages.offer.${value}.body` })}
                </p>
              </div>

              {value === "link" && (
                <Field invalid={Boolean(problem)}>
                  <FieldLabel htmlFor={ids.link}>
                    {formatMessage({ id: "offers.new.linkLabel" })}
                  </FieldLabel>
                  <Input
                    id={ids.link}
                    type="url"
                    inputMode="url"
                    autoComplete="off"
                    placeholder="https://"
                    value={page.url}
                    onChange={(event) => page.setUrl(event.target.value)}
                    aria-invalid={Boolean(problem) || undefined}
                    aria-describedby={problem ? ids.problem : undefined}
                  />
                  <FieldError id={ids.problem}>{problem}</FieldError>
                </Field>
              )}

              {value === "text" && (
                <Field invalid={Boolean(problem)}>
                  <FieldLabel htmlFor={ids.text}>
                    {formatMessage({ id: "offers.new.textLabel" })}
                  </FieldLabel>
                  <Textarea
                    id={ids.text}
                    rows={8}
                    value={page.text}
                    onChange={(event) => page.setText(event.target.value)}
                    aria-invalid={Boolean(problem) || undefined}
                    aria-describedby={`${ids.hint} ${problem ? ids.problem : ""}`}
                  />
                  <FieldDescription id={ids.hint}>
                    {formatMessage({
                      id: "offers.new.textCount",
                      values: { count: page.textLength, max: page.textMax },
                    })}
                  </FieldDescription>
                  <FieldError id={ids.problem}>{problem}</FieldError>
                </Field>
              )}

              {value === "capture" && (
                <>
                  <input
                    ref={input}
                    type="file"
                    className="sr-only"
                    accept={page.imageAccept}
                    aria-label={formatMessage({ id: "offers.new.chooseImage" })}
                    onChange={(event) =>
                      page.chooseImage(event.target.files?.[0] ?? null)
                    }
                  />
                  <Button
                    type="button"
                    variant="outline"
                    size="lg"
                    onClick={() => input.current?.click()}
                  >
                    <ImageUpIcon aria-hidden="true" />
                    {formatMessage({ id: "offers.new.chooseImage" })}
                  </Button>
                  {page.image && (
                    <div className="rounded-xl border bg-card px-4 py-3">
                      <p className="truncate text-sm font-medium">
                        {page.image.name}
                      </p>
                      <p
                        className={
                          problem
                            ? "text-xs text-destructive"
                            : "text-xs text-muted-foreground"
                        }
                      >
                        {problem ??
                          formatMessage({
                            id: "offers.new.imageReady",
                            values: { size: page.imageSize },
                          })}
                      </p>
                    </div>
                  )}
                </>
              )}
            </TabsContent>
          );
        })}
      </Tabs>

      {page.errorMessage && (
        <Alert variant="destructive">
          <AlertDescription>{page.errorMessage}</AlertDescription>
        </Alert>
      )}

      <AppShellActionBar>
        <Button
          size="lg"
          className="w-full md:w-auto md:px-8"
          disabled={!page.canSubmit}
          onClick={page.submit}
        >
          {page.pending ? <Spinner /> : <ScanSearchIcon aria-hidden="true" />}
          {formatMessage({ id: "pages.offer.cta" })}
          <span className="rounded-md bg-primary-foreground/20 px-2 py-0.5 text-xs">
            {formatMessage({ id: "common.free" })}
          </span>
        </Button>
      </AppShellActionBar>
    </section>
  );
}
