import { type CSSProperties, Fragment } from "react";

import { displayName } from "../../../../models/displayName";

const at = (index: number) => ({ "--i": index }) as CSSProperties;

/** Le nom en très grand, une lettre après l'autre ; lu d'un seul mot par un lecteur d'écran. */
export function BigName({
  name,
  className,
}: {
  name: string;
  className?: string;
}) {
  const { lines, width } = displayName(name);
  return (
    <h1
      data-reveal=""
      className={className}
      style={{ "--name-width": width.toFixed(2) } as CSSProperties}
    >
      <span className="sr-only">{name}</span>
      {lines.map((line, index) => (
        <span key={index} className="ps-letters" aria-hidden="true">
          {[...line].map((letter, position) => (
            <i key={position} style={at(position)}>
              {letter === " " ? "\u00a0" : letter}
            </i>
          ))}
        </span>
      ))}
    </h1>
  );
}

/** Une phrase dont les mots montent l'un après l'autre ; l'écran décide des lignes. */
export function RisingWords({ sentence }: { sentence: string }) {
  return sentence
    .trim()
    .split(/\s+/)
    .map((word, index) => (
      <Fragment key={index}>
        <span className="ps-rise">
          <i style={at(index)}>{word}</i>
        </span>{" "}
      </Fragment>
    ));
}

/** Un texte dont les mots s'allument pendant qu'on descend. */
export function LitWords({
  text,
  className,
}: {
  text: string;
  className?: string;
}) {
  // Les espaces restent dans le texte : les retours à la ligne aussi.
  const words = text.trim().match(/\S+\s*/g) ?? [];
  return (
    <p
      data-progress=""
      className={className}
      style={{ "--n": words.length } as CSSProperties}
    >
      {words.map((word, index) => (
        <i key={index} className="ps-word" style={at(index)}>
          {word}
        </i>
      ))}
    </p>
  );
}
