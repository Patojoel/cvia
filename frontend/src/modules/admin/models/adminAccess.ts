export type AdminAccess = "loading" | "error" | "denied" | "granted";

/**
 * Qui entre dans l'espace admin (UC-072). Sans réponse de `/me`, on ne conclut
 * pas « introuvable » : on propose de réessayer.
 */
export function adminAccess(
  me: { isAdmin: boolean } | undefined,
  isError: boolean,
): AdminAccess {
  if (me) return me.isAdmin ? "granted" : "denied";
  return isError ? "error" : "loading";
}
