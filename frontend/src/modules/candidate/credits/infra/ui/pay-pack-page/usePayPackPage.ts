import { useState, type FormEvent } from "react";
import { useNavigate, useParams } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import {
  useGetMeQuery,
  useListCountriesQuery,
} from "@/modules/auth/infra/api/authApi";
import {
  isValidNationalNumber,
  nationalDigits,
} from "@/modules/auth/models/phoneNumber";
import { canRetry } from "@/shared/errors/canRetry";
import type { ErrorState } from "@/shared/errors/getErrorState";
import { generateUuid } from "@/shared/utils/generateUuid";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import { packSizeOf, priceInMajorUnits } from "../../../models/CreditPack";
import {
  findPack,
  isAnotherPayer,
  isPaymentAttemptSpent,
  payerNumberFrom,
  usableMethods,
  type PaymentMethodCode,
} from "../../../models/Payment";
import { startPaymentAsync } from "../../../usecases/start-payment/StartPaymentAsync";
import {
  useGetMyCreditPacksQuery,
  useGetMyCreditsQuery,
  useGetMyPaymentMethodsQuery,
} from "../../api/creditsApi";

type UsableMethod = Exclude<PaymentMethodCode, "other">;

/**
 * UC-023 (E18) : payer un pack. Le pack vient de la liste du pays (R2), le
 * numéro payeur est prérempli avec celui du compte (R5), et la clé
 * d'idempotence est gardée pour les renvois de la même demande : même
 * opérateur, même numéro (R7).
 */
export function usePayPackPage() {
  // 1. Paramètres et outils
  const { packId = "" } = useParams();
  const navigate = useNavigate();
  const dispatch = useAppDispatch();
  const { formatNumber } = useI18n();

  // 2. Lectures
  const packsQuery = useGetMyCreditPacksQuery();
  const methodsQuery = useGetMyPaymentMethodsQuery();
  const meQuery = useGetMeQuery();
  const countriesQuery = useListCountriesQuery();
  const queries = [packsQuery, methodsQuery, meQuery, countriesQuery];
  // À part : sans le solde, on peut payer quand même.
  const creditsQuery = useGetMyCreditsQuery();

  // 3. État local
  const [chosenMethod, setChosenMethod] = useState<UsableMethod | null>(null);
  const [editedPayer, setEditedPayer] = useState<string | null>(null);
  const [idempotencyKey, setIdempotencyKey] = useState(generateUuid);
  const [triedOnce, setTriedOnce] = useState(false);
  const [pending, setPending] = useState(false);
  const [error, setError] = useState<ErrorState | null>(null);

  // 4. Valeurs dérivées (règles dans models/)
  const me = meQuery.data;
  const country = countriesQuery.data?.find((c) => c.code === me?.countryCode);
  const currency = packsQuery.data?.currency ?? null;
  const pack = findPack(packsQuery.data?.packs ?? [], packId);
  const methods = usableMethods(methodsQuery.data ?? []) as UsableMethod[];
  const method =
    chosenMethod && methods.includes(chosenMethod) ? chosenMethod : methods[0];
  const payer =
    editedPayer ??
    payerNumberFrom(me?.phoneNumber ?? null, country?.dialCode ?? "");
  const payerValid = !!country && isValidNationalNumber(country, payer);
  const priceLabel =
    pack && currency
      ? formatNumber(priceInMajorUnits(pack.priceMinor, currency), {
          style: "currency",
          currency,
        })
      : "";

  // 5. Actions
  const submit = async () => {
    setTriedOnce(true);
    setError(null);
    if (!pack || !method || !payerValid) return;

    setPending(true);
    const result = await dispatch(
      startPaymentAsync({
        idempotencyKey,
        packId: pack.id,
        credits: pack.credits,
        priceMinor: pack.priceMinor,
        method,
        payerNationalNumber: nationalDigits(payer),
      }),
    );
    setPending(false);
    if (startPaymentAsync.fulfilled.match(result)) {
      void navigate(candidatePaths.payment(result.payload.paymentId));
    } else {
      const refusal = result.payload ?? { kind: "unknown" as const };
      if (isPaymentAttemptSpent(refusal)) setIdempotencyKey(generateUuid());
      setError(refusal);
    }
  };

  // 6. États de l'écran
  const isError = queries.some((query) => query.isError);
  const isInitialLoading =
    !isError && queries.some((query) => query.data === undefined);

  // 7. Contrat rendu à la vue
  return {
    isInitialLoading,
    isError,
    loadError: queries.find((query) => query.isError)?.error,
    isRetrying: queries.some((query) => query.isFetching),
    retry: () => queries.forEach((query) => void query.refetch()),
    /** R1 : un compte sans numéro vérifié ne peut pas payer. */
    isPhoneRequired: !!me && me.phoneNumber === null,
    isPackMissing: packsQuery.data !== undefined && !pack,
    /** Le refus reste expliqué quand les packs relus ne le contiennent plus. */
    isPackWithdrawn: error?.code === "CREDIT_PACK_UNAVAILABLE",
    hasNoMethod: methodsQuery.data !== undefined && methods.length === 0,
    pack,
    packSize: pack
      ? packSizeOf(pack, packsQuery.data?.packs ?? [])
      : ("medium" as const),
    priceLabel,
    balanceAfter:
      pack && creditsQuery.data && !creditsQuery.isError
        ? creditsQuery.data.balance + pack.credits
        : null,
    dialCode: country?.dialCode ?? "",
    nationalNumberLength: country?.nationalNumberLength ?? 0,
    methods,
    method,
    selectMethod: (value: unknown) => {
      const next = methods.find((m) => m === value);
      if (!next || next === method) return;
      setChosenMethod(next);
      // Un autre opérateur est une autre demande : une nouvelle clé (R7).
      setIdempotencyKey(generateUuid());
    },
    payer,
    setPayer: (value: string) => {
      if (isAnotherPayer(payer, value)) setIdempotencyKey(generateUuid());
      setEditedPayer(value);
    },
    payerInvalid: triedOnce && !payerValid,
    pending,
    error,
    /** Au toucher seulement, avec la même clé tant que la demande est la même (R7). */
    retryPayment:
      canRetry(error) && pack && method && payerValid
        ? () => void submit()
        : undefined,
    submit: (event?: FormEvent) => {
      event?.preventDefault();
      void submit();
    },
  };
}

export type PayPackPageBehavior = ReturnType<typeof usePayPackPage>;
