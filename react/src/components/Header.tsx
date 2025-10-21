import { useMsal } from '@azure/msal-react';
import { loginRequest } from '../authConfig';
import './Header.css';

const Header = () => {
  const { instance, accounts } = useMsal();
  const isAuthenticated = accounts.length > 0;
  const userName = isAuthenticated ? (accounts[0].name || accounts[0].username) : null;

  const handleLogin = () => {
    instance.loginPopup(loginRequest).catch((error) => {
      console.error('Login failed:', error);
    });
  };

  const handleLogout = () => {
    instance.logoutPopup().catch((error) => {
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
