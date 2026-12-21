import { v7 } from "uuid";

/**
 * Identifiant d'une entité créée côté front (UUID v7, trié par date de création).
 * Ce n'est pas un secret : jamais pour un compte, une session, un OTP, un paiement,
 * un mouvement de crédits ou une tâche IA (ids générés par le backend, CLAUDE.md).
 */
export const generateUuid = (): string => v7();
