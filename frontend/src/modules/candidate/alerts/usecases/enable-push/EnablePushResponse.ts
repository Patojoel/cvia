export interface EnablePushResponse {
  /** `dismissed` : la demande a été fermée sans réponse. */
  outcome: "on" | "denied" | "dismissed";
}
