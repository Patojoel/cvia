import { useState } from "react";
import { useNavigate } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { useCountryName } from "@/lib/i18n/hooks/useCountryName";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useLanguage } from "@/lib/i18n/hooks/useLanguage";
import {
  countryGroups,
  sortByName,
} from "@/modules/candidate/job-searches/models/Countries";

import { useAdminWrite } from "../../../../../components/useAdminWrite";
import { adminPaths } from "../../../../../routes/adminRoutes";
import {
  listFileIssue,
  type ListFileIssue,
} from "../../../../models/SourceListFile";
import { importJobSourcesAsync } from "../../../../usecases/import-job-sources/ImportJobSourcesAsync";

/** La liste ne dit pas de quel pays elle parle : on le demande. */
const UNSAID = "JOB_SOURCE_LIST_COUNTRY_UNSAID";

/** UC-119 R2 à R5 : un pays, un fichier, puis les sites ajoutés. */
export function useImportSources() {
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const { formatMessage } = useI18n();
  const { locale } = useLanguage();
  const countryName = useCountryName();
  const write = useAdminWrite();

  const [countryCode, setCountryCode] = useState("");
  const [file, setFile] = useState<File | null>(null);
  const [issue, setIssue] = useState<ListFileIssue | null>(null);

  const isCountryUnsaid = write.error?.code === UNSAID;
  const send = async (isCountryConfirmed: boolean) => {
    if (!file || !countryCode) return;
    const command = {
      countryCode,
      file,
      fileName: file.name,
      isCountryConfirmed,
    };
    const isDone = await write.run(() =>
      dispatch(importJobSourcesAsync(command)).unwrap(),
    );
    if (isDone) void navigate(adminPaths.countrySources(countryCode));
  };

  return {
    countryCode,
    countryName: countryCode ? countryName(countryCode) : "",
    countryGroups: countryGroups("CM").map((group) => ({
      key: group.key,
      label:
        group.key === "mine"
          ? undefined
          : formatMessage({ id: `jobSearches.countries.${group.key}` }),
      items: sortByName(group.codes, countryName, locale).map((code) => ({
        value: code,
        label: countryName(code),
      })),
    })),
    pickCountry: (code: string) => {
      write.clearError();
      setCountryCode(code);
    },
    changeCountry: () => {
      write.clearError();
      setCountryCode("");
    },
    fileName: file?.name ?? "",
    issue,
    pickFile: (picked: File | undefined) => {
      if (!picked) return;
      write.clearError();
      const found = listFileIssue(picked);
      setIssue(found);
      setFile(found ? null : picked);
    },
    isCountryUnsaid,
    error: isCountryUnsaid ? null : write.error,
    canSend: file !== null && countryCode !== "",
    isSending: write.isSubmitting,
    send: () => void send(isCountryUnsaid),
  };
}

export type ImportSourcesBehavior = ReturnType<typeof useImportSources>;
