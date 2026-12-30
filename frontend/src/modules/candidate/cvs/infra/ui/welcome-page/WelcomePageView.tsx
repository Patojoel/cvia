import { PageLoader } from "@/components/feedback/Loaders";
import {
  GuidedQuestionsIllustration,
  ImportFileIllustration,
} from "@/components/illustrations";
import { Button } from "@/components/ui/button";
import { QueryError } from "@/components/ui/query-error";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { OfferedCreditsLeft } from "@/modules/candidate/credits/infra/ui/offered-credits/OfferedCreditsLeft";
import { OfferedCreditsView } from "@/modules/candidate/credits/infra/ui/offered-credits/OfferedCreditsView";
import { WaitingCreditsView } from "@/modules/candidate/credits/infra/ui/waiting-credits/WaitingCreditsView";

import { CV_IMPORT_COST } from "../../../models/cvCosts";
import { TextField } from "../cv-editor/fields";
import { DrawnTick } from "../first-cv/components/DrawnTick";
import { FirstCvLayout } from "../first-cv/components/FirstCvLayout";
import { FirstCvScreen } from "../first-cv/components/FirstCvScreen";
import { OptionCard } from "../first-cv/components/OptionCard";
import { PickOrWrite } from "../first-cv/components/PickOrWrite";
import { QuestionFrame } from "../first-cv/components/QuestionFrame";
import { StepActions } from "../first-cv/components/StepActions";
import { PhotoStep } from "./components/PhotoStep";
import { useWelcomePage, type WelcomePageBehavior } from "./useWelcomePage";

/** UC-038 : la bienvenue, une question par écran, l'identité une fois pour toutes. */
export function WelcomePageView() {
  const { formatMessage } = useI18n();
  const page = useWelcomePage();

  const isReady = !page.isLoading && !!page.document;

  return (
    <FirstCvScreen
      title={formatMessage({ id: "firstCv.welcomeTitle" })}
      rail={{ stages: page.stages, current: page.stage }}
      isRequired
      actions={isReady && <Actions page={page} />}
    >
      {page.isError ? (
        <QueryError
          error={page.error}
          onRetry={page.retry}
          isRetrying={page.isRetrying}
        />
      ) : page.isLoading || !page.document ? (
        <PageLoader label={formatMessage({ id: "loading.answers" })} />
      ) : (
        <FirstCvLayout
          isUnsaved={page.isUnsaved}
          paper={{
            document: page.document,
            focus: page.paperFocus,
            pending: page.pendingSections,
          }}
        >
          <Question key={page.step} page={page} />
        </FirstCvLayout>
      )}
    </FirstCvScreen>
  );
}

function Question({ page }: { page: WelcomePageBehavior }) {
  const { formatMessage } = useI18n();
  const { identity } = page.document!;
  const frame = { isFirst: page.isFirst, isBack: page.isBack };

  switch (page.step) {
    case "identity.name":
      return (
        <QuestionFrame
          {...frame}
          title={formatMessage({ id: "firstCv.name.title" })}
          hint={formatMessage({ id: "firstCv.name.hint" })}
        >
          <TextField
            label={formatMessage({ id: "firstCv.name.label" })}
            placeholder={formatMessage({ id: "firstCv.name.placeholder" })}
            value={identity.fullName}
            onChange={(fullName) => page.change({ fullName })}
          />
          <WaitingCreditsView
            note={formatMessage({ id: "firstCv.freeNote" })}
          />
          <OfferedCreditsView
            note={formatMessage({ id: "firstCv.freeNote" })}
          />
        </QuestionFrame>
      );
    case "identity.job":
      return (
        <QuestionFrame
          {...frame}
          title={formatMessage({
            id: "firstCv.job.title",
            values: { name: page.firstName },
          })}
          hint={formatMessage({ id: "firstCv.job.hint" })}
        >
          <PickOrWrite
            groupLabel={formatMessage({ id: "firstCv.stage.job" })}
            fieldLabel={formatMessage({ id: "firstCv.job.label" })}
            placeholder={formatMessage({ id: "firstCv.job.placeholder" })}
            value={identity.headline}
            choices={page.occupations}
            limit={6}
            onChange={(headline) => page.change({ headline })}
          />
        </QuestionFrame>
      );
    case "identity.contact":
      return (
        <QuestionFrame
          {...frame}
          title={formatMessage({ id: "firstCv.contact.title" })}
          hint={formatMessage({ id: "firstCv.contact.hint" })}
        >
          <PickOrWrite
            groupLabel={formatMessage({ id: "firstCv.contact.city" })}
            fieldLabel={formatMessage({ id: "firstCv.contact.cityOther" })}
            placeholder={formatMessage({
              id: "firstCv.contact.cityPlaceholder",
            })}
            value={identity.city}
            choices={page.cities}
            limit={5}
            isTitled
            onChange={(city) => page.change({ city })}
          />
          <TextField
            label={formatMessage({ id: "firstCv.contact.phone" })}
            inputMode="tel"
            value={identity.phone}
            onChange={(phone) => page.change({ phone })}
          />
          <TextField
            label={formatMessage({ id: "firstCv.contact.email" })}
            inputMode="email"
            placeholder={formatMessage({
              id: "firstCv.contact.emailPlaceholder",
            })}
            value={identity.email}
            onChange={(email) => page.change({ email })}
          />
        </QuestionFrame>
      );
    case "identity.photo":
      return <PhotoStep frame={frame} photo={page.photo} />;
    case "identity.next":
      return (
        <QuestionFrame
          {...frame}
          before={<DrawnTick />}
          title={formatMessage({
            id: "firstCv.next.title",
            values: { name: page.firstName },
          })}
          hint={formatMessage({ id: "firstCv.next.hint" })}
        >
          <h3 className="mt-1 text-lg">
            {formatMessage({ id: "firstCv.next.question" })}
          </h3>
          <OfferedCreditsLeft />
          <OptionCard
            Illustration={GuidedQuestionsIllustration}
            title={formatMessage({ id: "firstCv.next.no" })}
            hint={formatMessage({ id: "firstCv.next.noHint" })}
            cost={null}
            onClick={page.create}
          />
          <OptionCard
            Illustration={ImportFileIllustration}
            title={formatMessage({ id: "firstCv.next.yes" })}
            hint={formatMessage({ id: "firstCv.next.yesHint" })}
            cost={CV_IMPORT_COST}
            onClick={page.importCv}
          />
        </QuestionFrame>
      );
  }
}

/** Les actions restent en place pendant que la question glisse. */
function Actions({ page }: { page: WelcomePageBehavior }) {
  const { formatMessage } = useI18n();
  const { photo } = page;

  if (page.step === "identity.next")
    return (
      <StepActions onBack={page.back}>
        <Button
          type="button"
          variant="outline"
          size="lg"
          className="flex-1 md:flex-none md:px-10"
          onClick={page.later}
        >
          {formatMessage({ id: "firstCv.next.later" })}
        </Button>
      </StepActions>
    );

  if (page.step === "identity.photo" && photo.cropper)
    return (
      <StepActions
        label={formatMessage({ id: "firstCv.photo.keep" })}
        pending={photo.pending}
        pendingLabel={formatMessage({ id: "loading.photoSave" })}
        onContinue={photo.save}
        onBack={photo.cropper.cancel}
        backLabel={formatMessage({ id: "firstCv.photo.cancel" })}
      />
    );

  return (
    <StepActions
      label={formatMessage({
        id:
          page.step === "identity.photo" && !photo.photo
            ? "firstCv.photo.without"
            : "firstCv.continue",
      })}
      missing={page.missing}
      onContinue={page.next}
      onBack={page.back}
    />
  );
}
