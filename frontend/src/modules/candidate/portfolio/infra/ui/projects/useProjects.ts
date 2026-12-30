import { useRef, useState, type RefObject } from "react";

import { useGetMeQuery } from "@/modules/auth/infra/api/authApi";

import { canAddProject, PORTFOLIO_LIMITS } from "../../../models/Portfolio";
import { portfolioLocalStorage } from "../../storage/portfolioLocalStorage";
import type { MySiteBehavior } from "../useMySite";
import type { WindowsBehavior } from "../useWindows";

/**
 * La liste des réalisations et l'ouverture de l'une d'elles. Une nouvelle
 * commence par ses photos (UC-116 R4).
 */
export function useProjects(mine: MySiteBehavior, windows: WindowsBehavior) {
  // 2. Accès
  const userId = useGetMeQuery().data?.id ?? "anonymous";

  // 3. État local : les photos choisies, et la carte à mettre en avant.
  const [files, setFiles] = useState<File[]>([]);
  const [highlighted, setHighlighted] = useState<string | null>(null);
  const [newId, setNewId] = useState<string | null>(null);

  // 5. Dérivées
  const { portfolio } = mine;
  const projects = portfolio?.projects ?? [];
  const opened = windows.project;
  // L'id d'une nouvelle réalisation reste le même tant que sa fenêtre est ouverte,
  // même une fois enregistrée : ses photos en échec y sont encore.
  if (opened === "new" && newId === null)
    setNewId(portfolioLocalStorage.newProjectId(userId));
  if (opened !== "new" && newId !== null) setNewId(null);
  const openedId = opened === "new" ? newId : opened;

  // 6. Actions
  const add = (chosen: File[]) => {
    setFiles(chosen);
    setHighlighted(null);
    windows.open({ project: "new" });
  };

  // 7. Contrat rendu à la vue
  return {
    userId,
    projects,
    canAdd: !!portfolio && canAddProject(portfolio),
    maxImages: PORTFOLIO_LIMITS.images,
    highlighted,
    add,
    edit: (projectId: string) => {
      setFiles([]);
      windows.open({ project: projectId });
    },
    /** La fenêtre ouverte, ou `null`. */
    form: openedId ? { projectId: openedId, files } : null,
    close: () => {
      setFiles([]);
      windows.close("project");
    },
    done: (projectId: string) => {
      setFiles([]);
      setHighlighted(projectId);
      windows.close("project");
    },
  };
}

export type ProjectsBehavior = ReturnType<typeof useProjects>;

/** Le sélecteur de photos du téléphone ; le ref reste dans la vue. */
export function usePhotoInput(): [
  RefObject<HTMLInputElement | null>,
  () => void,
] {
  const input = useRef<HTMLInputElement>(null);
  return [input, () => input.current?.click()];
}
