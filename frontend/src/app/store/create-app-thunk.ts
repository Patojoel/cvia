import { createAsyncThunk } from "@reduxjs/toolkit";

import type { AppDependencies } from "@/app/config/dependencies";
import { getErrorState, type ErrorState } from "@/shared/errors/getErrorState";

import type { AppDispatch, RootState } from "./create-store";

/** Thunk d'écriture typé : gateways dans `extra`, erreur sérialisable en `rejectValue`. */
export const createAppAsyncThunk = createAsyncThunk.withTypes<{
  state: RootState;
  dispatch: AppDispatch;
  extra: AppDependencies;
  rejectValue: ErrorState;
}>();

interface ApiMiddlewareProps<T, TReject> {
  apiCall: Promise<T>;
  rejectWithValue: (value: ErrorState) => TReject;
  onSuccess?: (data: T) => void;
}

/** Appelle le gateway, transforme l'exception en `ErrorState`, puis lance `onSuccess`. */
export const apiMiddleware = async <T, TReject>({
  apiCall,
  rejectWithValue,
  onSuccess,
}: ApiMiddlewareProps<T, TReject>): Promise<T | TReject> => {
  try {
    const response = await apiCall;

    onSuccess?.(response);

    return response;
  } catch (error: unknown) {
    return rejectWithValue(getErrorState(error));
  }
};
