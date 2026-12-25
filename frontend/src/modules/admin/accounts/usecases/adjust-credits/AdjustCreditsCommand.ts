import type { CorrectionReason } from "../../models/SupportAccount";

export interface AdjustCreditsCommand {
  userId: string;
  /** Signé : positif pour ajouter, négatif pour retirer. */
  amount: number;
  reason: CorrectionReason;
  comment: string;
  /** Paiement ou tâche corrigée ; `null` pour les autres motifs. */
  sourceId: string | null;
  /** Générée à l'ouverture du formulaire : un renvoi ne corrige pas deux fois. */
  idempotencyKey: string;
}
