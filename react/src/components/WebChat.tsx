import { useEffect, useRef } from 'react';
import { useMsal } from '@azure/msal-react';
import { config } from '../config';
import './WebChat.css';

// Declare WebChat on window object
declare global {
  interface Window {
    WebChat: any;
  }
}

const WebChat = () => {
  const { accounts } = useMsal();
  const webchatRef = useRef<HTMLDivElement>(null);
  const initializeRef = useRef(false);

  useEffect(() => {
    // Only initialize once
    if (initializeRef.current || !webchatRef.current || accounts.length === 0) {
      return;
    }

    const initializeWebChat = async () => {
      try {
        const WebChat = window.WebChat;

        if (!WebChat) {
          console.error('WebChat SDK not loaded. Make sure the CDN script is included in index.html');
          return;
        }

        // Create Direct Line connection
        const directLine = WebChat.createDirectLine({
          secret: config.copilotStudio.directLineSecret
        });

        // Get user initials
        const userName = accounts[0].name || accounts[0].username;
        const userInitials = userName?.substring(0, 2).toUpperCase() || 'ME';

        // Style options for the webchat
        const styleOptions = {
          hideUploadButton: true,
          botAvatarInitials: 'CS',
          userAvatarInitials: userInitials,
        };

        // Render the webchat
        WebChat.renderWebChat(
          {
            directLine,
            styleOptions,
            userID: accounts[0].homeAccountId || 'user'
          },
          webchatRef.current
        );

        initializeRef.current = true;
      } catch (error) {
        console.error('Failed to initialize WebChat:', error);
      }
    };

    initializeWebChat();
  }, [accounts]);

  return (
    <div className="webchat-container">
      <div ref={webchatRef} className="webchat"></div>
    </div>
  );
};

export default WebChat;
