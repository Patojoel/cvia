import { useEffect } from "react";
import { useLocation, useNavigate, useSearchParams } from "react-router-dom";

import {
  previousStep,
  readStep,
  type JourneyStep,
} from "../../../models/portfolioJourney";
import { portfolioLocalStorage } from "../../storage/portfolioLocalStorage";
import { useSiteAddress } from "../address/useSiteAddress";
import { useProjects } from "../projects/useProjects";
import { useMySite } from "../useMySite";
import { useWindows } from "../useWindows";

/**
 * UC-116 : le parcours guidé. L'étape est dans l'adresse, pour que « Retour » du
 * navigateur marche, et gardée sur le téléphone pour reprendre après la croix.
 */
export function usePortfolioJourney() {
  // 1. Contexte
  const navigate = useNavigate();
  const location = useLocation();
  const [params, setParams] = useSearchParams();
  const windows = useWindows();

  // 4. Lectures
  const mine = useMySite();
  const projects = useProjects(mine, windows);
  const address = useSiteAddress(mine, "journey");
  const { userId } = projects;

  // 5. Dérivées
  const asked = readStep(params.get("step"));
  const step =
    asked ?? readStep(portfolioLocalStorage.readStep(userId)) ?? "style";
  const previous = previousStep(step);

  // Parler à l'extérieur : l'adresse dit l'étape, le téléphone la retient.
  useEffect(() => {
    portfolioLocalStorage.writeStep(userId, step);
    if (!asked) setParams({ step }, { replace: true });
  }, [userId, step, asked, setParams]);

  // 6. Actions
  const goTo = (next: JourneyStep) =>
    setParams({ step: next }, { state: { fromStep: true } });
  const back = () => {
    if (!previous) return;
    if ((location.state as { fromStep?: boolean } | null)?.fromStep)
      void navigate(-1);
    else setParams({ step: previous }, { replace: true });
  };

  // 7. Contrat rendu à la vue
  return {
    mine,
    projects,
    address,
    step,
    goTo,
    back: previous ? back : null,
    isAddressOpen: windows.window === "address",
    openAddress: () => windows.open({ open: "address" }),
    closeAddress: () => windows.close("open"),
  };
}

export type PortfolioJourneyBehavior = ReturnType<typeof usePortfolioJourney>;
