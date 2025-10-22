/**
 * MSAL Authentication Configuration
 *
 * Configures Microsoft Authentication Library (MSAL) for Azure AD authentication.
 * - clientId: Azure AD app registration ID
 * - authority: Azure AD tenant endpoint
 * - redirectUri: Where Azure AD redirects after authentication
 * - cacheLocation: LocalStorage for persistent sessions across tabs
 * - logLevel: Warning (only show warnings and errors, not verbose info)
 */

import type { Configuration, PopupRequest } from '@azure/msal-browser';
import { LogLevel } from '@azure/msal-browser';
import { config } from './config';

/**
 * MSAL Configuration
 */
export const msalConfig: Configuration = {
  auth: {
    clientId: config.azure.clientId,
    authority: config.azure.authority,
    redirectUri: config.azure.redirectUri,
    postLogoutRedirectUri: config.azure.redirectUri,
    navigateToLoginRequestUrl: true,
  },
  cache: {
    cacheLocation: 'localStorage',
    storeAuthStateInCookie: false,
  },
  system: {
    loggerOptions: {
      loggerCallback: (level, message, containsPii) => {
        if (containsPii) {
          return;
        }
        switch (level) {
          case LogLevel.Error:
            console.error(message);
            return;
          case LogLevel.Warning:
            console.warn(message);
            return;
        }
      },
      logLevel: LogLevel.Warning, // Only log warnings and errors
    },
  },
};

/**
 * Login Request Configuration
 *
 * Scopes requested during sign-in. Using the APIM access scope
 * to ensure the user can authenticate against APIM.
 */
export const loginRequest: PopupRequest = {
  scopes: config.azure.scopes,
  redirectUri: config.azure.redirectUri,
};
