import { api } from "./api";
import type { AppStartListening } from "./listener";

type ApiTags = Parameters<typeof api.util.invalidateTags>[0];

/** Ce qu'une écriture change dans le cache, déclaré une fois pour toutes. */
export interface CacheInvalidation {
  register(startListening: AppStartListening): void;
}

/**
 * Relit `tags` quand `thunk` réussit (`fulfilled`), et seulement si `when`
 * l'accepte. Un refus (`rejected`) ne relit rien.
 */
export function invalidateWhen<Returned>(
  thunk: {
    fulfilled: { match(action: unknown): action is { payload: Returned } };
  },
  tags: ApiTags,
  when: (payload: Returned) => boolean = () => true,
): CacheInvalidation {
  return {
    register: (startListening) =>
      startListening({
        predicate: (action) => thunk.fulfilled.match(action),
        effect: (action, listenerApi) => {
          if (!thunk.fulfilled.match(action) || !when(action.payload)) return;
          listenerApi.dispatch(api.util.invalidateTags(tags));
        },
      }),
  };
}
