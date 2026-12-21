/** UC-012 : le numéro (E.164) de la demande et le code reçu. */
export interface AddPhoneNumberCommand {
  phoneNumber: string;
  code: string;
}
