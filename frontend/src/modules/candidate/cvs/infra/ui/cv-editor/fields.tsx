import { PlusIcon, Trash2Icon, XIcon } from "lucide-react";
import { useId, useState, type ReactNode } from "react";

import { Button } from "@/components/ui/button";
import { Field, FieldDescription, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { Textarea } from "@/components/ui/textarea";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { addTag } from "../../../models/CvDocument";

interface TextFieldProps {
  label: string;
  value: string;
  onChange: (value: string) => void;
  hint?: string;
  placeholder?: string;
  multiline?: boolean;
  inputMode?: "text" | "tel" | "email" | "numeric";
  invalid?: boolean;
}

/** Un champ de CV : libellé, contrôle de 48 px (16 px de texte), aide. */
export function TextField({
  label,
  value,
  onChange,
  hint,
  placeholder,
  multiline,
  inputMode,
  invalid,
}: TextFieldProps) {
  const id = useId();
  const hintId = `${id}-hint`;
  return (
    <Field invalid={invalid}>
      <FieldLabel htmlFor={id}>{label}</FieldLabel>
      {multiline ? (
        <Textarea
          id={id}
          value={value}
          placeholder={placeholder}
          aria-describedby={hint ? hintId : undefined}
          onChange={(event) => onChange(event.target.value)}
        />
      ) : (
        <Input
          id={id}
          value={value}
          placeholder={placeholder}
          inputMode={inputMode}
          aria-invalid={invalid || undefined}
          aria-describedby={hint ? hintId : undefined}
          onChange={(event) => onChange(event.target.value)}
        />
      )}
      {hint ? <FieldDescription id={hintId}>{hint}</FieldDescription> : null}
    </Field>
  );
}

interface ListEditorProps<T> {
  items: readonly T[];
  onChange: (items: T[]) => void;
  create: () => T;
  addLabel: string;
  itemTitle: (item: T, index: number) => string;
  renderItem: (item: T, update: (item: T) => void) => ReactNode;
}

/** Une section en liste (postes, diplômes…) : chaque entrée se modifie ou se retire. */
export function ListEditor<T>({
  items,
  onChange,
  create,
  addLabel,
  itemTitle,
  renderItem,
}: ListEditorProps<T>) {
  const { formatMessage } = useI18n();
  return (
    <div className="flex flex-col gap-3">
      {items.map((item, index) => (
        <fieldset
          key={index}
          className="flex flex-col gap-3 border-t pt-3 first:border-t-0 first:pt-0"
        >
          <div className="flex items-center justify-between gap-2">
            <legend className="text-sm font-medium">
              {itemTitle(item, index)}
            </legend>
            <Button
              type="button"
              variant="ghost"
              size="icon"
              aria-label={formatMessage({ id: "cvs.editor.remove" })}
              onClick={() => onChange(items.filter((_, i) => i !== index))}
            >
              <Trash2Icon className="size-5" />
            </Button>
          </div>
          {renderItem(item, (next) =>
            onChange(items.map((current, i) => (i === index ? next : current))),
          )}
        </fieldset>
      ))}
      <Button
        type="button"
        variant="outline"
        onClick={() => onChange([...items, create()])}
      >
        <PlusIcon />
        {addLabel}
      </Button>
    </div>
  );
}

/** Compétences, centres d'intérêt : une étiquette par ajout. */
export function TagsEditor({
  label,
  tags,
  onChange,
  placeholder,
}: {
  label: string;
  tags: readonly string[];
  onChange: (tags: string[]) => void;
  placeholder?: string;
}) {
  const { formatMessage } = useI18n();
  const id = useId();
  const [draft, setDraft] = useState("");
  const add = () => {
    onChange(addTag(tags, draft));
    setDraft("");
  };
  return (
    <div className="flex flex-col gap-3">
      <Field>
        <FieldLabel htmlFor={id}>{label}</FieldLabel>
        <div className="flex gap-2">
          <Input
            id={id}
            value={draft}
            placeholder={placeholder}
            onChange={(event) => setDraft(event.target.value)}
            onKeyDown={(event) => {
              if (event.key === "Enter") {
                event.preventDefault();
                add();
              }
            }}
          />
          <Button
            type="button"
            variant="secondary"
            onClick={add}
            disabled={!draft.trim()}
          >
            {formatMessage({ id: "cvs.editor.add" })}
          </Button>
        </div>
      </Field>
      {tags.length > 0 && (
        <ul className="flex flex-wrap gap-2">
          {tags.map((tag) => (
            <li
              key={tag}
              className="flex items-center gap-1 rounded-lg border bg-secondary py-1 pr-1 pl-3 text-sm"
            >
              {tag}
              <button
                type="button"
                className="flex size-8 items-center justify-center rounded-md hover:bg-muted"
                aria-label={formatMessage({
                  id: "cvs.editor.removeTag",
                  values: { tag },
                })}
                onClick={() => onChange(tags.filter((t) => t !== tag))}
              >
                <XIcon className="size-4" />
              </button>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
