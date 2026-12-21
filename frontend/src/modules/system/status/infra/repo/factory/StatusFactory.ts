import type { ApiStatus } from "../../../models/ApiStatus";

/** Toutes les conversions du module. */
export class StatusFactory {
  /** Convertit la réponse texte de `GET /health` (`Healthy`, `Degraded`) en entité. */
  static fromHealth(body: string, checkedAt: Date): ApiStatus {
    return {
      health: body.trim() === "Healthy" ? "up" : "degraded",
      checkedAt: checkedAt.toISOString(),
    };
  }
}
