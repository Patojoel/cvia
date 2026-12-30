import type { BaseMessage } from "@/lib/i18n/lang/fr";

import type { AppStartListening } from "./listener";

/** Ce qu'une action réussie dit à l'écran : une clé i18n, traduite à l'affichage. */
export interface SuccessMessage {
  id: BaseMessage;
  values?: Record<string, string | number>;
}

/** L'affichage des annonces : le toast en application, un fake en test. */
export type Announce = (success: SuccessMessage) => void;

export interface SuccessAnnouncement {
  register(startListening: AppStartListening, announce: Announce): void;
}

/**
 * Annonce la réussite de `thunk` (`fulfilled`). Le texte est une clé, ou se
 * choisit d'après la demande et la réponse ; `null` : rien à dire.
 */
export function announceWhen<Returned, Arg>(
  thunk: {
    fulfilled: {
      match(
        action: unknown,
      ): action is { payload: Returned; meta: { arg: Arg } };
    };
  },
  message:
    | BaseMessage
    | ((arg: Arg, payload: Returned) => SuccessMessage | BaseMessage | null),
): SuccessAnnouncement {
  return {
    register: (startListening, announce) =>
      startListening({
        predicate: (action) => thunk.fulfilled.match(action),
        effect: (action) => {
          if (!thunk.fulfilled.match(action)) return;
          const said =
            typeof message === "function"
              ? message(action.meta.arg, action.payload)
              : message;
          if (said) announce(typeof said === "string" ? { id: said } : said);
        },
      }),
  };
}
