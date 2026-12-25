import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { useAmounts } from "../../../components/useAmounts";
import {
  averageCostMicros,
  failureRate,
  type AiUsage,
} from "../../models/AiUsage";
import { isPrompt, parsePromptVersion } from "../../models/PromptFamily";

/** Comment écrire des appels et nommer une version de prompt : A07 et A08. */
export function useUsageText() {
  const { formatMessage, formatNumber } = useI18n();
  const { usd, percent } = useAmounts();

  const prompt = (name: string) =>
    isPrompt(name) ? formatMessage({ id: `admin.prompt.${name}` }) : name;

  return {
    prompt,
    versionNumber: (name: string) => {
      const parsed = parsePromptVersion(name);
      return parsed
        ? formatMessage({
            id: "admin.prompts.version",
            values: { number: parsed.number },
          })
        : name;
    },
    promptVersion: (name: string) => {
      const parsed = parsePromptVersion(name);
      return parsed
        ? formatMessage({
            id: "admin.costs.promptVersion",
            values: { prompt: prompt(parsed.prompt), number: parsed.number },
          })
        : name;
    },
    /** « 412 appels · 0,0012 USD par action · 3 % d'échecs » */
    usage: (usage: AiUsage) => {
      const average = averageCostMicros(usage);
      const failures = failureRate(usage);
      return [
        formatMessage({
          id: "admin.costs.calls",
          values: { count: usage.calls, number: formatNumber(usage.calls) },
        }),
        average !== null &&
          formatMessage({
            id: "admin.costs.average",
            values: { cost: usd(average) },
          }),
        failures !== null &&
          formatMessage({
            id: "admin.costs.failures",
            values: { rate: percent(failures) },
          }),
      ]
        .filter((part) => part !== false)
        .join(" · ");
    },
  };
}
