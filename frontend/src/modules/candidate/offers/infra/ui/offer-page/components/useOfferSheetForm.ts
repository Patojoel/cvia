import { useState } from "react";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { canRetry } from "@/shared/errors/canRetry";
import type { ErrorState } from "@/shared/errors/getErrorState";

import {
  CONTRACT_TYPES,
  type JobOffer,
  type JobOfferSheet,
} from "../../../../models/JobOffer";
import { correctJobOfferSheetAsync } from "../../../../usecases/correct-job-offer-sheet/CorrectJobOfferSheetAsync";
import {
  OffersFactory,
  type OfferSheetFormValues,
} from "../../../repo/factory/OffersFactory";
import { offersErrorMessage } from "../../offersErrorMessage";

/** UC-053 : corriger la fiche dans une feuille du bas, gratuitement ; la version lue part avec. */
export function useOfferSheetForm(
  offer: Pick<JobOffer, "id" | "version">,
  sheet: JobOfferSheet,
) {
  // 1. Paramètres et outils
  const dispatch = useAppDispatch();
  const { formatMessage } = useI18n();

  // 3. État local
  const [isOpen, setOpen] = useState(false);
  const [values, setValues] = useState<OfferSheetFormValues>(() =>
    OffersFactory.toFormValues(sheet),
  );
  const [pending, setPending] = useState(false);
  const [error, setError] = useState<ErrorState | null>(null);

  // 5. Actions
  const save = async () => {
    if (pending) return;
    setPending(true);
    setError(null);
    const result = await dispatch(
      correctJobOfferSheetAsync(OffersFactory.toCorrectCommand(offer, values)),
    );
    setPending(false);
    if (correctJobOfferSheetAsync.fulfilled.match(result)) setOpen(false);
    else setError(result.payload ?? { kind: "unknown" });
  };

  // 7. Contrat rendu à la vue
  return {
    isOpen,
    open: () => {
      setValues(OffersFactory.toFormValues(sheet));
      setError(null);
      setOpen(true);
    },
    close: () => setOpen(false),
    values,
    set: <K extends keyof OfferSheetFormValues>(
      key: K,
      value: OfferSheetFormValues[K],
    ) => setValues((current) => ({ ...current, [key]: value })),
    contractTypes: CONTRACT_TYPES,
    canSave: values.title.trim() !== "" && !pending,
    pending,
    save: () => void save(),
    errorMessage: error ? offersErrorMessage(error, formatMessage) : null,
    retry:
      canRetry(error) && values.title.trim() !== ""
        ? () => void save()
        : undefined,
  };
}

export type OfferSheetFormBehavior = ReturnType<typeof useOfferSheetForm>;
