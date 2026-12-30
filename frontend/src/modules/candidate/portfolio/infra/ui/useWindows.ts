import { useLocation, useNavigate, useSearchParams } from "react-router-dom";

/**
 * Les fenêtres par-dessus la page sont dites par l'adresse : « Retour » du
 * navigateur les ferme.
 */
export function useWindows() {
  // 1. Contexte
  const [params, setParams] = useSearchParams();
  const location = useLocation();
  const navigate = useNavigate();
  const pushed =
    (location.state as { isWindow?: boolean } | null)?.isWindow === true;

  // 6. Actions
  const open = (patch: Record<string, string>) => {
    const next = new URLSearchParams(params);
    for (const [key, value] of Object.entries(patch)) next.set(key, value);
    setParams(next, { state: { isWindow: true }, preventScrollReset: true });
  };
  const close = (key: string) => {
    if (pushed) return void navigate(-1);
    const next = new URLSearchParams(params);
    next.delete(key);
    setParams(next, { replace: true, preventScrollReset: true });
  };

  // 7. Contrat rendu à la vue
  return {
    window: params.get("open"),
    project: params.get("project"),
    open,
    close,
  };
}

export type WindowsBehavior = ReturnType<typeof useWindows>;
