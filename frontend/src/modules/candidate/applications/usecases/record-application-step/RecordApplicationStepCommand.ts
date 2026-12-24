import type { ApplicationStepKind } from "../../models/Application";

/** UC-091 R2 : où en est la candidature ; `occursAt` : la date de l'entretien. */
export interface RecordApplicationStepCommand {
  applicationId: string;
  stepId: string;
  step: ApplicationStepKind;
  occursAt: string | null;
}
