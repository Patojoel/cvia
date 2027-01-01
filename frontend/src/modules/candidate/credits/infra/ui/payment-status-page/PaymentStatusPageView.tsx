import { WalletIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { Mascot } from "@/components/mascot";
import { LoadingBar, PageLoader } from "@/components/feedback/Loaders";
import { AppShellActionBar } from "@/components/app-shell";
import { buttonVariants } from "@/components/ui/button";
import { QueryError } from "@/components/ui/query-error";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import { creditsErrorMessage } from "../creditsErrorMessage";
import { PaymentMethodLogo } from "../payment-method-logo/PaymentMethodLogo";
import { TimeLeft } from "./TimeLeft";
import { usePaymentStatusPage } from "./usePaymentStatusPage";

/** UC-023 : valider sur le téléphone, puis l'issue (reçu, refusé, sans réponse). */
export function PaymentStatusPageView() {
  const { formatMessage } = useI18n();
  const page = usePaymentStatusPage();

  if (page.isNotFound) {
    return (
      <section className="surface flex flex-col items-start gap-3 p-4">
        <p className="text-sm">
          {creditsErrorMessage(
            { kind: "notFound", code: "PAYMENT_NOT_FOUND" },
            formatMessage,
          )}
        </p>
        <Link
          to={candidatePaths.credits}
          className={buttonVariants({ variant: "outline" })}
        >
          <WalletIcon aria-hidden="true" />
          {formatMessage({ id: "pages.credits.payment.seeCredits" })}
        </Link>
      </section>
    );
  }

  if (page.isError) {
    return (
      <QueryError
        error={page.error}
        onRetry={page.retry}
        isRetrying={page.isRetrying}
      />
    );
  }

  if (page.isInitialLoading || !page.payment || !page.status) {
    return <PageLoader label={formatMessage({ id: "loading.payment" })} />;
  }

  const { status, payment } = page;

  return (
    <section className="flex flex-1 flex-col items-center justify-center gap-4 text-center">
      {status === "pending" ? (
        <div className="flex items-end justify-center">
          <PaymentMethodLogo
            method={payment.method}
            variant="full"
            className="h-32"
          />
          <Mascot mood="wait" className="-ml-4 w-26" />
        </div>
      ) : (
        <Mascot
          mood={status === "confirmed" ? "yes" : "sorry"}
          className="w-40"
        />
      )}
      <div className="flex flex-col items-center gap-2" aria-live="polite">
        <h2 className="text-xl">
          {formatMessage({ id: `pages.credits.payment.${status}.title` })}
        </h2>
        <p className="max-w-sm text-[0.9375rem] text-muted-foreground">
          {formatMessage({
            id: `pages.credits.payment.${status}.body`,
            values: {
              price: page.priceLabel,
              method: page.methodLabel,
              count: payment.credits,
            },
          })}
        </p>
      </div>
      {status === "pending" && (
        <>
          <TimeLeft payment={payment} />
          <LoadingBar />
        </>
      )}

      <AppShellActionBar>
        <Link
          to={candidatePaths.credits}
          className={buttonVariants({
            size: "lg",
            variant: status === "pending" ? "outline" : "default",
            className: "w-full md:w-auto md:px-8",
          })}
        >
          <WalletIcon aria-hidden="true" />
          {formatMessage({
            id:
              status === "failed" || status === "expired"
                ? "pages.credits.payment.retry"
                : "pages.credits.payment.seeCredits",
          })}
        </Link>
      </AppShellActionBar>
    </section>
  );
}
