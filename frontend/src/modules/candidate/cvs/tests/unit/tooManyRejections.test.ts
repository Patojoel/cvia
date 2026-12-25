import { describe, expect, it } from "vitest";

import type { I18nBehavior } from "@/lib/i18n/hooks/useI18n";

import { applicationsErrorMessage } from "../../../applications/infra/ui/applicationsErrorMessage";
import { documentsErrorMessage } from "../../../documents/infra/ui/documentsErrorMessage";
import { jobSearchesErrorMessage } from "../../../job-searches/infra/ui/jobSearchesErrorMessage";
import { offersErrorMessage } from "../../../offers/infra/ui/offersErrorMessage";
import { portfolioErrorMessage } from "../../../portfolio/infra/ui/portfolioErrorMessage";
import { cvsErrorMessage } from "../../infra/ui/cvsErrorMessage";

const formatMessage: I18nBehavior["formatMessage"] = ({ id }) => id;

describe("trop de sorties refusées (422 ou 429)", () => {
  it.each([
    ["cvs", cvsErrorMessage],
    ["documents", documentsErrorMessage],
    ["offers", offersErrorMessage],
    ["applications", applicationsErrorMessage],
    ["jobSearches", jobSearchesErrorMessage],
    ["portfolio", portfolioErrorMessage],
  ] as const)("%s l'explique", (module, message) => {
    for (const kind of ["business", "rateLimited"] as const)
      expect(
        message({ kind, code: "AI_TOO_MANY_REJECTIONS" }, formatMessage),
      ).toBe(`${module}.errors.AI_TOO_MANY_REJECTIONS`);
  });
});
