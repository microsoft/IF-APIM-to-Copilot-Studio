/**
 * Header Component
 *
 * Displays the application header with authentication controls.
 * - Shows "Sign in with Microsoft" button for unauthenticated users
 * - Shows user name and "Logout" button for authenticated users
 *
 * Uses redirect-based authentication flow (not popup) for better UX.
 */

import { useMsal } from '@azure/msal-react';
import { loginRequest } from '../authConfig';
import './Header.css';

const Header = () => {
  const { instance, accounts } = useMsal();
  const isAuthenticated = accounts.length > 0;
  const userName = isAuthenticated ? (accounts[0].name || accounts[0].username) : null;

  /**
   * Initiates Azure AD login via redirect.
   * User is redirected to Azure AD login page, then back to the app.
   */
  const handleLogin = () => {
    instance.loginRedirect(loginRequest).catch((error) => {
      console.error('Login failed:', error);
    });
  };

  /**
   * Logs out the user via redirect.
   * User is redirected to Azure AD logout page, then back to the app.
   */
  const handleLogout = () => {
    instance.logoutRedirect().catch((error) => {
      console.error('Logout failed:', error);
    });
  };

  return (
    <header className="app-header">
      <h1>Copilot Studio Chat</h1>
      <div className="auth-section">
        {isAuthenticated ? (
          <div className="user-info">
            <span className="user-name">Welcome, {userName}</span>
            <button className="btn btn-logout" onClick={handleLogout}>
              Logout
            </button>
          </div>
        ) : (
          <button className="btn btn-login" onClick={handleLogin}>
            Sign in with Microsoft
          </button>
        )}
      </div>
    </header>
  );
};

export default Header;
