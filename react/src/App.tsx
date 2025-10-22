/**
 * Main Application Component
 *
 * This is the root component that demonstrates integrating Microsoft Copilot Studio
 * with Azure AD authentication through Azure API Management (APIM).
 *
 * Features:
 * - Azure AD authentication via MSAL React library
 * - Conditional rendering based on authentication state
 * - WebChat component integration for authenticated users
 *
 * Architecture:
 * User → Azure AD (auth) → React App → APIM (JWT validation) → Copilot Studio
 */

import { useMsal } from '@azure/msal-react';
import Header from './components/Header';
import WebChat from './components/WebChat';
import './App.css';

function App() {
  // Get authentication state from MSAL
  const { accounts } = useMsal();
  const isAuthenticated = accounts.length > 0;

  return (
    <div className="app-container">
      {/* Header with login/logout controls */}
      <Header />

      <main className="app-main">
        {isAuthenticated ? (
          /* Show WebChat for authenticated users */
          <WebChat />
        ) : (
          /* Show welcome message for unauthenticated users */
          <div className="welcome-message">
            <h2>Welcome to Copilot Studio Chat</h2>
            <p>Please sign in with your Microsoft account to start chatting with the copilot.</p>
          </div>
        )}
      </main>
    </div>
  );
}

export default App;
