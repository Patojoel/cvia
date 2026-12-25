import { PlusIcon, SendIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { PageLoader } from "@/components/feedback/Loaders";
import { AppShellActionBar } from "@/components/app-shell";
import { buttonVariants } from "@/components/ui/button";
import { QueryError } from "@/components/ui/query-error";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { DateBlock } from "../components/DateBlock";
import { PaperPlane } from "../components/PaperPlane";
import { useSentPage } from "./useSentPage";

/** La candidature est partie : un billet à garder, et la date de la relance. */
export function SentPageView() {
  const { formatMessage } = useI18n();
  const page = useSentPage();

  if (page.isError)
    return (
      <QueryError
        error={page.error}
        onRetry={page.retry}
        isRetrying={page.isRetrying}
      />
    );
  if (page.isLoading || !page.ticket)
    return <PageLoader label={formatMessage({ id: "loading.application" })} />;

  const { ticket } = page;
  return (
    <section className="flex flex-1 flex-col gap-3">
      <div className="mx-auto flex w-full max-w-xl flex-1 flex-col overflow-hidden rounded-3xl bg-highlight p-3 text-highlight-foreground md:flex-none md:p-6">
        <div className="relative h-44 shrink-0">
          <svg
            viewBox="0 0 390 330"
            aria-hidden="true"
            className="absolute top-0 left-0 h-full"
          >
            <path
              d="M-10 236C50 246 112 240 112 196S58 140 50 182s66 70 132 22 60-66 84-92"
              fill="none"
              strokeWidth="5"
              strokeLinecap="round"
              strokeDasharray="2 13"
              className="stroke-highlight-foreground"
            />
          </svg>
          <PaperPlane className="absolute top-2 left-33 h-32 animate-in duration-1000 ease-out fade-in slide-in-from-bottom-24 slide-in-from-left-full motion-reduce:animate-none" />
        </div>
        <h2
          role="status"
          className="pb-4 text-[2.5rem] leading-[1.02] font-extrabold tracking-tight text-balance"
        >
          {ticket.headline}
        </h2>

        <article className="surface animate-in duration-600 ease-out slide-in-from-bottom-16 motion-reduce:animate-none">
          <div className="flex flex-col gap-1 p-4">
            <h3 className="text-xl leading-tight font-bold">{ticket.title}</h3>
            {ticket.employer && (
              <p className="text-muted-foreground">{ticket.employer}</p>
            )}
            <dl className="grid grid-cols-2 gap-3 pt-3 text-sm text-muted-foreground">
              <div>
                <dt>{formatMessage({ id: "applications.sent.date" })}</dt>
                <dd className="text-base font-semibold text-foreground">
                  {ticket.sentAt}
                </dd>
              </div>
              <div>
                <dt>{formatMessage({ id: "applications.sent.by" })}</dt>
                <dd className="text-base font-semibold text-foreground">
                  {ticket.channel}
                </dd>
              </div>
            </dl>
          </div>
          <div aria-hidden="true" className="flex items-center">
            <span className="-ml-3 size-6 shrink-0 rounded-full bg-highlight" />
            <span className="mx-2 flex-1 border-t-3 border-dashed" />
            <span className="-mr-3 size-6 shrink-0 rounded-full bg-highlight" />
          </div>
          <div className="flex items-center gap-3 p-4">
            <DateBlock
              date={ticket.followUpOn}
              className="bg-header text-header-foreground"
            />
            <p className="leading-snug">
              {formatMessage({ id: "applications.sent.followUp" })}
            </p>
          </div>
        </article>
      </div>

      <AppShellActionBar>
        <div className="flex w-full flex-col gap-2 md:w-auto md:flex-row-reverse">
          <Link
            to={page.listHref}
            className={buttonVariants({ size: "lg", className: "md:px-8" })}
          >
            <SendIcon aria-hidden="true" />
            {formatMessage({ id: "applications.sent.seeAll" })}
          </Link>
          <Link
            to={page.newOfferHref}
            className={buttonVariants({ size: "lg", variant: "outline" })}
          >
            <PlusIcon aria-hidden="true" />
            {formatMessage({ id: "applications.sent.next" })}
          </Link>
        </div>
      </AppShellActionBar>
    </section>
  );
}
