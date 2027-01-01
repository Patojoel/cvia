import { SmartphoneIcon } from "lucide-react";

import { BlockLoader } from "@/components/feedback/Loaders";
import { ListGroup } from "@/components/ui/list-group";
import { QueryError } from "@/components/ui/query-error";
import { Switch } from "@/components/ui/switch";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { PaymentMethodLogo } from "@/modules/candidate/credits/infra/ui/payment-method-logo/PaymentMethodLogo";
import { toPaymentMethodCode } from "@/modules/candidate/credits/models/Payment";

import { paymentMethodName } from "../../../../accounts/models/SupportAccount";
import { ConfirmSheet } from "../../../../components/ConfirmSheet";
import { WriteError } from "../../../../components/WriteError";
import { CountryPicker } from "../CountryPicker";
import { usePaymentMethodsPage } from "./usePaymentMethodsPage";

/** A05 : les moyens de paiement d'un pays. */
export function PaymentMethodsView() {
  const { formatMessage } = useI18n();
  const page = usePaymentMethodsPage();

  return (
    <section className="mx-auto flex w-full max-w-2xl flex-1 flex-col gap-3">
      <CountryPicker admin={page.admin} />

      {page.isLoading ? (
        <BlockLoader label={formatMessage({ id: "admin.loading.methods" })} />
      ) : page.isError ? (
        <QueryError error={page.error} onRetry={page.retryWrite} />
      ) : page.isEmpty ? (
        <div className="flex flex-col items-center gap-2 p-4 text-center">
          <SmartphoneIcon
            aria-hidden="true"
            className="size-10 text-muted-foreground"
          />
          <p>{formatMessage({ id: "admin.methods.empty" })}</p>
        </div>
      ) : (
        <>
          <ListGroup>
            {page.methods.map((method) => (
              <li key={method.method} className="not-last:border-b">
                <label className="flex min-h-16 items-center gap-3 px-3 py-2">
                  <PaymentMethodLogo
                    method={toPaymentMethodCode(method.method)}
                  />
                  <span className="flex min-w-0 flex-1 flex-col">
                    <span className="text-sm font-medium">
                      {paymentMethodName(method.method)}
                    </span>
                    <span
                      aria-live="polite"
                      className="text-xs text-muted-foreground"
                    >
                      {page.pendingMethod === method.method
                        ? formatMessage({ id: "admin.loading.save" })
                        : formatMessage({
                            id: method.isOpen
                              ? "admin.methods.open"
                              : "admin.methods.closed",
                            values: { provider: method.provider },
                          })}
                    </span>
                  </span>
                  <Switch
                    checked={method.isOpen}
                    disabled={page.isStale}
                    onCheckedChange={(open) => page.toggle(method.method, open)}
                  />
                </label>
              </li>
            ))}
          </ListGroup>
          {page.closing === null && (
            <WriteError error={page.writeError} onRetry={page.retryWrite} />
          )}
          <p className="px-1 text-[0.8125rem] text-muted-foreground">
            {formatMessage({ id: "admin.methods.rule" })}
          </p>
        </>
      )}

      <ConfirmSheet
        open={page.closing !== null}
        title={formatMessage({ id: "admin.methods.lastTitle" })}
        description={formatMessage({
          id: "admin.methods.lastDescription",
          values: { country: page.admin.name },
        })}
        confirmLabel={formatMessage({ id: "admin.closeTopUp" })}
        cancelLabel={formatMessage({
          id: "admin.methods.keep",
          values: { method: paymentMethodName(page.closing ?? "") },
        })}
        pendingLabel={
          page.pendingMethod !== null &&
          formatMessage({ id: "admin.loading.save" })
        }
        onConfirm={page.confirmClose}
        onCancel={page.cancelClose}
      >
        <WriteError error={page.writeError} onRetry={page.retryWrite} />
      </ConfirmSheet>
    </section>
  );
}
