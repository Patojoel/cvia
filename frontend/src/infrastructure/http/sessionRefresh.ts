import { API_BASE_URL } from "@/app/config/env";

const REFRESH_URL = `${API_BASE_URL.replace(/\/+$/, "")}/auth/session/refresh`;
const LOCK_NAME = "cvia-refresh";

let pending: Promise<boolean> | null = null;

/** Un renouvellement : 409 (deux renouvellements croisés) se relance une fois. */
async function callRefresh(): Promise<boolean> {
  for (let attempt = 0; attempt < 2; attempt += 1) {
    try {
      const response = await fetch(REFRESH_URL, {
        method: "POST",
        headers: { Accept: "application/json", "X-CvIa-Request": "1" },
        credentials: "same-origin",
      });
      if (response.status !== 409) return response.ok;
    } catch {
      return false;
    }
  }
  return false;
}

/**
 * Renouvelle la session (cookie HttpOnly `cvia_rt`, UC-005). Un seul
 * renouvellement à la fois dans l'onglet, et entre onglets grâce à
 * `navigator.locks` : deux onglets ne rejouent pas le même jeton.
 * Rend `true` si un nouvel accès court a été posé.
 */
export function refreshSession(): Promise<boolean> {
  pending ??= (async () => {
    const locks = globalThis.navigator?.locks;
    return locks ? locks.request(LOCK_NAME, callRefresh) : callRefresh();
  })().finally(() => {
    pending = null;
  });

  return pending;
}

/** Les routes d'authentification ne déclenchent jamais de renouvellement. */
export const isAuthRoute = (url: string): boolean =>
  /(^|\/)auth\//.test(url.replace(/^\/+/, ""));

/**
 * UC-100 : les routes sans compte (`public/…`). Elles ne renouvellent jamais de
 * session et n'envoient aucun cookie : le visiteur reste anonyme.
 */
export const isPublicRoute = (url: string): boolean => /^\/*public\//.test(url);
