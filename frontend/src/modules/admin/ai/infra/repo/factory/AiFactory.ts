import type { components } from "@/shared/api/openapi";

import { periodRange } from "../../../../models/period";
import type { AiCosts, AiCostsQuery } from "../../../models/AiCosts";
import type { PromptFamily } from "../../../models/PromptFamily";
import type { ActivatePromptVersionCommand } from "../../../usecases/activate-prompt-version/ActivatePromptVersionCommand";

export type AiCostsApiDto = components["schemas"]["AiCostsReadModel"];
export type PromptsApiDto = components["schemas"]["PromptsReadModel"];
type ActivateApiDto = components["schemas"]["ActivatePromptVersionRequest"];

/** Ce que rend l'API quand le compte de l'appel n'existe plus. */
const UNKNOWN_KEY = "unknown";

export const AiFactory = {
  toCostsApi: ({ period, groupBy }: AiCostsQuery, now: Date) => ({
    ...periodRange(period, now),
    groupBy,
  }),

  fromCostsApi: (dto: AiCostsApiDto): AiCosts => ({
    lines: dto.rows.map((row) => ({
      ...row,
      key: row.key === UNKNOWN_KEY ? null : row.key,
    })),
    totals: dto.totals,
    revenue: dto.revenue.map((revenue) => ({ ...revenue })),
    costToRevenueRatio: dto.costToRevenueRatio,
  }),

  fromPromptsApi: (dto: PromptsApiDto): PromptFamily[] =>
    dto.prompts.map((family) => ({
      ...family,
      versions: [...family.versions].reverse(),
    })),

  toActivateApi: ({
    activeVersion,
    version,
  }: ActivatePromptVersionCommand): ActivateApiDto => ({
    activeVersion,
    version,
  }),
};
