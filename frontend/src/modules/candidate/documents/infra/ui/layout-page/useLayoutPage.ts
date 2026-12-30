import { skipToken } from "@reduxjs/toolkit/query";
import { useState } from "react";
import { useNavigate } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { useCountryName } from "@/lib/i18n/hooks/useCountryName";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useGetMeQuery } from "@/modules/auth/infra/api/authApi";
import { useGetMyGlobalCvQuery } from "@/modules/candidate/cvs/infra/api/cvsApi";
import { canRetry } from "@/shared/errors/canRetry";
import type { ErrorState } from "@/shared/errors/getErrorState";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import {
  cvFileName,
  defaultCvLanguage,
  formatAllowsPhoto,
  type CvFileKind,
  type CvFormat,
  type CvLanguage,
  type CvTemplate,
} from "../../../models/CvLayout";
import { photoVersion, RETOUCH_COST } from "../../../models/CvPhoto";
import { DEFAULT_CV_STYLE, styleKey } from "../../../models/CvStyle";
import { downloadCvDocumentAsync } from "../../../usecases/download-cv-document/DownloadCvDocumentAsync";
import { saveCvLayoutAsync } from "../../../usecases/save-cv-layout/SaveCvLayoutAsync";
import {
  useGetMyCvLayoutQuery,
  useGetMyCvPhotoQuery,
  useGetMyCvPreviewQuery,
  useGetMyCvStyleQuery,
} from "../../api/documentsApi";
import { documentsErrorMessage } from "../documentsErrorMessage";
import { releaseFile, saveFile } from "../saveFile";

type Panel = "template" | "style" | "format" | "photo" | "titles";
type Done = "downloaded" | "shared" | null;

const MIME: Record<CvFileKind, string> = {
  pdf: "application/pdf",
  docx: "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
};

/**
 * UC-041 à UC-045 sur un seul écran : l'aperçu exact de la première page en
 * haut, les réglages en dessous (modèle, format, photo, langue des titres),
 * et le téléchargement ou le partage sans changer d'écran. Chaque réglage est
 * mémorisé aussitôt ; tout est gratuit.
 */
export function useLayoutPage() {
  // 1. Paramètres et outils
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const { formatMessage, language: appLanguage } = useI18n();
  const countryName = useCountryName();

  // 2. Lectures
  const layoutQuery = useGetMyCvLayoutQuery();
  const photoQuery = useGetMyCvPhotoQuery();
  const cvQuery = useGetMyGlobalCvQuery();
  // L'apparence enregistrée : sa clé fait relire l'aperçu du serveur (UC-048).
  const styleQuery = useGetMyCvStyleQuery();
  const { data: me } = useGetMeQuery();
  const layout = layoutQuery.data;
  const photo = photoQuery.data ?? null;

  // 3. État local : les réglages en cours (mémorisés à chaque changement).
  const [choice, setChoice] = useState<{
    template?: CvTemplate;
    format?: CvFormat;
    showPhoto?: boolean;
  }>({});
  const [language, setLanguage] = useState<CvLanguage>(
    defaultCvLanguage(appLanguage),
  );
  const [panel, setPanel] = useState<Panel>("template");
  const [pending, setPending] = useState<CvFileKind | "share" | null>(null);
  const [done, setDone] = useState<Done>(null);
  // L'échec d'une action, et laquelle : « Réessayer » la refait.
  const [failed, setFailed] = useState<{
    action: CvFileKind | "share" | "layout";
    error: ErrorState;
  } | null>(null);

  // 4. Valeurs dérivées
  const template = choice.template ?? layout?.template;
  const format = choice.format ?? layout?.format;
  const showPhoto = choice.showPhoto ?? layout?.showPhoto ?? true;
  const settings =
    template && format ? { template, format, showPhoto, language } : null;
  const preview = useGetMyCvPreviewQuery(
    settings
      ? {
          ...settings,
          version: photo ? photoVersion(photo) : "none",
          style: styleKey(styleQuery.data ?? DEFAULT_CV_STYLE),
        }
      : skipToken,
  );
  const fullName = cvQuery.data?.document.identity.fullName ?? "";

  // 5. Actions
  const remember = async (next: typeof choice) => {
    if (!template || !format) return;
    setChoice({ ...choice, ...next });
    setFailed(null);
    const result = await dispatch(
      saveCvLayoutAsync({
        template: next.template ?? template,
        format: next.format ?? format,
        showPhoto: next.showPhoto ?? showPhoto,
      }),
    );
    if (!saveCvLayoutAsync.fulfilled.match(result))
      setFailed({
        action: "layout",
        error: result.payload ?? { kind: "unknown" },
      });
  };

  const fetchFile = async (
    kind: CvFileKind,
    action: CvFileKind | "share" = kind,
  ): Promise<string | null> => {
    if (!settings) return null;
    setPending(action);
    setFailed(null);
    setDone(null);
    const result = await dispatch(
      downloadCvDocumentAsync({ kind, ...settings }),
    );
    setPending(null);
    if (downloadCvDocumentAsync.fulfilled.match(result))
      return result.payload.url;
    setFailed({ action, error: result.payload ?? { kind: "unknown" } });
    return null;
  };

  const download = async (kind: CvFileKind) => {
    const url = await fetchFile(kind);
    if (!url) return;
    saveFile(url, cvFileName(fullName, kind));
    setDone("downloaded");
    releaseFile(url);
  };

  const share = async () => {
    const url = await fetchFile("pdf", "share");
    if (!url) return;
    const name = cvFileName(fullName, "pdf");
    const blob = await (await fetch(url)).blob();
    const file = new File([blob], name, { type: MIME.pdf });
    try {
      if (navigator.canShare?.({ files: [file] })) {
        await navigator.share({ files: [file], title: name });
        setDone("shared");
      } else {
        saveFile(url, name);
        setDone("downloaded");
      }
    } catch (shareError: unknown) {
      // Le candidat a fermé la feuille de partage : rien à signaler.
      if (!(
        shareError instanceof DOMException && shareError.name === "AbortError"
      )) {
        saveFile(url, name);
        setDone("downloaded");
      }
    } finally {
      releaseFile(url);
    }
  };

  /** La même action, avec les réglages à l'écran maintenant. */
  const actions: Record<CvFileKind | "share" | "layout", () => void> = {
    layout: () => void remember({}),
    pdf: () => void download("pdf"),
    docx: () => void download("docx"),
    share: () => void share(),
  };

  // 7. Contrat rendu à la vue
  return {
    isLoading: layoutQuery.isLoading || cvQuery.isLoading,
    isError: layoutQuery.isError || cvQuery.isError,
    queryError: layoutQuery.error ?? cvQuery.error,
    isRetrying: layoutQuery.isFetching || cvQuery.isFetching,
    retry: () => {
      void layoutQuery.refetch();
      void cvQuery.refetch();
    },
    preview: {
      url: preview.data,
      isLoading: preview.isLoading,
      isRefreshing: preview.isFetching && !preview.isLoading,
      isError: preview.isError,
      error: preview.error,
      retry: () => void preview.refetch(),
    },
    panel,
    choosePanel: (value: string) => setPanel(value as Panel),
    templates: layout?.templates ?? [],
    template,
    chooseTemplate: (value: string) =>
      void remember({ template: value as CvTemplate }),
    formats: layout?.formats ?? [],
    format,
    suggested: layout?.suggestedFormat,
    country: me ? countryName(me.countryCode) : null,
    chooseFormat: (value: string) =>
      void remember({ format: value as CvFormat }),
    photo: {
      allowed: format ? formatAllowsPhoto(format) : false,
      exists: photo !== null,
      version: photo ? photoVersion(photo) : null,
      retouched: photo?.usesRetouched ?? false,
      shown: showPhoto,
      toggle: (checked: boolean) => void remember({ showPhoto: checked }),
      edit: () => void navigate(candidatePaths.cvPhotoEdit),
      retouch: () => void navigate(candidatePaths.cvRetouch),
      retouchCost: RETOUCH_COST,
    },
    language,
    chooseLanguage: (value: string) =>
      setLanguage(value === "en" ? "en" : "fr"),
    pending,
    done,
    errorMessage: failed
      ? documentsErrorMessage(failed.error, formatMessage)
      : null,
    retryAction:
      failed && canRetry(failed.error) ? actions[failed.action] : undefined,
    downloadPdf: () => void download("pdf"),
    downloadWord: () => void download("docx"),
    share: () => void share(),
  };
}

export type LayoutPageBehavior = ReturnType<typeof useLayoutPage>;
