import { CameraIcon, LinkIcon, PlusIcon, TextIcon } from "lucide-react";

import { AppShellActionBar } from "@/components/app-shell";
import {
  OfferCaptureIllustration,
  OfferLinkIllustration,
  OfferTextIllustration,
} from "@/components/illustrations";
import { Button } from "@/components/ui/button";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

const SOURCES = [
  { value: "link", icon: LinkIcon, Illustration: OfferLinkIllustration },
  {
    value: "capture",
    icon: CameraIcon,
    Illustration: OfferCaptureIllustration,
  },
  { value: "text", icon: TextIcon, Illustration: OfferTextIllustration },
] as const;

/** Nouvelle offre (PRD E09) : 3 onglets, Lien, Capture, Texte. L'analyse est gratuite (OFF-05). */
export function NewOfferPageView() {
  const { formatMessage } = useI18n();

  return (
    <section className="flex flex-1 flex-col gap-5">
      <h1 className="text-xl">{formatMessage({ id: "pages.offer.intro" })}</h1>

      <Tabs defaultValue="link">
        <TabsList>
          {SOURCES.map(({ value, icon: Icon }) => (
            <TabsTrigger key={value} value={value}>
              <Icon aria-hidden="true" />
              {formatMessage({ id: `pages.offer.${value}.tab` })}
            </TabsTrigger>
          ))}
        </TabsList>

        {SOURCES.map(({ value, Illustration }) => (
          <TabsContent
            key={value}
            value={value}
            className="flex flex-col items-center gap-3 rounded-xl border bg-card px-4 py-4 text-center"
          >
            <Illustration />
            <h2 className="text-lg">
              {formatMessage({ id: `pages.offer.${value}.title` })}
            </h2>
            <p className="max-w-sm text-sm text-muted-foreground">
              {formatMessage({ id: `pages.offer.${value}.body` })}
            </p>
          </TabsContent>
        ))}
      </Tabs>

      <AppShellActionBar>
        <div className="space-y-1 md:text-right">
          <Button
            size="lg"
            className="w-full md:w-auto md:px-8"
            disabled
            aria-describedby="offer-cta-hint"
          >
            <PlusIcon aria-hidden="true" />
            {formatMessage({ id: "pages.offer.cta" })}
            <span className="rounded-md bg-primary-foreground/20 px-2 py-0.5 text-xs">
              {formatMessage({ id: "common.free" })}
            </span>
          </Button>
          <p
            id="offer-cta-hint"
            className="text-center text-xs text-muted-foreground md:text-right"
          >
            {formatMessage({ id: "common.soon" })}
          </p>
        </div>
      </AppShellActionBar>
    </section>
  );
}
