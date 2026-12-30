import type { AiRequest } from "../../models/aiRetry";

const KEY = "cv-ia:ai-requests";
const KEPT = 20;

interface Kept {
  /** L'id du CV demandé. */
  id: string;
  request: AiRequest;
}

const readAll = (): Kept[] => {
  try {
    const list: unknown = JSON.parse(localStorage.getItem(KEY) ?? "[]");
    return Array.isArray(list) ? (list as Kept[]) : [];
  } catch {
    return [];
  }
};

/**
 * Les dernières demandes de CV adapté et de traduction, gardées sur ce
 * téléphone pour pouvoir les refaire si l'IA échoue : des ids et une langue.
 */
export const aiRequestStorage = {
  remember: (id: string, request: AiRequest): void => {
    const others = readAll().filter((kept) => kept.id !== id);
    try {
      localStorage.setItem(
        KEY,
        JSON.stringify([{ id, request }, ...others].slice(0, KEPT)),
      );
    } catch {
      // Stockage plein ou indisponible : « Réessayer » fera sans.
    }
  },
  read: (id: string): AiRequest | null =>
    readAll().find((kept) => kept.id === id)?.request ?? null,
};
