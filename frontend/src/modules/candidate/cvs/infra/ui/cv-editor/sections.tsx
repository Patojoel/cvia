import type { ReactNode } from "react";

import { useI18n } from "@/lib/i18n/hooks/useI18n";
import {
  emptyEducation,
  emptyExperience,
  emptyLanguage,
  emptyProject,
  emptyReferee,
  emptyVolunteering,
  isValidBirthDate,
  isValidPeriod,
  missionsToText,
  textToMissions,
  type CvDocument,
  type CvExperience,
  type CvIdentity,
} from "../../../models/CvDocument";
import { ListEditor, TagsEditor, TextField } from "./fields";
import { LinksEditor } from "./LinksEditor";

export interface SectionProps {
  document: CvDocument;
  onChange: (document: CvDocument) => void;
}

/** Un champ de texte long avec ses aides (reformulation, voix), fourni par le parcours guidé. */
export type AssistSlot = (props: {
  kind: "summary" | "missions";
  label: string;
  value: string;
  onChange: (value: string) => void;
}) => ReactNode;

export function IdentityFields({
  document,
  onChange,
  only,
}: SectionProps & { only?: (keyof CvIdentity)[] }) {
  const { formatMessage } = useI18n();
  const set = (field: keyof CvIdentity) => (value: string) =>
    onChange({
      ...document,
      identity: { ...document.identity, [field]: value },
    });
  const fields: (keyof CvIdentity)[] = only ?? [
    "fullName",
    "headline",
    "city",
    "phone",
    "email",
  ];
  return (
    <div className="flex flex-col gap-4">
      {fields.map((field) => (
        <TextField
          key={field}
          label={formatMessage({ id: `cvs.fields.${field}` })}
          value={document.identity[field]}
          onChange={set(field)}
          inputMode={
            field === "phone" ? "tel" : field === "email" ? "email" : "text"
          }
        />
      ))}
    </div>
  );
}

/** L'identité, le contact et les liens professionnels (UC-108). */
export function IdentityEditor({ document, onChange }: SectionProps) {
  return (
    <div className="flex flex-col gap-4">
      <IdentityFields document={document} onChange={onChange} />
      <div className="border-t pt-4">
        <LinksEditor
          links={document.links}
          onChange={(links) => onChange({ ...document, links })}
        />
      </div>
    </div>
  );
}

export function SummaryField({
  document,
  onChange,
  assist,
}: SectionProps & { assist?: AssistSlot }) {
  const { formatMessage } = useI18n();
  const label = formatMessage({ id: "cvs.fields.summary" });
  const update = (summary: string) => onChange({ ...document, summary });
  return assist ? (
    <>
      {assist({
        kind: "summary",
        label,
        value: document.summary,
        onChange: update,
      })}
    </>
  ) : (
    <TextField
      label={label}
      value={document.summary}
      onChange={update}
      multiline
    />
  );
}

export function ExperiencesEditor({
  document,
  onChange,
  assist,
}: SectionProps & { assist?: AssistSlot }) {
  const { formatMessage } = useI18n();
  const field = (id: "title" | "company" | "city" | "start" | "end") =>
    formatMessage({ id: `cvs.fields.experience.${id}` });
  return (
    <ListEditor<CvExperience>
      items={document.experiences}
      onChange={(experiences) => onChange({ ...document, experiences })}
      create={emptyExperience}
      addLabel={formatMessage({ id: "cvs.editor.addExperience" })}
      itemTitle={(e, i) =>
        e.title ||
        formatMessage({ id: "cvs.editor.experienceN", values: { n: i + 1 } })
      }
      renderItem={(e, update) => {
        const missionsLabel = formatMessage({
          id: "cvs.fields.experience.missions",
        });
        const setMissions = (text: string) =>
          update({ ...e, missions: textToMissions(text) });
        return (
          <>
            <TextField
              label={field("title")}
              value={e.title}
              onChange={(title) => update({ ...e, title })}
            />
            <TextField
              label={field("company")}
              value={e.company}
              onChange={(company) => update({ ...e, company })}
            />
            <TextField
              label={field("city")}
              value={e.city}
              onChange={(city) => update({ ...e, city })}
            />
            <div className="grid grid-cols-2 gap-3">
              <TextField
                label={field("start")}
                value={e.start}
                placeholder="2022-01"
                inputMode="numeric"
                invalid={!isValidPeriod(e.start)}
                onChange={(start) => update({ ...e, start })}
              />
              <TextField
                label={field("end")}
                value={e.end}
                placeholder="2024-06"
                inputMode="numeric"
                invalid={!isValidPeriod(e.end)}
                onChange={(end) => update({ ...e, end })}
              />
            </div>
            <p className="text-xs text-muted-foreground">
              {formatMessage({ id: "cvs.fields.experience.periodHint" })}
            </p>
            {assist ? (
              assist({
                kind: "missions",
                label: missionsLabel,
                value: missionsToText(e.missions),
                onChange: setMissions,
              })
            ) : (
              <TextField
                label={missionsLabel}
                hint={formatMessage({
                  id: "cvs.fields.experience.missionsHint",
                })}
                value={missionsToText(e.missions)}
                onChange={setMissions}
                multiline
              />
            )}
          </>
        );
      }}
    />
  );
}

export function EducationsEditor({ document, onChange }: SectionProps) {
  const { formatMessage } = useI18n();
  return (
    <ListEditor
      items={document.educations}
      onChange={(educations) => onChange({ ...document, educations })}
      create={emptyEducation}
      addLabel={formatMessage({ id: "cvs.editor.addEducation" })}
      itemTitle={(e, i) =>
        e.degree ||
        formatMessage({ id: "cvs.editor.educationN", values: { n: i + 1 } })
      }
      renderItem={(e, update) => (
        <>
          <TextField
            label={formatMessage({ id: "cvs.fields.education.degree" })}
            value={e.degree}
            onChange={(degree) => update({ ...e, degree })}
          />
          <TextField
            label={formatMessage({ id: "cvs.fields.education.school" })}
            value={e.school}
            onChange={(school) => update({ ...e, school })}
          />
          <TextField
            label={formatMessage({ id: "cvs.fields.education.city" })}
            value={e.city}
            onChange={(city) => update({ ...e, city })}
          />
          <TextField
            label={formatMessage({ id: "cvs.fields.education.year" })}
            value={e.year}
            placeholder="2021"
            inputMode="numeric"
            invalid={!isValidPeriod(e.year)}
            onChange={(year) => update({ ...e, year })}
          />
        </>
      )}
    />
  );
}

export function SkillsEditor({ document, onChange }: SectionProps) {
  const { formatMessage } = useI18n();
  return (
    <TagsEditor
      label={formatMessage({ id: "cvs.fields.skill" })}
      placeholder={formatMessage({ id: "cvs.fields.skillPlaceholder" })}
      tags={document.skills}
      onChange={(skills) => onChange({ ...document, skills })}
    />
  );
}

export function InterestsEditor({ document, onChange }: SectionProps) {
  const { formatMessage } = useI18n();
  return (
    <TagsEditor
      label={formatMessage({ id: "cvs.fields.interest" })}
      placeholder={formatMessage({ id: "cvs.fields.interestPlaceholder" })}
      tags={document.interests}
      onChange={(interests) => onChange({ ...document, interests })}
    />
  );
}

export function LanguagesEditor({ document, onChange }: SectionProps) {
  const { formatMessage } = useI18n();
  return (
    <ListEditor
      items={document.languages}
      onChange={(languages) => onChange({ ...document, languages })}
      create={emptyLanguage}
      addLabel={formatMessage({ id: "cvs.editor.addLanguage" })}
      itemTitle={(l, i) =>
        l.name ||
        formatMessage({ id: "cvs.editor.languageN", values: { n: i + 1 } })
      }
      renderItem={(l, update) => (
        <>
          <TextField
            label={formatMessage({ id: "cvs.fields.language.name" })}
            value={l.name}
            onChange={(name) => update({ ...l, name })}
          />
          <TextField
            label={formatMessage({ id: "cvs.fields.language.level" })}
            hint={formatMessage({ id: "cvs.fields.language.levelHint" })}
            value={l.level}
            onChange={(level) => update({ ...l, level })}
          />
        </>
      )}
    />
  );
}

export function ProjectsEditor({ document, onChange }: SectionProps) {
  const { formatMessage } = useI18n();
  return (
    <ListEditor
      items={document.projects}
      onChange={(projects) => onChange({ ...document, projects })}
      create={emptyProject}
      addLabel={formatMessage({ id: "cvs.editor.addProject" })}
      itemTitle={(p, i) =>
        p.name ||
        formatMessage({ id: "cvs.editor.projectN", values: { n: i + 1 } })
      }
      renderItem={(p, update) => (
        <>
          <TextField
            label={formatMessage({ id: "cvs.fields.project.name" })}
            value={p.name}
            onChange={(name) => update({ ...p, name })}
          />
          <TextField
            label={formatMessage({ id: "cvs.fields.project.description" })}
            value={p.description}
            onChange={(description) => update({ ...p, description })}
            multiline
          />
        </>
      )}
    />
  );
}

export function VolunteeringEditor({ document, onChange }: SectionProps) {
  const { formatMessage } = useI18n();
  return (
    <ListEditor
      items={document.volunteering}
      onChange={(volunteering) => onChange({ ...document, volunteering })}
      create={emptyVolunteering}
      addLabel={formatMessage({ id: "cvs.editor.addVolunteering" })}
      itemTitle={(v, i) =>
        v.role ||
        formatMessage({ id: "cvs.editor.volunteeringN", values: { n: i + 1 } })
      }
      renderItem={(v, update) => (
        <>
          <TextField
            label={formatMessage({ id: "cvs.fields.volunteering.role" })}
            value={v.role}
            onChange={(role) => update({ ...v, role })}
          />
          <TextField
            label={formatMessage({
              id: "cvs.fields.volunteering.organization",
            })}
            value={v.organization}
            onChange={(organization) => update({ ...v, organization })}
          />
          <TextField
            label={formatMessage({ id: "cvs.fields.volunteering.description" })}
            value={v.description}
            onChange={(description) => update({ ...v, description })}
            multiline
          />
        </>
      )}
    />
  );
}

/**
 * UC-045 : informations facultatives, montrées seulement par les formats où
 * c'est l'usage (date de naissance, nationalité, situation familiale en Afrique
 * francophone ; référents en Afrique anglophone).
 */
export function ExtrasEditor({ document, onChange }: SectionProps) {
  const { formatMessage } = useI18n();
  const set =
    (field: "birthDate" | "nationality" | "maritalStatus") => (value: string) =>
      onChange({
        ...document,
        identity: { ...document.identity, [field]: value },
      });
  const referee = (id: "name" | "role" | "organization" | "contact") =>
    formatMessage({ id: `cvs.fields.referee.${id}` });
  return (
    <div className="flex flex-col gap-4">
      <p className="text-sm text-muted-foreground">
        {formatMessage({ id: "cvs.extras.hint" })}
      </p>
      <TextField
        label={formatMessage({ id: "cvs.fields.birthDate" })}
        hint={formatMessage({ id: "cvs.fields.birthDateHint" })}
        value={document.identity.birthDate}
        placeholder="1998-04-12"
        inputMode="numeric"
        invalid={!isValidBirthDate(document.identity.birthDate)}
        onChange={set("birthDate")}
      />
      <TextField
        label={formatMessage({ id: "cvs.fields.nationality" })}
        value={document.identity.nationality}
        onChange={set("nationality")}
      />
      <TextField
        label={formatMessage({ id: "cvs.fields.maritalStatus" })}
        value={document.identity.maritalStatus}
        onChange={set("maritalStatus")}
      />
      <ListEditor
        items={document.referees}
        onChange={(referees) => onChange({ ...document, referees })}
        create={emptyReferee}
        addLabel={formatMessage({ id: "cvs.editor.addReferee" })}
        itemTitle={(r, i) =>
          r.name ||
          formatMessage({ id: "cvs.editor.refereeN", values: { n: i + 1 } })
        }
        renderItem={(r, update) => (
          <>
            <TextField
              label={referee("name")}
              value={r.name}
              onChange={(name) => update({ ...r, name })}
            />
            <TextField
              label={referee("role")}
              value={r.role}
              onChange={(role) => update({ ...r, role })}
            />
            <TextField
              label={referee("organization")}
              value={r.organization}
              onChange={(organization) => update({ ...r, organization })}
            />
            <TextField
              label={referee("contact")}
              hint={formatMessage({ id: "cvs.fields.referee.contactHint" })}
              value={r.contact}
              onChange={(contact) => update({ ...r, contact })}
            />
          </>
        )}
      />
    </div>
  );
}
