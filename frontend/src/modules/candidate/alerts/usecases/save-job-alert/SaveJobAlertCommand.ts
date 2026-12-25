import type { JobAlert } from "../../models/Alert";

/** UC-103 : créer une alerte ou changer ses critères. L'id vient du front (UUID v7). */
export type SaveJobAlertCommand = JobAlert;
