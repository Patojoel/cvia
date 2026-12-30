import { configureStore } from "@reduxjs/toolkit";
import localForage from "localforage";
import {
  FLUSH,
  PAUSE,
  PERSIST,
  PURGE,
  REGISTER,
  REHYDRATE,
  persistReducer,
  persistStore,
} from "redux-persist";

import { extraArgument } from "@/app/config/extra-argument";

import { api } from "./api";
import { registerCacheInvalidations } from "./cache-invalidations";
import { listenerMiddleware, startAppListening } from "./listener";
import { rootReducer } from "./root-reducer";
import { registerSuccessAnnouncements } from "./success-announcements";
import { announceSuccess } from "./toast-announce";

const storage = localForage.createInstance({
  name: "cv-ia",
  storeName: "redux_state",
});

const persistConfig = {
  key: "root",
  version: 1,
  storage,
  // Seuls les slices listés ici sont persistés (ex. brouillons de formulaire).
  // Jamais le cache RTK Query. Changer la forme d'un slice persisté :
  // incrémenter `version` et ajouter une migration (`createMigrate`).
  whitelist: [] as string[],
};

// Ce que chaque écriture change dans le cache (infra/api/<module>CacheInvalidations.ts).
registerCacheInvalidations(startAppListening);
// Ce que chaque écriture réussie annonce (infra/api/<module>Successes.ts).
registerSuccessAnnouncements(startAppListening, announceSuccess);

const persistedReducer = persistReducer(persistConfig, rootReducer);

export const store = configureStore({
  reducer: persistedReducer,
  middleware: (getDefaultMiddleware) =>
    getDefaultMiddleware({
      thunk: { extraArgument },
      serializableCheck: {
        ignoredActions: [FLUSH, REHYDRATE, PAUSE, PERSIST, PURGE, REGISTER],
      },
    })
      .prepend(listenerMiddleware.middleware)
      .concat(api.middleware),
});

export const persistor = persistStore(store);

export type AppStore = typeof store;
export type RootState = ReturnType<typeof store.getState>;
export type AppDispatch = typeof store.dispatch;
