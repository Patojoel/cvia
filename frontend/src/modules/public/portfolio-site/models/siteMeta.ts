import type { MetaDocument } from "@/modules/public/pages/models/privateMeta";

/** UC-110 R5 : hors des moteurs de recherche tant que le candidat ne l'a pas permis. */
export function addNoIndexMeta<
  TMeta extends { name: string; content: string; remove(): void },
>(doc: MetaDocument<TMeta>): () => void {
  const meta = doc.createElement("meta");
  meta.name = "robots";
  meta.content = "noindex";
  doc.head.append(meta);
  return () => meta.remove();
}
