/**
 * Application Bootstrap with MSAL Initialization
 *
 * CRITICAL: MSAL must be initialized and redirect handled BEFORE React renders.
 * This ensures authentication state is ready when components load.
 *
 * Initialization sequence:
 * 1. Initialize MSAL library
 * 2. Handle redirect from Azure AD login (if user is returning from login page)
 * 3. Render React application
 *
 * This pattern prevents race conditions between MSAL and React initialization.
 */

import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { PublicClientApplication } from '@azure/msal-browser'
import { MsalProvider } from '@azure/msal-react'
import { msalConfig } from './authConfig'
import './index.css'
import App from './App.tsx'

const msalInstance = new PublicClientApplication(msalConfig);

// Initialize MSAL and handle redirect before rendering React app
msalInstance.initialize()
  .then(() => {
    // Handle redirect response from Azure AD login
    return msalInstance.handleRedirectPromise();
  })
  .then(() => {
    // Render React application after MSAL is ready
    createRoot(document.getElementById('root')!).render(
      <StrictMode>
        <MsalProvider instance={msalInstance}>
          <App />
        </MsalProvider>
      </StrictMode>,
    );
  })
  .catch((error) => {
    console.error('MSAL initialization failed:', error);
  });
