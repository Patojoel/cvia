import { useEffect, useRef, useState } from "react";

import { useAppDispatch } from "@/app/store/hooks";
import { announceSuccess } from "@/app/store/toast-announce";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useGetMeQuery } from "@/modules/auth/infra/api/authApi";
import { editGlobalCvAsync } from "@/modules/candidate/cvs/usecases/edit-global-cv/EditGlobalCvAsync";
import {
  ADDRESS_LIMITS,
  toAddress,
  typeAddress,
} from "@/modules/public/portfolio-site/models/siteAddress";
import { portfolioSitePath } from "@/modules/public/portfolio-site/models/siteLinks";
import { useDebouncedValue } from "@/shared/hooks/useDebouncedValue";

import { addressStatus, canTakeAddress } from "../../../models/siteAddress";
import {
  addressRetry,
  type AddressAction,
  type FailedAddressAction,
} from "../../../models/retry";
import { withSiteLink } from "../../../models/siteCvLink";
import type { PublishSiteCommand } from "../../../usecases/publish-site/PublishSiteCommand";
import { publishSiteAsync } from "../../../usecases/publish-site/PublishSiteAsync";
import { unpublishSiteAsync } from "../../../usecases/unpublish-site/UnpublishSiteAsync";
import { useCheckPortfolioAddressQuery } from "../../api/portfolioApi";
import {
  portfolioLocalStorage,
  type SiteDraft,
} from "../../storage/portfolioLocalStorage";
import { portfolioErrorMessage } from "../portfolioErrorMessage";
import { copyAddress, shareAddress } from "../share";
import type { MySiteBehavior } from "../useMySite";

/** Le temps laissé à la frappe avant de demander si l'adresse est libre. */
const CHECK_DELAY_MS = 500;
/** Le temps de voir « En ligne » avant la suite. */
const DONE_MS = 900;

/**
 * UC-110 : l'adresse, ses réglages, la mise en ligne et le retrait. Tant que
 * rien n'est envoyé, les choix restent sur le téléphone.
 */
export function useSiteAddress(
  mine: MySiteBehavior,
  publishIntent: "publish" | "journey" = "publish",
) {
  // 1. Contexte
  const dispatch = useAppDispatch();
  const { formatMessage } = useI18n();

  // 2. Accès
  const userId = useGetMeQuery().data?.id ?? "anonymous";

  // 3. État local
  const [typed, setTyped] = useState<SiteDraft>({});
  const [phase, setPhase] = useState<"idle" | "sending" | "done">("idle");
  const [isRemoving, setIsRemoving] = useState(false);
  const [isAsking, setIsAsking] = useState(false);
  const [isAdding, setIsAdding] = useState(false);
  const [failed, setFailed] = useState<FailedAddressAction | null>(null);
  const timer = useRef<number>(undefined);
  useEffect(() => () => window.clearTimeout(timer.current), []);

  // 4. Lectures
  const site = mine.portfolio?.site ?? null;
  const draft = { ...portfolioLocalStorage.readSite(userId), ...typed };
  const input =
    draft.address ?? site?.address ?? mine.portfolio?.suggestedAddress ?? "";
  const address = toAddress(input);
  const settled = useDebouncedValue(address, CHECK_DELAY_MS);
  const check = useCheckPortfolioAddressQuery(settled, {
    skip: settled.length < ADDRESS_LIMITS.min || settled === site?.address,
    refetchOnMountOrArgChange: true,
  });

  // 5. Dérivées
  const status = addressStatus({
    address,
    savedAddress: site?.address ?? null,
    check: check.currentData,
    isError: check.isError && settled === address,
  });
  const showsPhone = draft.showsPhone ?? site?.showsPhone ?? false;
  const isListed = draft.isListed ?? site?.isListed ?? false;
  const isOnline = site?.isOnline === true;
  // Ce qui est en ligne se partage ; pas la saisie en cours.
  const path = portfolioSitePath(isOnline ? site.address : address);
  const url = `${window.location.origin}${path}`;
  const links =
    isOnline && mine.globalCv
      ? withSiteLink(mine.globalCv.document.links, url)
      : null;

  // 6. Actions
  const change = (patch: SiteDraft) => {
    setFailed(null);
    const next = { ...draft, ...patch };
    setTyped(next);
    portfolioLocalStorage.writeSite(userId, next);
  };
  const send = async (
    intent: PublishSiteCommand["intent"],
  ): Promise<boolean> => {
    setFailed(null);
    setPhase("sending");
    const result = await dispatch(
      publishSiteAsync({ address, showsPhone, isListed, intent }),
    );
    if (publishSiteAsync.rejected.match(result)) {
      setPhase("idle");
      setFailed({
        action: intent === "settings" ? "settings" : "publish",
        error: result.payload ?? { kind: "unknown" },
      });
      return false;
    }
    portfolioLocalStorage.writeSite(userId, null);
    setTyped({});
    // Des réglages gardés ferment leur fenêtre : seule la mise en ligne se fête.
    if (intent === "settings") {
      setPhase("idle");
      return true;
    }
    setPhase("done");
    timer.current = window.setTimeout(() => setPhase("idle"), DONE_MS);
    return true;
  };
  const remove = async () => {
    setIsRemoving(true);
    setFailed(null);
    const result = await dispatch(unpublishSiteAsync());
    setIsRemoving(false);
    if (unpublishSiteAsync.rejected.match(result))
      setFailed({
        action: "remove",
        error: result.payload ?? { kind: "unknown" },
      });
    else setIsAsking(false);
  };
  const addToCv = async () => {
    const cv = mine.globalCv;
    if (!cv || !links) return;
    setIsAdding(true);
    setFailed(null);
    const result = await dispatch(
      editGlobalCvAsync({
        version: cv.version,
        document: { ...cv.document, links },
        announcement: "success.portfolioAddressOnCv",
      }),
    );
    setIsAdding(false);
    if (editGlobalCvAsync.rejected.match(result))
      setFailed({
        action: "addToCv",
        error: result.payload ?? { kind: "unknown" },
      });
  };

  const toRetry = addressRetry(failed, {
    canPublish: canTakeAddress(status),
    isAsking,
    canAddToCv: links !== null,
  });
  // Vrai : des réglages sont passés, leur fenêtre peut se fermer.
  const retryOf: Record<AddressAction, () => Promise<boolean>> = {
    settings: () => send("settings"),
    publish: () => send(publishIntent).then(() => false),
    remove: () => remove().then(() => false),
    addToCv: () => addToCv().then(() => false),
  };

  // 7. Contrat rendu à la vue
  return {
    input,
    changeAddress: (value: string) => change({ address: typeAddress(value) }),
    maxLength: ADDRESS_LIMITS.max,
    status,
    shownUrl: `${window.location.host}${portfolioSitePath(address)}`,
    url,
    isOnline,
    changesAddress: isOnline && address !== site.address,
    showsPhone,
    changePhone: (value: boolean) => change({ showsPhone: value }),
    hasPhone: !!mine.globalCv?.document.identity.phone,
    isListed,
    changeListed: (value: boolean) => change({ isListed: value }),
    canPublish: canTakeAddress(status),
    publish: () => void send(publishIntent),
    /** En ligne, les réglages partent ; hors ligne, ils attendent la mise en ligne. */
    saveSettings: (): Promise<boolean> => {
      if (isOnline) return send("settings");
      portfolioLocalStorage.writeSite(userId, { ...draft, address });
      announceSuccess({ id: "success.portfolioAddressKept" });
      return Promise.resolve(true);
    },
    phase,
    copy: () => void copyAddress(url),
    share: () =>
      void shareAddress(
        formatMessage({ id: "portfolio.address.message" }),
        url,
      ),
    canAddToCv: links !== null,
    addToCv: () => void addToCv(),
    isAdding,
    isAsking,
    askRemove: () => {
      setFailed(null);
      setIsAsking(true);
    },
    keepOnline: () => {
      setIsAsking(false);
      setFailed(null);
    },
    remove: () => void remove(),
    isRemoving,
    errorMessage: failed
      ? portfolioErrorMessage(failed.error, formatMessage)
      : null,
    retry: toRetry ? retryOf[toRetry] : undefined,
  };
}

export type SiteAddressBehavior = ReturnType<typeof useSiteAddress>;
