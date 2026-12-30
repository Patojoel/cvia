import { Navigate } from "react-router-dom";

import { CvStepView } from "./components/CvStepView";
import { LetterStepView } from "./components/LetterStepView";
import { MessageStepView } from "./components/MessageStepView";
import { SendStepView } from "./components/SendStepView";
import { useApplyFlow, type ApplyFlowOptions } from "./useApplyFlow";

const STEP_VIEWS = {
  cv: CvStepView,
  letter: LetterStepView,
  message: MessageStepView,
  send: SendStepView,
};

export function ApplyFlowView(options: ApplyFlowOptions) {
  const flow = useApplyFlow(options);
  if (flow.redirectHref)
    return (
      <Navigate to={flow.redirectHref} state={flow.redirectState} replace />
    );
  const Step = STEP_VIEWS[flow.step];
  return <Step flow={flow} />;
}
