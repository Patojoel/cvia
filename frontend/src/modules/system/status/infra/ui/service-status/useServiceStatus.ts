import { statusNotice } from "../../../models/ApiStatus";
import { useGetApiStatusQuery } from "../../api/statusApi";

/**
 * Prévient seulement quand le service ne répond pas ou répond mal : quand tout
 * va bien, rien ne s'affiche. Permet de réessayer.
 */
export function useServiceStatus() {
  const { data, isError, isFetching, refetch } = useGetApiStatusQuery();

  return {
    notice: statusNotice(data, isError),
    isRetrying: isFetching,
    retry: () => void refetch(),
  };
}

export type ServiceStatusBehavior = ReturnType<typeof useServiceStatus>;
