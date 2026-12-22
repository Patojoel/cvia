import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type { CvDocument } from "../../../../models/CvDocument";
import type { GuidedQuestion as Question } from "../../../../models/guidedFlow";
import { AssistedTextView } from "../../assisted-text/AssistedTextView";
import { TextField } from "../../cv-editor/fields";
import {
  EducationsEditor,
  ExperiencesEditor,
  IdentityFields,
  InterestsEditor,
  LanguagesEditor,
  ProjectsEditor,
  SkillsEditor,
  SummaryField,
  VolunteeringEditor,
  type AssistSlot,
} from "../../cv-editor/sections";

const assist: AssistSlot = (props) => <AssistedTextView {...props} />;

/** Le contrôle d'une question du parcours : un champ, ou l'éditeur de la section. */
export function GuidedQuestion({
  question,
  document,
  onChange,
}: {
  question: Question;
  document: CvDocument;
  onChange: (document: CvDocument) => void;
}) {
  const { formatMessage } = useI18n();
  const props = { document, onChange };
  const identity = (field: "fullName" | "headline" | "city") => (
    <TextField
      label={formatMessage({ id: `cvs.fields.${field}` })}
      hint={formatMessage({ id: `cvs.guided.hints.${field}` })}
      value={document.identity[field]}
      onChange={(value) =>
        onChange({
          ...document,
          identity: { ...document.identity, [field]: value },
        })
      }
    />
  );

  switch (question) {
    case "identity.fullName":
      return identity("fullName");
    case "identity.headline":
      return identity("headline");
    case "identity.city":
      return identity("city");
    case "identity.contact":
      return <IdentityFields {...props} only={["phone", "email"]} />;
    case "summary.text":
      return <SummaryField {...props} assist={assist} />;
    case "experiences.list":
      return <ExperiencesEditor {...props} assist={assist} />;
    case "educations.list":
      return <EducationsEditor {...props} />;
    case "skills.list":
      return <SkillsEditor {...props} />;
    case "languages.list":
      return <LanguagesEditor {...props} />;
    case "projects.list":
      return <ProjectsEditor {...props} />;
    case "volunteering.list":
      return <VolunteeringEditor {...props} />;
    case "interests.list":
      return <InterestsEditor {...props} />;
  }
}
