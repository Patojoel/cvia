import { MessageCircleIcon, Share2Icon } from "lucide-react";

import { AppShellActionBar, AppShellHero } from "@/components/app-shell";
import { Busy } from "@/components/feedback/Busy";
import { PageLoader } from "@/components/feedback/Loaders";
import { Button, buttonVariants } from "@/components/ui/button";
import { QueryError } from "@/components/ui/query-error";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import { ReferralCode } from "./components/ReferralCode";
import { ReferredList } from "./components/ReferredList";
import { useReferralPage } from "./useReferralPage";

/** Parrainage (PRD E19) : le total reçu, mon code, la règle, puis mes filleuls. */
export function ReferralPageView() {
  const { formatMessage } = useI18n();
  const page = useReferralPage();

  if (page.isError) {
    return (
      <QueryError
        error={page.error}
        onRetry={page.retry}
        isRetrying={page.isRetrying}
      />
    );
  }

  if (page.isInitialLoading || !page.referral) {
    return <PageLoader label={formatMessage({ id: "loading.referral" })} />;
  }

  const { referral } = page;

  return (
    <section className="flex flex-1 flex-col gap-3 md:gap-4">
      <Busy busy={page.isRefetching} className="flex flex-col gap-3 md:gap-4">
        <AppShellHero
          overlap
          className="items-center gap-0.5 text-center text-sm md:surface md:p-4"
        >
          <p>{formatMessage({ id: "referral.earned.label" })}</p>
          <p className="text-[2rem] leading-tight font-semibold">
            {formatMessage({
              id: "referral.earned.value",
              values: { count: referral.earnedCredits },
            })}
          </p>
        </AppShellHero>

        <ReferralCode
          code={referral.code}
          copy={page.copy}
          onCopy={page.copyCode}
        />

        <p className="px-1 text-sm">
          {formatMessage({
            id: "referral.rule",
            values: { count: referral.creditsEach },
          })}
        </p>

        <ReferredList referral={referral} />
      </Busy>

      {page.whatsappHref && (
        <AppShellActionBar>
          <div className="flex w-full flex-col gap-2 md:w-auto md:flex-row">
            <a
              href={page.whatsappHref}
              target="_blank"
              rel="noopener noreferrer"
              className={cn(buttonVariants({ size: "lg" }), "w-full md:w-auto")}
            >
              <MessageCircleIcon aria-hidden="true" />
              {formatMessage({ id: "referral.share.whatsapp" })}
            </a>
            {page.canShare && (
              <Button
                variant="outline"
                className="w-full md:w-auto"
                onClick={page.share}
              >
                <Share2Icon aria-hidden="true" />
                {formatMessage({ id: "referral.share.other" })}
              </Button>
            )}
          </div>
        </AppShellActionBar>
      )}
    </section>
  );
}
