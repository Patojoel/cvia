import { useEffect, useState } from "react";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { useGetMyGlobalCvQuery } from "../../../../cvs/infra/api/cvsApi";
import { downloadCoverLetterAsync } from "../../../../cvs/usecases/download-cover-letter/DownloadCoverLetterAsync";
import { useGetMyCvLayoutQuery } from "../../../../documents/infra/api/documentsApi";
import { useCvPaperSettings } from "../../../../documents/infra/ui/components/useCvPaperSettings";
import { saveFile } from "../../../../documents/infra/ui/saveFile";
import { cvFileName } from "../../../../documents/models/CvLayout";
import { downloadCvDocumentAsync } from "../../../../documents/usecases/download-cv-document/DownloadCvDocumentAsync";
import { filesStatus } from "../../../models/applyFlow";

export const PDF = "application/pdf";

interface ReadyFile {
  url: string;
  name: string;
}

/**
 * Le CV, et la lettre si elle est écrite, préparés dès l'ouverture du message :
 * ils doivent être sur l'appareil avant que l'e-mail ou WhatsApp s'ouvre, car le
 * téléphone met alors cette page en pause.
 */
export function useApplicationFiles({
  tailoredCvId,
  language,
  hasLetter,
}: {
  /** `null` : le CV global. */
  tailoredCvId: string | null;
  language: "fr" | "en";
  hasLetter: boolean;
}) {
  // 1. Paramètres et outils
  const dispatch = useAppDispatch();
  const { formatMessage } = useI18n();

  // 2. Lectures
  const paper = useCvPaperSettings();
  const layout = useGetMyCvLayoutQuery();
  const globalCv = useGetMyGlobalCvQuery();
  const { template, format, showPhoto } = paper.options ?? {};
  const letterId = hasLetter ? tailoredCvId : null;

  // 3. État local
  const [attempt, setAttempt] = useState(0);
  const [urls, setUrls] = useState<{ cv: string; letter: string | null }>();
  const [hasFailed, setHasFailed] = useState(false);

  // 6. Effets
  useEffect(() => {
    if (!template || !format || showPhoto === undefined) return;
    let isGone = false;
    const received: string[] = [];
    const receive = (url: string) => {
      if (isGone) URL.revokeObjectURL(url);
      else received.push(url);
      return url;
    };
    const load = async () => {
      const [cv, letter] = await Promise.all([
        dispatch(
          downloadCvDocumentAsync({
            template,
            format,
            showPhoto,
            kind: "pdf",
            language,
            tailoredCvId: tailoredCvId ?? undefined,
          }),
        )
          .unwrap()
          .then(({ url }) => receive(url)),
        letterId
          ? dispatch(
              downloadCoverLetterAsync({ tailoredCvId: letterId, kind: "pdf" }),
            )
              .unwrap()
              .then(receive)
          : null,
      ]);
      if (!isGone) setUrls({ cv, letter });
    };
    load().catch(() => {
      if (!isGone) setHasFailed(true);
    });
    return () => {
      isGone = true;
      received.forEach((url) => URL.revokeObjectURL(url));
    };
  }, [
    attempt,
    dispatch,
    format,
    language,
    letterId,
    showPhoto,
    tailoredCvId,
    template,
  ]);

  // 4. Valeurs dérivées
  /** Les noms des fichiers, connus avant qu'ils soient prêts. */
  const names = (withLetter: boolean): string[] => {
    const cvName = cvFileName(
      globalCv.data?.document.identity.fullName ?? "",
      "pdf",
    );
    const letterName = cvName.replace(
      /CV\.pdf$/,
      `${formatMessage({ id: "cvs.letter.fileSuffix" })}.pdf`,
    );
    return withLetter && letterId ? [cvName, letterName] : [cvName];
  };

  const files = (withLetter: boolean): ReadyFile[] => {
    if (!urls) return [];
    const [cvName = "", letterName] = names(withLetter);
    return [
      { url: urls.cv, name: cvName },
      ...(letterName && urls.letter
        ? [{ url: urls.letter, name: letterName }]
        : []),
    ];
  };

  return {
    status: filesStatus({
      isReady: !!urls,
      hasFailed,
      hasLayoutFailed: layout.isError && !layout.data,
    }),
    names,
    save: (withLetter: boolean) =>
      files(withLetter).forEach(({ url, name }) => saveFile(url, name)),
    /** Les fichiers à passer à une autre application. */
    read: (withLetter: boolean): Promise<File[]> =>
      Promise.all(
        files(withLetter).map(
          async ({ url, name }) =>
            new File([await (await fetch(url)).blob()], name, { type: PDF }),
        ),
      ),
    retry: () => {
      setHasFailed(false);
      if (layout.isError) void layout.refetch();
      setAttempt((current) => current + 1);
    },
  };
}

export type ApplicationFiles = ReturnType<typeof useApplicationFiles>;
