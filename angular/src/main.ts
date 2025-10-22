/**
 * Application Bootstrap with MSAL Initialization
 *
 * CRITICAL: MSAL must be initialized BEFORE Angular boots.
 * This ensures authentication state is ready when components load.
 *
 * Initialization sequence:
 * 1. Initialize MSAL library
 * 2. Handle redirect from Azure AD login (if user is returning from login page)
 * 3. Bootstrap Angular application
 *
 * This pattern prevents race conditions between MSAL and Angular initialization.
 */

import { bootstrapApplication } from '@angular/platform-browser';
import { appConfig, msalInstance } from './app/app.config';
import { App } from './app/app';

// Initialize MSAL and handle redirect before bootstrapping the app
msalInstance.initialize()
  .then(() => {
    // Handle redirect response from Azure AD login
    return msalInstance.handleRedirectPromise();
  })
  .then(() => {
    // Bootstrap Angular application after MSAL is ready
    bootstrapApplication(App, appConfig)
      .catch((err) => console.error(err));
  })
  .catch((err) => {
    console.error('MSAL initialization failed:', err);
  });
