/** État du service, tel que le renvoie `GET /health`. */
export type ApiHealth = "up" | "degraded";

export interface ApiStatus {
  health: ApiHealth;
  checkedAt: string;
}

/** Ce qu'il faut dire à l'utilisateur : rien quand tout va bien. */
export type StatusNotice = "offline" | "degraded";

export const statusNotice = (
  status: ApiStatus | undefined,
  readFailed: boolean,
): StatusNotice | null => {
  if (readFailed) return "offline";
  return status?.health === "degraded" ? "degraded" : null;
};
