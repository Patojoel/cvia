import { Tabs as TabsPrimitive } from "@base-ui/react/tabs";
import {
  CameraIcon,
  ImageUpIcon,
  LinkIcon,
  ScanSearchIcon,
  TextIcon,
} from "lucide-react";
import { useId, useRef } from "react";

import { AppShellHero } from "@/components/app-shell";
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
import { Pill } from "@/components/ui/pill";
import { Tabs, TabsContent } from "@/components/ui/tabs";
import { Tile } from "@/components/ui/tile-grid";
import { Textarea } from "@/components/ui/textarea";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { AlertEntryCard } from "@/modules/candidate/alerts/infra/ui/alert-entry/AlertEntryCard";
import { FindOffersCardView } from "@/modules/candidate/job-searches/infra/ui/find-offers-card/FindOffersCardView";
import { useFindOffersCard } from "@/modules/candidate/job-searches/infra/ui/find-offers-card/useFindOffersCard";
import { RecentSearchesView } from "@/modules/candidate/job-searches/infra/ui/recent-searches/RecentSearchesView";

import { OFFER_SOURCE_TABS } from "../../../models/offerInput";
import { useNewOfferPage } from "./useNewOfferPage";

const SOURCE_TILES = {
  link: { icon: LinkIcon, tone: "blue" },
  capture: { icon: CameraIcon, tone: "teal" },
  text: { icon: TextIcon, tone: "purple" },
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
    <section className="flex flex-col gap-3">
      <AppShellHero overlap />

      <FindOffersCardView />
      <RecentSearchesView />
      <AlertEntryCard />
      <FindOffersHeading />

      <Tabs
        value={page.tab}
        onValueChange={(value) => page.selectTab(String(value))}
        className="gap-3"
      >
        <TabsPrimitive.List
          aria-label={formatMessage({ id: "pages.offer.intro" })}
          className="surface grid grid-cols-3 gap-1 p-1.5"
        >
          {OFFER_SOURCE_TABS.map((value) => (
            <TabsPrimitive.Tab
              key={value}
              value={value}
              render={
                <Tile
                  {...SOURCE_TILES[value]}
                  label={formatMessage({ id: `pages.offer.${value}.tab` })}
                  className="data-active:bg-secondary"
                />
              }
            />
          ))}
        </TabsPrimitive.List>

        {OFFER_SOURCE_TABS.map((value) => {
          const Illustration = ILLUSTRATIONS[value];
          return (
            <TabsContent
              key={value}
              value={value}
              className="surface flex flex-col gap-3 px-3 py-4 md:p-4"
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
                    <div className="rounded-xl bg-muted px-3 py-2.5">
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

              {page.errorMessage && (
                <Alert variant="destructive">
                  <AlertDescription>{page.errorMessage}</AlertDescription>
                </Alert>
              )}

              <Button
                pendingLabel={
                  page.pending && formatMessage({ id: "loading.offerSend" })
                }
                size="lg"
                className="md:self-center md:px-8"
                disabled={!page.canSubmit}
                onClick={page.submit}
              >
                <ScanSearchIcon aria-hidden="true" />
                {formatMessage({ id: "pages.offer.cta" })}
                <Pill className="bg-primary-foreground text-primary">
                  {formatMessage({ id: "common.free" })}
                </Pill>
              </Button>
            </TabsContent>
          );
        })}
      </Tabs>
    </section>
  );
}

/** UC-096 : sous la recherche d'offres, ce qui existait garde son titre. */
function FindOffersHeading() {
  const { formatMessage } = useI18n();
  const { isShown } = useFindOffersCard(null);
  return isShown ? (
    <h2 className="px-1 text-[0.9375rem] font-semibold">
      {formatMessage({ id: "jobSearches.newOffer.haveOne" })}
    </h2>
  ) : null;
}
