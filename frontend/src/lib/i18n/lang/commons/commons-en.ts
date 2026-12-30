import type { commonsFrLang } from "./commons-fr";

export const commonsEnLang: Record<keyof typeof commonsFrLang, string> = {
  "app.name": "CV IA",
  "app.tagline": "Your CV, tailored to every job offer.",

  "common.retry": "Try again",
  "common.close": "Close",
  "common.loading": "Loading…",

  "pagination.label": "Pages",
  "pagination.previous": "Previous page",
  "pagination.next": "Next page",
  "pagination.page": "Page {page}",
  "pagination.pageOf": "Page {page} of {count}",
  "pagination.range": "{from} to {to} of {total}",
  "pagination.size": "Rows per page",
  "pagination.sizeOption": "{size} per page",

  "language.change": "Change language",

  "theme.change": "Change theme",
  "theme.light": "Light",
  "theme.dark": "Dark",
  "theme.system": "System",
};
