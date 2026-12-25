/** Les appels d'un groupe, tels que l'API les compte (UC-082). */
export interface AiUsage {
  calls: number;
  /** Les appels d'une même tâche n'en font qu'une. */
  actions: number;
  actionsWithKnownCost: number;
  knownCostUsdMicros: number;
  failedCalls: number;
}

/** Le coût moyen d'une action, ou `null` si aucun coût n'est connu. */
export const averageCostMicros = (usage: AiUsage): number | null =>
  usage.actionsWithKnownCost === 0
    ? null
    : usage.knownCostUsdMicros / usage.actionsWithKnownCost;

export const failureRate = (usage: AiUsage): number | null =>
  usage.calls === 0 ? null : usage.failedCalls / usage.calls;

/** UC-082 R7 : « inconnu » n'est jamais 0. */
export const knownCostMicros = (usage: AiUsage): number | null =>
  usage.actionsWithKnownCost === 0 ? null : usage.knownCostUsdMicros;
