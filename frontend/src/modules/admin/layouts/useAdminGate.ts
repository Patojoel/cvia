import { useGetMeQuery } from "@/modules/auth/infra/api/authApi";

import { adminAccess } from "../models/adminAccess";

/** RC2 : le rôle est relu à chaque entrée dans l'espace. */
export function useAdminGate() {
  const me = useGetMeQuery(undefined, { refetchOnMountOrArgChange: true });

  return {
    access: adminAccess(me.data, me.isError),
    error: me.error,
    isRetrying: me.isFetching,
    retry: () => void me.refetch(),
  };
}

export type AdminGateBehavior = ReturnType<typeof useAdminGate>;
