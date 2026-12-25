/** Le strict nécessaire de `document`, pour tester sans navigateur. */
export interface MetaDocument<TMeta extends MetaElement> {
  createElement(tag: "meta"): TMeta;
  head: { append(element: TMeta): void };
}

interface MetaElement {
  name: string;
  content: string;
  remove(): void;
}

/** R7 et confidentialité : hors des moteurs de recherche, et l'adresse secrète ne part pas avec les liens. */
export function addPrivateMeta<TMeta extends MetaElement>(
  doc: MetaDocument<TMeta>,
): () => void {
  const added = [
    ["robots", "noindex,nofollow"],
    ["referrer", "no-referrer"],
  ].map(([name, content]) => {
    const meta = doc.createElement("meta");
    meta.name = name!;
    meta.content = content!;
    doc.head.append(meta);
    return meta;
  });
  return () => added.forEach((meta) => meta.remove());
}
