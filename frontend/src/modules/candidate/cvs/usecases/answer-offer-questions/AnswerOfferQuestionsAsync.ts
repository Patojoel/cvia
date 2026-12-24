import {
  apiMiddleware,
  createAppAsyncThunk,
} from "@/app/store/create-app-thunk";

import type { AnswerOfferQuestionsCommand } from "./AnswerOfferQuestionsCommand";
import type { AnswerOfferQuestionsResponse } from "./AnswerOfferQuestionsResponse";

/** UC-068 : gratuit ; un oui entre au CV global. */
export const answerOfferQuestionsAsync = createAppAsyncThunk<
  AnswerOfferQuestionsResponse,
  AnswerOfferQuestionsCommand
>("cvs/answerOfferQuestions", (command, { extra, rejectWithValue }) =>
  apiMiddleware({
    apiCall:
      extra.candidate.cvs.tailoredCvsWriteGateway.answerOfferQuestions(command),
    rejectWithValue,
  }),
);
