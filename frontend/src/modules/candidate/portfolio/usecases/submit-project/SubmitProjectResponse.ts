import type { ErrorState } from "@/shared/errors/getErrorState";

export type SubmitProjectResponse =
  /** La réalisation elle-même est refusée : rien n'est parti. */
  | { status: "refused"; error: ErrorState }
  /** Enregistrée ; `failed` : les photos à renvoyer. */
  | { status: "saved"; failed: number; error: ErrorState | null };
