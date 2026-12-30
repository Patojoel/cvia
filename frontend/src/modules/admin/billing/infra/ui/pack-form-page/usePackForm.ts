import { skipToken } from "@reduxjs/toolkit/query";
import { useState, type FormEvent } from "react";
import { useNavigate, useParams } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { generateUuid } from "@/shared/utils/generateUuid";

import { useAdminWrite } from "../../../../components/useAdminWrite";
import { adminPaths } from "../../../../routes/adminRoutes";
import {
  packPreview,
  readPackDraft,
  toPackDraft,
  type PackDraft,
  type PackIssues,
} from "../../../models/AdminCreditPack";
import { addPackAsync } from "../../../usecases/add-credit-pack/AddCreditPackAsync";
import { featurePackAsync } from "../../../usecases/feature-credit-pack/FeatureCreditPackAsync";
import { revisePackAsync } from "../../../usecases/revise-credit-pack/ReviseCreditPackAsync";
import { setPackSaleAsync } from "../../../usecases/set-credit-pack-sale/SetCreditPackSaleAsync";
import { useGetCountryPacksQuery } from "../../api/billingApi";
import { useAdminCountry } from "../useAdminCountry";

const NO_ISSUES: PackIssues = {};

/** UC-077 à UC-079 : créer ou modifier un pack, le mettre en avant, en vente ou non. */
export function usePackForm() {
  const { packId } = useParams();
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const admin = useAdminCountry();
  const countryCode = admin.country?.code;
  const query = useGetCountryPacksQuery(countryCode ?? skipToken, {
    refetchOnMountOrArgChange: true,
  });
  const data = query.isError ? undefined : query.currentData;
  const pack = data?.packs.find((item) => item.id === packId);

  // Seuls les champs touchés : le reste suit la donnée relue.
  const [edits, setEdits] = useState<Partial<PackDraft>>({});
  const [showIssues, setShowIssues] = useState(false);
  const [newId] = useState(generateUuid);
  const [confirmingWithdrawal, setConfirmingWithdrawal] = useState(false);
  const save = useAdminWrite();
  const sale = useAdminWrite();
  const feature = useAdminWrite();

  const currency = data?.currency ?? "XAF";
  const draft: PackDraft = { ...toPackDraft(pack, currency), ...edits };
  const read = readPackDraft(draft, currency);
  const isBusy = save.isSubmitting || sale.isSubmitting || feature.isSubmitting;

  /** RC5 : après un refus « modifié entre-temps », la saisie laisse place aux valeurs à jour. */
  const dropEditsOnConflict = (dispatched: Promise<unknown>) =>
    dispatched.catch((failure: { code?: string }) => {
      if (failure.code === "CONCURRENCY_CONFLICT") setEdits({});
      throw failure;
    });

  const send = async () => {
    if (!data || !countryCode || isBusy) return;
    if ("issues" in read) {
      setShowIssues(true);
      return;
    }
    const { position, ...values } = read.values;
    const common = { countryCode, version: data.version, ...values };
    const ok = await save.run(() =>
      dropEditsOnConflict(
        pack
          ? dispatch(
              revisePackAsync({ ...common, packId: pack.id, position }),
            ).unwrap()
          : dispatch(addPackAsync({ ...common, id: newId })).unwrap(),
      ),
    );
    // La liste montre le pack créé ou modifié.
    if (ok) void navigate(adminPaths.packList(countryCode), { replace: true });
  };

  const setSale = async (onSale: boolean, confirmCloseTopUp: boolean) => {
    if (!data || !countryCode || !pack || isBusy) return;
    const command = {
      countryCode,
      packId: pack.id,
      onSale,
      confirmCloseTopUp,
      version: data.version,
    };
    await sale.run(async () => {
      try {
        await dispatch(setPackSaleAsync(command)).unwrap();
      } catch (failure: unknown) {
        // UC-079 R3 : le dernier pack en vente demande une confirmation.
        if ((failure as { code?: string }).code !== "LAST_CREDIT_PACK_ON_SALE")
          throw failure;
        setConfirmingWithdrawal(true);
        return;
      }
      setConfirmingWithdrawal(false);
    });
  };

  const isFeatured = !!pack && data?.featuredPackId === pack.id;
  const toggleFeatured = () => {
    if (!data || !countryCode || !pack || isBusy) return;
    const command = {
      countryCode,
      packId: isFeatured ? null : pack.id,
      version: data.version,
    };
    void feature.run(() => dispatch(featurePackAsync(command)).unwrap());
  };
  // Le geste raté est celui que l'écran propose encore : la confirmation
  // ouverte, sinon le bouton de mise en vente.
  const retrySale = () =>
    void (confirmingWithdrawal
      ? setSale(false, true)
      : setSale(!pack?.isOnSale, false));

  return {
    isNew: !packId,
    admin,
    pack,
    currency,
    draft,
    edit: (change: Partial<PackDraft>) => {
      setEdits((current) => ({ ...current, ...change }));
      save.clearError();
    },
    issues: showIssues && "issues" in read ? read.issues : NO_ISSUES,
    preview: packPreview(draft, currency),
    submit: (event: FormEvent) => {
      event.preventDefault();
      void send();
    },
    retrySave: () => void send(),
    retrySale,
    isSubmitting: save.isSubmitting,
    saveError: save.error,
    isFeatured,
    isFeaturing: feature.isSubmitting,
    featureError: feature.error,
    toggleFeatured,
    isChangingSale: sale.isSubmitting,
    saleError: sale.error,
    putOnSale: () => void setSale(true, false),
    withdraw: () => void setSale(false, false),
    confirmingWithdrawal,
    confirmWithdrawal: () => void setSale(false, true),
    cancelWithdrawal: () => {
      setConfirmingWithdrawal(false);
      sale.clearError();
    },
    isLoading: admin.isInitialLoading || query.isLoading,
    isStale: query.isFetching,
    isError: admin.isError || query.isError,
    error: admin.error ?? query.error,
    isMissing: !!packId && !!data && !pack && !query.isFetching,
    retry: () => {
      admin.retry();
      if (countryCode) void query.refetch();
    },
  };
}

export type PackFormBehavior = ReturnType<typeof usePackForm>;
