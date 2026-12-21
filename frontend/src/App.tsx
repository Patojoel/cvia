import { useMemo } from "react";
import { RouterProvider } from "react-router-dom";

import { AppRouter } from "@/app/router/appRouter";
import type { AppStore } from "@/app/store/create-store";
import { useAppSelector } from "@/app/store/hooks";
import { Toaster } from "@/components/ui/toast";

const App = ({ appStore }: { appStore: AppStore }) => {
  const isRehydrated = useAppSelector((state) => state._persist.rehydrated);

  const router = useMemo(
    () => (isRehydrated ? AppRouter({ store: appStore }) : null),
    [isRehydrated, appStore],
  );

  if (!router) return null;

  return (
    <Toaster>
      <RouterProvider router={router} />
    </Toaster>
  );
};

export default App;
