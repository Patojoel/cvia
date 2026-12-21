import {
  CheckIcon,
  LayoutDashboardIcon,
  MessageSquareTextIcon,
  SmartphoneIcon,
} from "lucide-react";

import { useI18n } from "@/lib/i18n/hooks/useI18n";
import type { LocalMessage } from "@/lib/i18n/lang/fr";
import { cn } from "@/shared/lib/utils";

import type { AuthStep } from "../../../../models/authStep";

const STEPS: {
  key: AuthStep | "space";
  titleId: LocalMessage;
  hintId: LocalMessage;
  icon: typeof SmartphoneIcon;
}[] = [
  {
    key: "phone",
    titleId: "auth.steps.phone",
    hintId: "auth.steps.phoneHint",
    icon: SmartphoneIcon,
  },
  {
    key: "otp",
    titleId: "auth.steps.code",
    hintId: "auth.steps.codeHint",
    icon: MessageSquareTextIcon,
  },
  {
    key: "space",
    titleId: "auth.steps.space",
    hintId: "auth.steps.spaceHint",
    icon: LayoutDashboardIcon,
  },
];

function position(step: AuthStep) {
  return step === "otp" ? 1 : 0;
}

/** Liste des trois étapes, l'étape en cours mise en avant (panneau de gauche sur ordinateur). */
export function AuthStepList({
  step,
  className,
}: {
  step: AuthStep;
  className?: string;
}) {
  const { formatMessage } = useI18n();
  const current = position(step);

  return (
    <ol
      aria-label={formatMessage({ id: "auth.steps.label" })}
      className={cn("flex flex-col gap-2", className)}
    >
      {STEPS.map(({ key, titleId, hintId, icon: Icon }, i) => (
        <li
          key={key}
          aria-current={i === current ? "step" : undefined}
          className={cn(
            "flex items-center gap-3 rounded-xl px-3 py-3",
            i === current
              ? "bg-primary-foreground text-primary"
              : "bg-primary-foreground/10 text-primary-foreground",
          )}
        >
          <span
            className={cn(
              "flex size-9 shrink-0 items-center justify-center rounded-lg",
              i === current
                ? "bg-primary text-primary-foreground"
                : "bg-primary-foreground/15",
            )}
          >
            {i < current ? (
              <CheckIcon aria-hidden="true" className="size-5" />
            ) : (
              <Icon aria-hidden="true" className="size-5" />
            )}
          </span>
          <span className="flex flex-col">
            <span className="text-sm font-semibold">
              {formatMessage({ id: titleId })}
            </span>
            <span
              className={cn(
                "text-xs",
                i === current
                  ? "text-primary/75"
                  : "text-primary-foreground/70",
              )}
            >
              {formatMessage({ id: hintId })}
            </span>
          </span>
        </li>
      ))}
    </ol>
  );
}

/** Barre de progression en trois segments (gardée pour l'onboarding du CV global). */
export function AuthProgress({
  step,
  className,
}: {
  step: AuthStep;
  className?: string;
}) {
  const { formatMessage } = useI18n();
  const current = position(step) + 1;

  return (
    <div className={cn("flex flex-col gap-2", className)}>
      <span className="text-xs font-medium text-muted-foreground">
        {formatMessage({
          id: "auth.steps.progress",
          values: { current, total: STEPS.length },
        })}
      </span>
      <div className="grid grid-cols-3 gap-1.5" aria-hidden="true">
        {STEPS.map(({ key }, i) => (
          <span
            key={key}
            className={cn(
              "h-1.5 rounded-full",
              i < current ? "bg-primary" : "bg-muted",
            )}
          />
        ))}
      </div>
    </div>
  );
}
