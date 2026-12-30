import { useRef, useState } from "react";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { generateUuid } from "@/shared/utils/generateUuid";

import {
  findLink,
  publicPagePath,
  publicPageUrl,
  whatsappHref,
  type PageRef,
} from "../../../models/PublicLink";
import { shareRetry, type FailedShareAction } from "../../../models/shareRetry";
import { closePublicLinkAsync } from "../../../usecases/close-public-link/ClosePublicLinkAsync";
import { savePublicLinkAsync } from "../../../usecases/save-public-link/SavePublicLinkAsync";
import { useListMyPublicLinksQuery } from "../../api/sharingApi";
import { sharingErrorMessage } from "../sharingErrorMessage";

/** UC-100 : ouvrir, montrer, partager et fermer le lien d'une page. */
export function useShareLink(page: PageRef) {
  // 1. Contexte
  const dispatch = useAppDispatch();
  const { formatMessage } = useI18n();

  // 3. État local
  const newLinkId = useRef<string | null>(null);
  const [isOpen, setIsOpen] = useState(false);
  const [phoneChoice, setPhoneChoice] = useState<boolean | null>(null);
  const [isSaving, setIsSaving] = useState(false);
  const [isConfirming, setIsConfirming] = useState(false);
  const [isClosing, setIsClosing] = useState(false);
  const [closedId, setClosedId] = useState<string | null>(null);
  const [failed, setFailed] = useState<FailedShareAction | null>(null);
  const [copy, setCopy] = useState<"done" | "failed" | null>(null);

  // 4. Lectures : seulement quand le panneau est ouvert.
  const query = useListMyPublicLinksQuery(undefined, { skip: !isOpen });

  // 5. Dérivées
  const found = findLink(query.data ?? [], page);
  const link = found && found.id !== closedId ? found : null;
  const url = link ? publicPageUrl(window.location.origin, link.token) : null;
  const message = formatMessage({ id: `sharing.message.${page.kind}` });

  // 6. Actions
  const save = async (showsPhone: boolean) => {
    newLinkId.current ??= generateUuid();
    setPhoneChoice(showsPhone);
    setIsSaving(true);
    setFailed(null);
    const result = await dispatch(
      savePublicLinkAsync({
        linkId: link?.id ?? newLinkId.current,
        kind: page.kind,
        tailoredCvId: page.tailoredCvId,
        showsPhone,
      }),
    );
    setIsSaving(false);
    if (savePublicLinkAsync.rejected.match(result)) {
      setPhoneChoice(null);
      setFailed({
        action: "save",
        showsPhone,
        error: result.payload ?? { kind: "unknown" },
      });
    } else newLinkId.current = null;
  };

  const close = async () => {
    if (!link) return;
    setIsClosing(true);
    setFailed(null);
    const result = await dispatch(closePublicLinkAsync({ linkId: link.id }));
    setIsClosing(false);
    if (closePublicLinkAsync.fulfilled.match(result)) {
      setClosedId(link.id);
      setIsConfirming(false);
      setPhoneChoice(null);
    } else
      setFailed({
        action: "close",
        error: result.payload ?? { kind: "unknown" },
      });
  };

  const copyUrl = async () => {
    setCopy(null);
    try {
      await navigator.clipboard.writeText(url ?? "");
      setCopy("done");
    } catch {
      setCopy("failed");
    }
  };

  const toRetry = shareRetry(failed, {
    hasLink: !!link,
    isConfirming,
    phoneChoice,
  });
  const retry = !toRetry
    ? undefined
    : toRetry.action === "close"
      ? () => void close()
      : () => void save(toRetry.showsPhone);

  // 7. Contrat rendu à la vue
  return {
    isOpen,
    setOpen: (open: boolean) => {
      setIsOpen(open);
      setIsConfirming(false);
      setFailed(null);
      setCopy(null);
    },
    isLoading: query.isLoading,
    isError: query.isError,
    queryError: query.error,
    isRetrying: query.isFetching,
    retry: () => void query.refetch(),
    url,
    viewHref: link ? publicPagePath(link.token) : null,
    showsPhone: phoneChoice ?? link?.showsPhone ?? false,
    /** Sans lien, l'interrupteur ne fait que préparer le choix. */
    changePhone: (showsPhone: boolean) =>
      link ? void save(showsPhone) : setPhoneChoice(showsPhone),
    create: () => void save(phoneChoice ?? false),
    isSaving:
      isSaving || (!link && query.isFetching && query.data !== undefined),
    canShare: typeof navigator !== "undefined" && "share" in navigator,
    share: () => {
      if (url)
        // Fermer la feuille de partage du téléphone n'est pas une erreur.
        void navigator.share({ text: message, url }).catch(() => undefined);
    },
    whatsappHref: url ? whatsappHref(message, url) : null,
    copy,
    copyUrl: () => void copyUrl(),
    isConfirming,
    askClose: () => setIsConfirming(true),
    keepLink: () => {
      setIsConfirming(false);
      setFailed(null);
    },
    close: () => void close(),
    isClosing,
    errorMessage: failed
      ? sharingErrorMessage(failed.error, formatMessage)
      : null,
    retryAction: retry,
  };
}

export type ShareLinkBehavior = ReturnType<typeof useShareLink>;
