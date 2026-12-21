import {
  addListener,
  createListenerMiddleware,
  type ListenerEffectAPI,
  type TypedStartListening,
} from "@reduxjs/toolkit";

import type { AppDependencies } from "../config/dependencies";
import type { AppDispatch, RootState } from "./create-store";

export const listenerMiddleware = createListenerMiddleware();

export type AppStartListening = TypedStartListening<
  RootState,
  AppDispatch,
  AppDependencies
>;

export type ListenerEffectTypeAPI = ListenerEffectAPI<
  RootState,
  AppDispatch,
  AppDependencies
>;

export const startAppListening =
  listenerMiddleware.startListening as AppStartListening;

export const addAppListener = addListener.withTypes<RootState, AppDispatch>();
