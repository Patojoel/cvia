import { useMemo, useRef, type CSSProperties } from "react";

import type { CvDocument } from "@/modules/candidate/cvs/models/CvDocument";
import { useElementWidth } from "@/shared/hooks/useElementWidth";
import { cn } from "@/shared/lib/utils";

import type { CvRenderOptions } from "../../../models/CvLayout";
import type { CvPhotoVariant } from "../../../models/CvPhoto";
import { DEFAULT_CV_STYLE, type CvStyle } from "../../../models/CvStyle";
import {
  paperContent,
  paperTheme,
  type PaperEntry,
  type PaperSection,
  type PaperTheme,
} from "../../../models/CvPaper";
import { CvPhotoImage } from "./CvPhotoImage";

/** Une page A4 en points, comme le PDF (595 × 842). */
const PAGE_WIDTH = 595;
const PAGE_HEIGHT = 842;
const SIDEBAR_WIDTH = 180;

export interface CvPaperProps {
  document: CvDocument;
  options: CvRenderOptions;
  /** UC-048 : l'apparence choisie ; sans elle, celle des modèles. */
  style?: CvStyle;
  /** La version de la photo (voir `photoVersion`), ou null sans photo. */
  photoVersion: string | null;
  /** La photo montrée : celle choisie (`current`), ou l'une des deux pour comparer. */
  photoVariant?: CvPhotoVariant;
  /** La section en cours de saisie, encadrée dans l'aperçu. */
  highlight?: string | null;
  label: string;
  className?: string;
}

/**
 * La première page du CV, dessinée dans le navigateur à partir du document
 * local : elle suit la saisie sans attendre le serveur. Mêmes règles et même
 * grille que le PDF (`models/CvPaper`), à l'échelle de la largeur disponible.
 */
export function CvPaper({
  document,
  options,
  style = DEFAULT_CV_STYLE,
  photoVersion,
  photoVariant = "current",
  highlight = null,
  label,
  className,
}: CvPaperProps) {
  const frame = useRef<HTMLDivElement>(null);
  const width = useElementWidth(frame);
  const theme = paperTheme(options.template, style);
  const content = useMemo(
    () =>
      paperContent(document, {
        format: options.format,
        showPhoto: options.showPhoto,
        hasPhoto: photoVersion !== null,
        language: options.language,
      }),
    [
      document,
      options.format,
      options.showPhoto,
      options.language,
      photoVersion,
    ],
  );
  const photo =
    content.showsPhoto && photoVersion ? (
      <CvPhotoImage
        variant={photoVariant}
        version={photoVersion}
        alt=""
        className={cn("size-full", theme.roundPhoto && "rounded-full")}
      />
    ) : null;

  const page: CSSProperties = {
    width: PAGE_WIDTH,
    height: PAGE_HEIGHT,
    transform: `scale(${width / PAGE_WIDTH})`,
    transformOrigin: "top left",
    fontSize: theme.bodySize,
    lineHeight: 1.25,
    fontFamily: theme.font,
    color: theme.text,
    background: theme.background,
  };

  return (
    <div
      ref={frame}
      role="img"
      aria-label={label}
      className={cn(
        "relative aspect-[595/842] w-full overflow-hidden border bg-white shadow-sm",
        className,
      )}
    >
      {width > 0 && (
        <div className="absolute top-0 left-0" style={page} aria-hidden="true">
          {theme.sidebar ? (
            <div className="flex h-full">
              <div
                className="flex shrink-0 flex-col"
                style={{
                  color: theme.onAccent,
                  width: SIDEBAR_WIDTH,
                  padding: 22,
                  gap: theme.spacing + 4,
                  background: theme.accent,
                }}
              >
                {photo && (
                  <div
                    style={{
                      width: SIDEBAR_WIDTH - 44,
                      height: SIDEBAR_WIDTH - 44,
                    }}
                  >
                    {photo}
                  </div>
                )}
                {content.contact.length > 0 && (
                  <div className="flex flex-col" style={{ gap: 3 }}>
                    {content.contact.map((line) => (
                      <span key={line}>{line}</span>
                    ))}
                  </div>
                )}
                <Sections
                  sections={content.sections.filter((s) => s.side)}
                  theme={theme}
                  onAccent
                  highlight={highlight}
                />
              </div>
              <div
                className="flex flex-1 flex-col"
                style={{ padding: "32px 28px", gap: theme.spacing }}
              >
                <Name
                  name={content.fullName}
                  headline={content.headline}
                  theme={theme}
                />
                <Sections
                  sections={content.sections.filter((s) => !s.side)}
                  theme={theme}
                  highlight={highlight}
                />
              </div>
            </div>
          ) : (
            <div
              className="flex flex-col"
              style={{
                padding: theme.bodySize < 10 ? 28 : 40,
                gap: theme.spacing,
              }}
            >
              <div
                className="flex items-start"
                style={{
                  gap: 16,
                  paddingBottom: theme.spacing,
                  borderBottom: `1px solid ${theme.accent}`,
                }}
              >
                {photo && theme.centered && (
                  <div className="shrink-0" style={{ width: 84, height: 84 }}>
                    {photo}
                  </div>
                )}
                <div
                  className={cn(
                    "flex flex-1 flex-col",
                    theme.centered && "items-center text-center",
                  )}
                  style={{ gap: 3 }}
                >
                  <Name
                    name={content.fullName}
                    headline={content.headline}
                    theme={theme}
                  />
                  {content.contact.length > 0 && (
                    <span style={{ color: theme.muted }}>
                      {content.contact.join("  |  ")}
                    </span>
                  )}
                </div>
                {photo && !theme.centered && (
                  <div className="shrink-0" style={{ width: 84, height: 84 }}>
                    {photo}
                  </div>
                )}
              </div>
              <Sections
                sections={content.sections}
                theme={theme}
                highlight={highlight}
              />
            </div>
          )}
        </div>
      )}
    </div>
  );
}

function Name({
  name,
  headline,
  theme,
}: {
  name: string;
  headline: string;
  theme: PaperTheme;
}) {
  return (
    <>
      <span
        className="font-bold"
        style={{ fontSize: theme.bodySize + 12, color: theme.accent }}
      >
        {name}
      </span>
      {headline && (
        <span style={{ fontSize: theme.bodySize + 2, color: theme.muted }}>
          {headline}
        </span>
      )}
    </>
  );
}

function Sections({
  sections,
  theme,
  onAccent = false,
  highlight,
}: {
  sections: PaperSection[];
  theme: PaperTheme;
  onAccent?: boolean;
  highlight: string | null;
}) {
  const color = onAccent ? theme.onAccent : theme.accent;
  const inline = theme.bodySize < 10 || theme.centered;
  return (
    <div className="flex flex-col" style={{ gap: theme.spacing + 2 }}>
      {sections.map((section) => (
        <div
          key={section.key}
          className="flex flex-col"
          style={{
            gap: theme.spacing / 2,
            ...(highlight === section.key
              ? {
                  outline: "2px solid #2E4AA8",
                  outlineOffset: 3,
                  borderRadius: 2,
                }
              : {}),
          }}
        >
          <span
            className={cn(
              "font-bold uppercase",
              theme.centered && "text-center",
            )}
            style={{
              fontSize: theme.bodySize + 1,
              letterSpacing: "0.04em",
              color,
              ...(theme.centered
                ? {}
                : { borderBottom: `0.5px solid ${color}`, paddingBottom: 2 }),
            }}
          >
            {section.title}
          </span>
          {section.entries.map((entry, index) => (
            <Entry key={index} entry={entry} theme={theme} />
          ))}
          {section.items.length > 0 &&
            (inline ? (
              <span className={cn(theme.centered && "text-center")}>
                {section.items.join("  ·  ")}
              </span>
            ) : (
              <div className="flex flex-col" style={{ gap: 2 }}>
                {section.items.map((item, index) => (
                  <span key={index}>{item}</span>
                ))}
              </div>
            ))}
        </div>
      ))}
    </div>
  );
}

function Entry({ entry, theme }: { entry: PaperEntry; theme: PaperTheme }) {
  return (
    <div className="flex flex-col" style={{ gap: 2 }}>
      {(entry.heading || entry.period) && (
        <div className="flex justify-between">
          <span className="font-bold">{entry.heading}</span>
          {entry.period && (
            <span style={{ paddingLeft: 8, color: theme.muted }}>
              {entry.period}
            </span>
          )}
        </div>
      )}
      {entry.detail && (
        <span className="italic" style={{ color: theme.muted }}>
          {entry.detail}
        </span>
      )}
      {entry.text && <span className="whitespace-pre-line">{entry.text}</span>}
      {entry.bullets.map((bullet, index) => (
        <div
          key={index}
          className="flex"
          style={{ paddingLeft: theme.spacing }}
        >
          <span style={{ width: 10 }}>•</span>
          <span className="flex-1">{bullet}</span>
        </div>
      ))}
    </div>
  );
}
