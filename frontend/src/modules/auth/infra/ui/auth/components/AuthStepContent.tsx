import { AuthFormHeading } from "./AuthFormHeading";
import { OtpForm } from "./OtpForm";
import { PhoneForm } from "./PhoneForm";
import type { AuthFlowBehavior } from "../useAuthFlow";
import { WelcomePanel } from "./WelcomePanel";

/** Contenu de l'étape courante, commun aux mises en page mobile et ordinateur. */
export function AuthStepContent({ flow }: { flow: AuthFlowBehavior }) {
  if (flow.step === "welcome") return <WelcomePanel onStart={flow.start} />;

  return (
    <div className="flex flex-col gap-6">
      <AuthFormHeading step={flow.step} />
      {flow.step === "otp" ? (
        <OtpForm key={`${flow.country?.code ?? ""}${flow.phone}`} flow={flow} />
      ) : (
        <PhoneForm flow={flow} />
      )}
    </div>
  );
}
