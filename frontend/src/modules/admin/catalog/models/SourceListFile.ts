/** UC-119 R3 : la liste de sites d'un pays, un classeur ou un fichier JSON. */
export const LIST_FILE_ACCEPT =
  ".xlsx,.json,application/json,application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

const MAX_BYTES = 5 * 1024 * 1024;

export type ListFileIssue = "type" | "size" | "empty";

/** Ce qui empêche d'envoyer ce fichier ; le serveur revérifie tout. */
export function listFileIssue(file: {
  name: string;
  size: number;
}): ListFileIssue | null {
  if (!/\.(xlsx|json)$/i.test(file.name)) return "type";
  if (file.size === 0) return "empty";
  return file.size > MAX_BYTES ? "size" : null;
}
