import type { AuthDependencies } from "@/modules/auth/config/AuthDependencies";
import type { SystemDependencies } from "@/modules/system/config/SystemDependencies";

/**
 * Tous les gateways de l'application, injectés dans les thunks et les lectures
 * RTK Query par `extraArgument`. Un espace ou un module = une clé.
 */
export interface AppDependencies {
  auth: AuthDependencies;
  system: SystemDependencies;
}
