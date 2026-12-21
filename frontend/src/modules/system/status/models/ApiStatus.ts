/** État du service, tel que le renvoie `GET /health`. */
export type ApiHealth = "up" | "degraded";

export interface ApiStatus {
  health: ApiHealth;
  checkedAt: string;
}
