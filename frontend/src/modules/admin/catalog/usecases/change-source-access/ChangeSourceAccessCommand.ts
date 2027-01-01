import type { SourceAccess } from "../../models/SourceControl";

export interface ChangeSourceAccessCommand {
  sourceId: string;
  version: number;
  access: SourceAccess;
}
