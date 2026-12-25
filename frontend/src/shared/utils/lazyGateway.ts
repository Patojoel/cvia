import { InternetErrorException } from "@/shared/exceptions/InternetErrorException";

/**
 * Un gateway dont l'adaptateur HTTP n'est téléchargé qu'au premier appel : les
 * écrans peu utilisés ne pèsent pas sur le premier chargement (budget, CLAUDE.md).
 * Toutes les méthodes du port doivent rendre une promesse.
 */
export function lazyGateway<T extends object>(load: () => Promise<T>): T {
  let loaded: Promise<T> | undefined;
  return new Proxy({} as T, {
    get:
      (_target, name) =>
      async (...args: unknown[]) => {
        loaded ??= load().catch(() => {
          loaded = undefined;
          throw new InternetErrorException();
        });
        const gateway = await loaded;
        const method = gateway[name as keyof T] as (
          ...values: unknown[]
        ) => unknown;
        return method.apply(gateway, args);
      },
  });
}
