import { useMsal } from '@azure/msal-react';
import Header from './components/Header';
import WebChat from './components/WebChat';
import './App.css';

function App() {
  const { accounts } = useMsal();
  const isAuthenticated = accounts.length > 0;

  return (
    <div className="app-container">
      <Header />
      <main className="app-main">
        {isAuthenticated ? (
          <WebChat />
        ) : (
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
