import { useState } from "react";
import { useNavigate, useParams } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import type { ErrorState } from "@/shared/errors/getErrorState";
import { generateUuid } from "@/shared/utils/generateUuid";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import {
  interviewFields,
  interviewInstant,
  NOTE_MAX,
  type ApplicationStepKind,
} from "../../../models/Application";
import { deleteApplicationAsync } from "../../../usecases/delete-application/DeleteApplicationAsync";
import { recordApplicationStepAsync } from "../../../usecases/record-application-step/RecordApplicationStepAsync";
import { writeApplicationNoteAsync } from "../../../usecases/write-application-note/WriteApplicationNoteAsync";
import { useGetMyApplicationQuery } from "../../api/applicationsApi";
import { applicationsErrorMessage } from "../applicationsErrorMessage";
import { useSentLine } from "../components/useSentLine";

type Pending = "step" | "note" | "delete" | null;

/** UC-091 : une candidature : où elle en est, sa relance, sa note et ses messages. */
export function useApplicationPage() {
  // 1. Paramètres et outils
  const { applicationId = "" } = useParams();
  const navigate = useNavigate();
  const dispatch = useAppDispatch();
  const { formatDate, formatMessage } = useI18n();
  const sentLine = useSentLine();

  // 2. Lectures
  const query = useGetMyApplicationQuery(applicationId);
  const application = query.data;

  // 3. État local
  const [now] = useState(() => new Date());
  const [sheet, setSheet] = useState<"interview" | "delete" | null>(null);
  const [editedNote, setEditedNote] = useState<string | null>(null);
  const [isNoteSaved, setNoteSaved] = useState(false);
  const [interview, setInterview] = useState({ day: "", time: "" });
  const [pending, setPending] = useState<Pending>(null);
  const [error, setError] = useState<ErrorState | null>(null);

  // 4. Valeurs dérivées
  const instant = interviewInstant(interview.day, interview.time);
  const note = editedNote ?? application?.note ?? "";
  const last = application?.sends.at(-1);

  // 5. Actions
  const start = (kind: NonNullable<Pending>) => {
    setPending(kind);
    setError(null);
  };
  const finish = (refusal: ErrorState | null | undefined) => {
    setPending(null);
    setError(refusal ?? null);
    return !refusal;
  };

  const record = async (step: ApplicationStepKind, occursAt: string | null) => {
    start("step");
    const result = await dispatch(
      recordApplicationStepAsync({
        applicationId,
        stepId: generateUuid(),
        step,
        occursAt,
      }),
    );
    const done = finish(
      recordApplicationStepAsync.fulfilled.match(result)
        ? null
        : (result.payload ?? { kind: "unknown" }),
    );
    if (done) setSheet(null);
  };

  const openInterview = () => {
    setError(null);
    setInterview(interviewFields(application?.interviewAt ?? null));
    setSheet("interview");
  };

  const chooseStage = (stage: string) => {
    if (stage === "interview") openInterview();
    else if (stage === "sent") void record("waiting", null);
    else if (stage === "refused" || stage === "accepted")
      void record(stage, null);
  };

  const saveNote = async () => {
    if (!application) return;
    start("note");
    const result = await dispatch(
      writeApplicationNoteAsync({
        applicationId,
        version: application.version,
        note,
      }),
    );
    const done = finish(
      writeApplicationNoteAsync.fulfilled.match(result)
        ? null
        : (result.payload ?? { kind: "unknown" }),
    );
    if (done) setNoteSaved(true);
  };

  const remove = async () => {
    start("delete");
    const result = await dispatch(deleteApplicationAsync({ applicationId }));
    const done = finish(
      deleteApplicationAsync.fulfilled.match(result)
        ? null
        : (result.payload ?? { kind: "unknown" }),
    );
    if (done) void navigate(candidatePaths.applications, { replace: true });
  };

  // 7. Contrat rendu à la vue
  return {
    isLoading: query.isLoading,
    isError: query.isError && !application,
    error: query.error,
    isRetrying: query.isFetching,
    retry: () => void query.refetch(),
    application: application ?? null,
    title: application?.title || formatMessage({ id: "applications.untitled" }),
    sentLine:
      application && last
        ? sentLine(
            [application.company, application.location]
              .filter(Boolean)
              .join(", "),
            last.sentAt,
            now,
          )
        : "",
    interviewDate:
      application?.stage === "interview" && application.interviewAt
        ? new Date(application.interviewAt)
        : null,
    interviewTime: application?.interviewAt
      ? formatDate(application.interviewAt, {
          hour: "2-digit",
          minute: "2-digit",
        })
      : "",
    chooseStage,
    followUpHref: application?.canFollowUp
      ? candidatePaths.applicationFollowUp(applicationId)
      : null,
    isFollowUpDue: application?.isFollowUpDue ?? false,
    offerHref: application ? candidatePaths.offer(application.offerId) : "",
    cvHref: application?.tailoredCvId
      ? candidatePaths.tailoredCv(application.tailoredCvId)
      : candidatePaths.globalCv,
    sends: (application?.sends ?? []).map((send, index) => ({
      ...send,
      label:
        index === 0
          ? formatMessage({ id: "applications.detail.first" })
          : formatMessage({
              id: "applications.detail.followUpNumber",
              values: { number: index },
            }),
      date: formatDate(send.sentAt, {
        day: "numeric",
        month: "short",
        hour: "2-digit",
        minute: "2-digit",
      }),
    })),
    note: {
      value: note,
      max: NOTE_MAX,
      write: (value: string) => {
        setEditedNote(value);
        setNoteSaved(false);
      },
      isChanged: !!application && note.trim() !== application.note,
      isSaved: isNoteSaved,
      save: () => void saveNote(),
    },
    interviewSheet: {
      isOpen: sheet === "interview",
      setOpen: (open: boolean) => setSheet(open ? "interview" : null),
      open: openInterview,
      ...interview,
      setDay: (day: string) => setInterview((value) => ({ ...value, day })),
      setTime: (time: string) => setInterview((value) => ({ ...value, time })),
      canSave: instant !== null && pending === null,
      save: () => void record("interview", instant),
    },
    deleteSheet: {
      isOpen: sheet === "delete",
      open: () => {
        setError(null);
        setSheet("delete");
      },
      setOpen: (open: boolean) => setSheet(open ? "delete" : null),
      confirm: () => void remove(),
    },
    pending,
    errorMessage: error ? applicationsErrorMessage(error, formatMessage) : null,
  };
}

export type ApplicationPageBehavior = ReturnType<typeof useApplicationPage>;
