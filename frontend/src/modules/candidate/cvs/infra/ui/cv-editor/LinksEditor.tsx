import { GlobeIcon, LinkIcon, PlusIcon, Trash2Icon } from "lucide-react";
import { useId, useState } from "react";

import { Button } from "@/components/ui/button";
import {
  Field,
  FieldHint,
  FieldError,
  FieldLabel,
  FieldLegend,
  FieldSet,
} from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { Switch } from "@/components/ui/switch";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type { CvLink } from "../../../models/CvDocument";
import {
  emptyLink,
  linkProblem,
  linkSiteOf,
  MAX_CV_LINKS,
} from "../../../models/cvLinks";

/** UC-108 : les liens professionnels, un champ par lien. Le site se reconnaît à la saisie. */
export function LinksEditor({
  links,
  onChange,
}: {
  links: readonly CvLink[];
  onChange: (links: CvLink[]) => void;
}) {
  const { formatMessage } = useI18n();
  const id = useId();
  // Une adresse à moitié tapée n'est pas encore une erreur : elle se dit en quittant le champ.
  const [typing, setTyping] = useState<number | null>(null);
  const update = (index: number, change: Partial<CvLink>) =>
    onChange(
      links.map((link, i) => (i === index ? { ...link, ...change } : link)),
    );
  return (
    <FieldSet>
      <FieldLegend>{formatMessage({ id: "cvs.links.title" })}</FieldLegend>
      <FieldHint id={`${id}-hint`}>
        {formatMessage({ id: "cvs.links.hint" })}
      </FieldHint>
      {links.map((link, index) => {
        const site = linkSiteOf(link.url);
        const problem = typing === index ? null : linkProblem(links, index);
        const Icon = site === "website" ? GlobeIcon : LinkIcon;
        const number = index + 1;
        const urlId = `${id}-url-${index}`;
        const errorId = `${id}-error-${index}`;
        const onCvId = `${id}-on-cv-${index}`;
        return (
          <div
            key={index}
            className="flex flex-col gap-2 rounded-2xl border px-3 pt-1 pb-2"
          >
            <Field invalid={problem !== null} className="gap-1">
              <div className="flex items-center gap-2">
                <Icon
                  className="size-5 shrink-0 text-primary"
                  aria-hidden="true"
                />
                <FieldLabel htmlFor={urlId} className="flex-1">
                  {site
                    ? formatMessage({ id: `cvs.links.site.${site}` })
                    : formatMessage({
                        id: "cvs.links.linkN",
                        values: { n: number },
                      })}
                </FieldLabel>
                <Button
                  type="button"
                  variant="ghost"
                  size="icon"
                  aria-label={formatMessage({
                    id: "cvs.links.remove",
                    values: { n: number },
                  })}
                  onClick={() => onChange(links.filter((_, i) => i !== index))}
                >
                  <Trash2Icon className="size-5" />
                </Button>
              </div>
              <Input
                id={urlId}
                type="url"
                inputMode="url"
                autoCapitalize="none"
                autoCorrect="off"
                spellCheck={false}
                placeholder="linkedin.com/in/awa-ngono"
                value={link.url}
                aria-invalid={problem !== null || undefined}
                aria-describedby={problem ? errorId : `${id}-hint`}
                onFocus={() => setTyping(index)}
                onBlur={() => setTyping(null)}
                onChange={(event) => update(index, { url: event.target.value })}
              />
              {problem && (
                <FieldError id={errorId}>
                  {formatMessage({ id: `cvs.links.${problem}` })}
                </FieldError>
              )}
            </Field>
            <div className="flex min-h-11 items-center justify-between gap-3">
              <label htmlFor={onCvId} className="text-sm">
                {formatMessage({ id: "cvs.links.onCv" })}
              </label>
              <Switch
                id={onCvId}
                checked={link.onCv}
                onCheckedChange={(onCv) => update(index, { onCv })}
              />
            </div>
          </div>
        );
      })}
      {links.length < MAX_CV_LINKS ? (
        <Button
          type="button"
          variant="outline"
          onClick={() => onChange([...links, emptyLink()])}
        >
          <PlusIcon />
          {formatMessage({ id: "cvs.links.add" })}
        </Button>
      ) : (
        <FieldHint>
          {formatMessage({
            id: "cvs.links.max",
            values: { count: MAX_CV_LINKS },
          })}
        </FieldHint>
      )}
    </FieldSet>
  );
}
