import {
  Fragment,
  useCallback,
  useMemo,
  useRef,
  useState,
  type CSSProperties,
  type ReactNode,
} from "react";

import type { CvDocument } from "@/modules/candidate/cvs/models/CvDocument";
import { useElementWidth } from "@/shared/hooks/useElementWidth";
import { cn } from "@/shared/lib/utils";

import type { CvRenderOptions } from "../../../models/CvLayout";
import { DEFAULT_CV_STYLE, type CvStyle } from "../../../models/CvStyle";
import {
  paperContent,
  paperTheme,
  type PaperEntry,
  type PaperLink,
  type PaperSection,
  type PaperTheme,
} from "../../../models/CvPaper";

/** Une page A4 en points, comme le PDF (595 × 842). */
const PAGE_WIDTH = 595;
const PAGE_HEIGHT = 842;
const SIDEBAR_WIDTH = 180;

export interface CvSheetProps {
  document: CvDocument;
  options: CvRenderOptions;
  /** UC-048 : l'apparence choisie ; sans elle, celle des modèles. */
  style?: CvStyle;
  /** L'image de la photo, ou null sans photo : la feuille ne la lit pas elle-même. */
  photo: ((className: string) => ReactNode) | null;
  /** La section en cours de saisie, encadrée dans l'aperçu. */
  highlight?: string | null;
  /** UC-038 : les sections encore vides, dessinées en gris ; absent hors du premier CV. */
  pending?: readonly string[];
  /** UC-100 : tout le CV, en texte lisible, et non la seule première page en image. */
  fullLength?: boolean;
  label: string;
  className?: string;
}

/**
 * La feuille du CV (première page, ou tout le CV avec `fullLength`), dessinée dans le navigateur à partir du document
 * local : elle suit la saisie sans attendre le serveur. Mêmes règles et même
 * grille que le PDF (`models/CvPaper`), à l'échelle de la largeur disponible.
 */
export function CvSheet({
  document,
  options,
  style = DEFAULT_CV_STYLE,
  photo: renderPhoto,
  highlight = null,
  pending,
  fullLength = false,
  label,
  className,
}: CvSheetProps) {
  const frame = useRef<HTMLDivElement>(null);
  const width = useElementWidth(frame);
  const [height, setHeight] = useState(PAGE_HEIGHT);
  const measure = useCallback((element: HTMLDivElement | null) => {
    if (!element) return;
    const observer = new ResizeObserver(() => setHeight(element.offsetHeight));
    observer.observe(element);
    return () => observer.disconnect();
  }, []);
  const theme = paperTheme(options.template, style);
  const content = useMemo(
    () =>
      paperContent(document, {
        format: options.format,
        showPhoto: options.showPhoto,
        hasPhoto: renderPhoto !== null,
        language: options.language,
        pending,
      }),
    [
      document,
      options.format,
      options.showPhoto,
      options.language,
      renderPhoto,
      pending,
    ],
  );
  const photo =
    content.showsPhoto && renderPhoto
      ? renderPhoto(cn("size-full", theme.roundPhoto && "rounded-full"))
      : null;

  const page: CSSProperties = {
    width: PAGE_WIDTH,
    ...(fullLength ? { minHeight: PAGE_HEIGHT } : { height: PAGE_HEIGHT }),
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
      // En entier, le texte se lit (lecteur d'écran) ; en aperçu, c'est une image.
      role={fullLength ? "document" : "img"}
      data-live={pending ? "" : undefined}
      aria-label={label}
      className={cn(
        "relative w-full overflow-hidden border bg-white text-left shadow-sm",
        !fullLength && "aspect-[595/842]",
        className,
      )}
      style={
        fullLength && width > 0
          ? { height: height * (width / PAGE_WIDTH) }
          : undefined
      }
    >
      {width > 0 && (
        <div
          ref={fullLength ? measure : undefined}
          className="absolute top-0 left-0"
          style={page}
          aria-hidden={fullLength ? undefined : true}
        >
          {theme.sidebar ? (
            <div
              className="flex h-full"
              style={fullLength ? { minHeight: PAGE_HEIGHT } : undefined}
            >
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
                {(content.contact.length > 0 ||
                  content.links.length > 0 ||
                  pending) && (
                  <div
                    data-section="contact"
                    className="flex flex-col"
                    style={{ gap: 3 }}
                  >
                    {content.contact.map((line) => (
                      <span key={line} className={NEW_LINE}>
                        {line}
                      </span>
                    ))}
                    {content.contact.length === 0 && pending && (
                      <EmptyLines count={2} />
                    )}
                    {content.links.map((link) => (
                      <span
                        key={link.href}
                        className={cn(NEW_LINE, "wrap-anywhere")}
                      >
                        <LinkText link={link} isReadable={fullLength} />
                      </span>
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
                <div data-section="header" className="flex flex-col">
                  <Name
                    name={content.fullName}
                    headline={content.headline}
                    theme={theme}
                    pending={!!pending}
                  />
                </div>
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
                data-section="header"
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
                    pending={!!pending}
                  />
                  {content.contact.length > 0 && (
                    <span data-section="contact" style={{ color: theme.muted }}>
                      {content.contact.join("  |  ")}
                    </span>
                  )}
                  {content.links.length > 0 && (
                    <span
                      className="wrap-anywhere"
                      style={{ color: theme.muted }}
                    >
                      {content.links.map((link, index) => (
                        <Fragment key={link.href}>
                          {index > 0 && "  |  "}
                          <LinkText link={link} isReadable={fullLength} />
                        </Fragment>
                      ))}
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

/** UC-108 R7 : un lien s'ouvre quand le CV se lit en entier ; dans un aperçu en image, c'est du texte. */
function LinkText({
  link,
  isReadable,
}: {
  link: PaperLink;
  isReadable: boolean;
}) {
  if (!isReadable) return link.text;
  return (
    <a
      href={link.href}
      target="_blank"
      rel="noopener noreferrer nofollow"
      className="underline underline-offset-2"
    >
      {link.text}
    </a>
  );
}

/** Premier CV (`data-live`) : une ligne qui vient d'apparaître s'éclaire un instant : on voit où va sa réponse. */
const NEW_LINE =
  "in-data-live:rounded-xs in-data-live:transition-colors in-data-live:duration-1000 in-data-live:starting:bg-highlight motion-reduce:transition-none";

/** Des barres grises à la place d'une réponse pas encore donnée. */
function EmptyLines({ count, height = 6 }: { count: number; height?: number }) {
  return Array.from({ length: count }, (_, index) => (
    <span
      key={index}
      className="block rounded-full bg-current opacity-20"
      style={{ height, marginTop: 4, width: `${[78, 92, 60][index]}%` }}
    />
  ));
}

function Name({
  name,
  headline,
  theme,
  pending,
}: {
  name: string;
  headline: string;
  theme: PaperTheme;
  pending: boolean;
}) {
  return (
    <>
      <span
        className="font-bold"
        style={{ fontSize: theme.bodySize + 12, color: theme.accent }}
      >
        {name}
        {!name && pending && <EmptyLines count={1} height={16} />}
      </span>
      {!headline && pending && <EmptyLines count={1} />}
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
          data-section={section.key}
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
          {section.entries.length === 0 && section.items.length === 0 && (
            <EmptyLines count={3} />
          )}
          {section.entries.map((entry, index) => (
            <Entry key={index} entry={entry} theme={theme} />
          ))}
          {section.items.length > 0 &&
            (inline ? (
              <span
                key={section.items.length}
                className={cn(theme.centered && "text-center", NEW_LINE)}
              >
                {section.items.join("  ·  ")}
              </span>
            ) : (
              <div className="flex flex-col" style={{ gap: 2 }}>
                {section.items.map((item, index) => (
                  <span key={index} className={NEW_LINE}>
                    {item}
                  </span>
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
          className={cn("flex", NEW_LINE)}
          style={{ paddingLeft: theme.spacing }}
        >
          <span style={{ width: 10 }}>•</span>
          <span className="flex-1">{bullet}</span>
        </div>
      ))}
    </div>
  );
}
