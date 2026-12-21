import { combineReducers } from "@reduxjs/toolkit";

import { api } from "./api";

/**
 * Un reducer par espace (`modules/<espace>/<espace>Reducers.ts`), pour l'état
 * client seulement (critères, sélection, brouillons). Les données serveur
 * vivent dans le cache RTK Query (`api`).
 */
export const rootReducer = combineReducers({
  [api.reducerPath]: api.reducer,
});
