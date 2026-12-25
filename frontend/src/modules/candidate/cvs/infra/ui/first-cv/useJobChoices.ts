import { useEffect, useMemo } from "react";
import { shallowEqual } from "react-redux";

import { useAppDispatch, useAppSelector } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { defaultCvLanguage } from "@/modules/candidate/documents/models/CvLayout";

import type { JobChoices } from "../../../models/CvChoices";
import { cvsApi } from "../../api/cvsApi";

const { getJobChoices } = cvsApi.endpoints;

/**
 * UC-093 : les réponses proposées pour ces métiers, demandées dès qu'ils sont
 * connus. Un échec ne se dit pas : les choix préparés et la case à remplir
 * suffisent (R7).
 */
export function useJobChoices(titles: readonly string[]) {
  const dispatch = useAppDispatch();
  const language = defaultCvLanguage(useI18n().language);
  const key = [...new Set(titles.map((title) => title.trim()))]
    .filter((title) => title.length > 1)
    .join("\n");
  const jobs = useMemo(() => (key ? key.split("\n") : []), [key]);

  useEffect(() => {
    const queries = jobs.map((title) =>
      dispatch(getJobChoices.initiate({ title, language })),
    );
    return () => queries.forEach((query) => query.unsubscribe());
  }, [dispatch, jobs, language]);

  const answers = useAppSelector(
    (state) =>
      jobs.map((title) => getJobChoices.select({ title, language })(state)),
    shallowEqual,
  );
  const answerFor = (title: string) => answers[jobs.indexOf(title.trim())];

  return {
    for: (title: string): JobChoices | undefined => answerFor(title)?.data,
    isLoading: (title: string): boolean => answerFor(title)?.isLoading ?? false,
  };
}
