import { skipToken } from "@reduxjs/toolkit/query";
import { useState } from "react";

import { useAppDispatch } from "@/app/store/hooks";

import { useAdminWrite } from "../../../../components/useAdminWrite";
import { setPaymentMethodOpenAsync } from "../../../usecases/set-payment-method-open/SetPaymentMethodOpenAsync";
import { useGetCountryPaymentMethodsQuery } from "../../api/billingApi";
import { useAdminCountry } from "../useAdminCountry";

/** UC-080 : ouvrir ou fermer les moyens de paiement d'un pays. */
export function usePaymentMethodsPage() {
  const dispatch = useAppDispatch();
  const admin = useAdminCountry();
  const query = useGetCountryPaymentMethodsQuery(
    admin.country?.code ?? skipToken,
    { refetchOnMountOrArgChange: true },
  );
  const data = query.isError ? undefined : query.currentData;
  const [asked, setAsked] = useState<{
    method: string;
    isOpen: boolean;
  } | null>(null);
  /** Le dernier moyen ouvert, en attente de confirmation (R3). */
  const [closing, setClosing] = useState<string | null>(null);
  const write = useAdminWrite();

  const set = async (
    method: string,
    isOpen: boolean,
    confirmCloseTopUp: boolean,
  ) => {
    const countryCode = admin.country?.code;
    if (!data || !countryCode || write.isSubmitting) return;
    setAsked({ method, isOpen });
    const command = {
      countryCode,
      method,
      isOpen,
      confirmCloseTopUp,
      version: data.version,
    };
    await write.run(async () => {
      try {
        await dispatch(setPaymentMethodOpenAsync(command)).unwrap();
      } catch (failure: unknown) {
        if ((failure as { code?: string }).code !== "LAST_PAYMENT_METHOD_OPEN")
          throw failure;
        setClosing(method);
        return;
      }
      setClosing(null);
    });
  };

  return {
    admin,
    methods: data?.methods ?? [],
    pendingMethod: write.isSubmitting ? (asked?.method ?? null) : null,
    // Sous la confirmation ouverte, c'est la fermeture confirmée qui repart.
    retryWrite: asked
      ? () => void set(asked.method, asked.isOpen, closing === asked.method)
      : undefined,
    toggle: (method: string, isOpen: boolean) =>
      void set(method, isOpen, false),
    closing,
    confirmClose: () => {
      if (closing) void set(closing, false, true);
    },
    cancelClose: () => {
      setClosing(null);
      write.clearError();
    },
    writeError: write.error,
    isLoading: admin.isInitialLoading || query.isLoading,
    isStale: query.isFetching || write.isSubmitting,
    isError: admin.isError || query.isError,
    error: admin.error ?? query.error,
    isEmpty: data?.methods.length === 0,
    retry: () => {
      admin.retry();
      if (admin.country) void query.refetch();
    },
  };
}

export type PaymentMethodsPageBehavior = ReturnType<
  typeof usePaymentMethodsPage
>;
