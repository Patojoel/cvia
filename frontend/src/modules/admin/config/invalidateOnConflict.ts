import { api } from "@/app/store/api";
import type { CacheInvalidation } from "@/app/store/invalidate-when";
import type { ErrorState } from "@/shared/errors/getErrorState";

type ApiTags = Parameters<typeof api.util.invalidateTags>[0];

/** Refusé parce que la donnée a changé entre-temps (409) : on la relit. */
export function invalidateOnConflict(
  thunk: {
    rejected: { match(action: unknown): action is { payload: unknown } };
  },
  tags: ApiTags,
): CacheInvalidation {
  return {
    register: (startListening) =>
      startListening({
        predicate: (action) =>
          thunk.rejected.match(action) &&
          (action.payload as ErrorState | undefined)?.code ===
            "CONCURRENCY_CONFLICT",
        effect: (_action, listenerApi) => {
          listenerApi.dispatch(api.util.invalidateTags(tags));
        },
      }),
  };
}
