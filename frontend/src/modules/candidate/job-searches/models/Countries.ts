/** UC-112 R3 : les pays où l'on cherche, comme `Countries.cs` côté API (ISO 3166-1). */
const codes = (list: string): string[] => list.trim().split(/\s+/);

export const ALL_COUNTRY_CODES = codes(`
  AD AE AF AG AI AL AM AO AR AS AT AU AW AX AZ BA BB BD
  BE BF BG BH BI BJ BL BM BN BO BQ BR BS BT BW BY BZ CA
  CC CD CF CG CH CI CK CL CM CN CO CR CU CV CW CX CY CZ
  DE DJ DK DM DO DZ EC EE EG EH ER ES ET FI FJ FK FM FO
  FR GA GB GD GE GF GG GH GI GL GM GN GP GQ GR GT GU GW
  GY HK HN HR HT HU ID IE IL IM IN IO IQ IR IS IT JE JM
  JO JP KE KG KH KI KM KN KP KR KW KY KZ LA LB LC LI LK
  LR LS LT LU LV LY MA MC MD ME MF MG MH MK ML MM MN MO
  MP MQ MR MS MT MU MV MW MX MY MZ NA NC NE NF NG NI NL
  NO NP NR NU NZ OM PA PE PF PG PH PK PL PM PN PR PS PT
  PW PY QA RE RO RS RU RW SA SB SC SD SE SG SH SI SJ SK
  SL SM SN SO SR SS ST SV SX SY SZ TC TD TG TH TJ TK TL
  TM TN TO TR TT TV TW TZ UA UG US UY UZ VA VC VE VG VI
  VN VU WF WS YE YT ZA ZM ZW
`);

const CENTRAL_AFRICA = codes(`
  AO CF CG CD CM GA GQ ST TD
`);
const WEST_AFRICA = codes(`
  BF BJ CI CV GH GM GN GW LR ML MR NE NG SH SL SN TG
`);
const REST_OF_AFRICA = codes(`
  BI BW DJ DZ EG EH ER ET IO KE KM LS LY MA MG MU MW MZ
  NA RE RW SC SD SO SS SZ TN TZ UG YT ZA ZM ZW
`);

export type CountryGroupKey =
  "mine" | "centralAfrica" | "westAfrica" | "restOfAfrica" | "restOfWorld";

export interface CountryGroup {
  key: CountryGroupKey;
  codes: string[];
}

/** Le pays du compte, puis les régions ; aucun pays deux fois. */
export function countryGroups(accountCountry: string): CountryGroup[] {
  const others = (list: readonly string[]) =>
    list.filter((code) => code !== accountCountry);
  const african = new Set([
    ...CENTRAL_AFRICA,
    ...WEST_AFRICA,
    ...REST_OF_AFRICA,
  ]);
  const groups: CountryGroup[] = [
    {
      key: "mine",
      codes: ALL_COUNTRY_CODES.filter((code) => code === accountCountry),
    },
    { key: "centralAfrica", codes: others(CENTRAL_AFRICA) },
    { key: "westAfrica", codes: others(WEST_AFRICA) },
    { key: "restOfAfrica", codes: others(REST_OF_AFRICA) },
    {
      key: "restOfWorld",
      codes: others(ALL_COUNTRY_CODES).filter((code) => !african.has(code)),
    },
  ];
  return groups.filter((group) => group.codes.length > 0);
}

export const sortByName = (
  list: readonly string[],
  nameOf: (code: string) => string,
  locale: string,
): string[] => {
  const collator = new Intl.Collator(locale);
  return [...list].sort((a, b) => collator.compare(nameOf(a), nameOf(b)));
};
