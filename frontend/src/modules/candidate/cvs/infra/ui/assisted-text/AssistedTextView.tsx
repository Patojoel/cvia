import {
  CheckIcon,
  MicIcon,
  PenLineIcon,
  PencilIcon,
  SquareIcon,
  Undo2Icon,
  XIcon,
} from "lucide-react";

import { Button } from "@/components/ui/button";
import { Progress, ProgressLabel } from "@/components/ui/progress";
import { Spinner } from "@/components/ui/spinner";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { TextField } from "../cv-editor/fields";
import { useAssistedText } from "./useAssistedText";
import { useVoiceRecorder } from "./useVoiceRecorder";

const clock = (seconds: number) =>
  `${Math.floor(seconds / 60)}:${String(seconds % 60).padStart(2, "0")}`;

/** Un champ long du parcours guidé : réponse écrite ou vocale, reformulation proposée (E06). */
export function AssistedTextView(props: {
  kind: "summary" | "missions";
  label: string;
  value: string;
  onChange: (value: string) => void;
}) {
  const { formatMessage } = useI18n();
  const assist = useAssistedText(props);
  const voice = useVoiceRecorder(assist.transcribe);

  if (voice.recording) {
    return (
      <div className="flex flex-col items-center gap-4 rounded-xl border bg-card p-4 text-center">
        <p className="text-3xl font-semibold tabular-nums" aria-live="polite">
          {clock(voice.seconds)}
        </p>
        <Progress
          value={(voice.seconds / voice.maxSeconds) * 100}
          className="w-full"
        >
          <ProgressLabel>
            {formatMessage({ id: "cvs.voice.recording" })}
          </ProgressLabel>
        </Progress>
        <p className="text-sm text-muted-foreground">
          {formatMessage({ id: "cvs.voice.afterStop" })}
        </p>
        <Button type="button" className="w-full" onClick={voice.stop}>
          <SquareIcon />
          {formatMessage({ id: "cvs.voice.stop" })}
        </Button>
        <Button
          type="button"
          variant="ghost"
          className="w-full"
          onClick={voice.cancel}
        >
          <XIcon aria-hidden="true" />
          {formatMessage({ id: "cvs.voice.cancel" })}
        </Button>
      </div>
    );
  }

  return (
    <div className="flex flex-col gap-3">
      <TextField
        label={props.label}
        value={props.value}
        onChange={props.onChange}
        hint={formatMessage({
          id:
            props.kind === "missions"
              ? "cvs.fields.experience.missionsHint"
              : "cvs.fields.summaryHint",
        })}
        multiline
      />
      <div className="flex flex-wrap gap-2">
        {voice.supported && (
          <Button
            type="button"
            variant="outline"
            onClick={voice.start}
            disabled={assist.transcribing}
          >
            {assist.transcribing ? <Spinner /> : <MicIcon />}
            {formatMessage({
              id: assist.transcribing
                ? "cvs.voice.transcribing"
                : "cvs.voice.start",
            })}
          </Button>
        )}
        <Button
          type="button"
          variant="outline"
          onClick={assist.rewrite}
          disabled={!assist.canRewrite}
        >
          {assist.rewriting ? <Spinner /> : <PenLineIcon />}
          {formatMessage({ id: "cvs.rewrite.ask" })}
        </Button>
      </div>
      {voice.denied && (
        <p className="text-sm text-destructive">
          {formatMessage({ id: "cvs.voice.denied" })}
        </p>
      )}
      {assist.error && (
        <p role="alert" className="text-sm text-destructive">
          {assist.error}
        </p>
      )}

      {assist.proposal && (
        <section
          aria-live="polite"
          className="flex flex-col gap-3 rounded-xl border border-primary/30 bg-secondary p-4"
        >
          <h3 className="text-sm font-medium">
            {formatMessage({ id: "cvs.rewrite.title" })}
          </h3>
          <ul className="flex list-disc flex-col gap-1 pl-5 text-sm">
            {assist.proposal.map((line) => (
              <li key={line}>{line}</li>
            ))}
          </ul>
          <p className="text-xs text-muted-foreground">
            {formatMessage({ id: "cvs.rewrite.noInvention" })}
          </p>
          <Button type="button" onClick={assist.accept}>
            <CheckIcon aria-hidden="true" />
            {formatMessage({ id: "cvs.rewrite.accept" })}
          </Button>
          <div className="grid grid-cols-2 gap-2">
            <Button type="button" variant="outline" onClick={assist.edit}>
              <PencilIcon aria-hidden="true" />
              {formatMessage({ id: "cvs.rewrite.edit" })}
            </Button>
            <Button type="button" variant="ghost" onClick={assist.keepMine}>
              <Undo2Icon aria-hidden="true" />
              {formatMessage({ id: "cvs.rewrite.keepMine" })}
            </Button>
          </div>
        </section>
      )}
    </div>
  );
}
