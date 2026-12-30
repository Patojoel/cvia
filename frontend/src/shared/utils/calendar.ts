/** Calendrier : règles pures sur des jours `AAAA-MM-JJ` (mois `AAAA-MM`). */

export interface DayBounds {
  min: string;
  max: string;
}

/** Un jour choisi (`to` vide), ou une période. */
export interface DaySelection {
  from: string;
  to: string | null;
}

// En UTC : aucun changement d'heure ne décale un jour.
const toDate = (day: string): Date => new Date(`${day}T00:00:00Z`);
const toDay = (date: Date): string => date.toISOString().slice(0, 10);

export const addDays = (day: string, count: number): string => {
  const date = toDate(day);
  date.setUTCDate(date.getUTCDate() + count);
  return toDay(date);
};

export const monthOf = (day: string): string => day.slice(0, 7);

export const addMonths = (month: string, count: number): string => {
  const date = toDate(`${month}-01`);
  date.setUTCMonth(date.getUTCMonth() + count);
  return monthOf(toDay(date));
};

const lastDayOf = (month: string): string =>
  addDays(`${addMonths(month, 1)}-01`, -1);

export const isWithin = (day: string, { min, max }: DayBounds): boolean =>
  day >= min && day <= max;

export const clampDay = (day: string, { min, max }: DayBounds): string =>
  day < min ? min : day > max ? max : day;

/** La place du jour dans sa semaine ; `firstDay` : 1 lundi, 0 dimanche. */
const weekIndex = (day: string, firstDay: number): number =>
  (toDate(day).getUTCDay() - firstDay + 7) % 7;

/** Le mois en semaines de 7 cases ; `null` hors du mois. */
export function monthGrid(
  month: string,
  firstDay: number,
): (string | null)[][] {
  const first = `${month}-01`;
  const last = lastDayOf(month);
  const cells: (string | null)[] = Array<null>(weekIndex(first, firstDay)).fill(
    null,
  );
  for (let day = first; day <= last; day = addDays(day, 1)) cells.push(day);
  while (cells.length % 7 !== 0) cells.push(null);
  return Array.from({ length: cells.length / 7 }, (_, week) =>
    cells.slice(week * 7, week * 7 + 7),
  );
}

/** Premier toucher : un jour ; deuxième : la période ; troisième : on recommence. */
export function pickDay(
  selection: DaySelection | null,
  day: string,
): DaySelection {
  if (!selection || selection.to !== null) return { from: day, to: null };
  return day < selection.from
    ? { from: day, to: selection.from }
    : { from: selection.from, to: day };
}

export const closedRange = ({ from, to }: DaySelection) => ({
  from,
  to: to ?? from,
});

/** Le mois entier, coupé aux bornes. */
export const monthRange = (month: string, bounds: DayBounds) => ({
  from: clampDay(`${month}-01`, bounds),
  to: clampDay(lastDayOf(month), bounds),
});

/** Les mois qu'on peut prendre « en entier » depuis leur premier jour, le plus récent d'abord. */
export function monthsInBounds({ min, max }: DayBounds): string[] {
  const months: string[] = [];
  for (
    let month = monthOf(max);
    `${month}-01` >= min;
    month = addMonths(month, -1)
  )
    months.push(month);
  return months;
}

/** Le même quantième un autre mois, ou le dernier jour s'il n'existe pas. */
const shiftMonth = (day: string, count: number): string => {
  const month = addMonths(monthOf(day), count);
  const wanted = `${month}-${day.slice(8)}`;
  const last = lastDayOf(month);
  return wanted > last ? last : wanted;
};

/** Le jour que vise une touche, dans les bornes ; `null` : touche sans effet. */
export function moveFocus(
  day: string,
  key: string,
  firstDay: number,
  bounds: DayBounds,
): string | null {
  const targets: Record<string, () => string> = {
    ArrowLeft: () => addDays(day, -1),
    ArrowRight: () => addDays(day, 1),
    ArrowUp: () => addDays(day, -7),
    ArrowDown: () => addDays(day, 7),
    Home: () => addDays(day, -weekIndex(day, firstDay)),
    End: () => addDays(day, 6 - weekIndex(day, firstDay)),
    PageUp: () => shiftMonth(day, -1),
    PageDown: () => shiftMonth(day, 1),
  };
  const target = targets[key];
  return target ? clampDay(target(), bounds) : null;
}
