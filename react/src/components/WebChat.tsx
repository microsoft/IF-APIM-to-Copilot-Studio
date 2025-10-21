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
  const { instance, accounts } = useMsal();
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

        // Get access token for APIM
        const tokenResponse = await instance.acquireTokenSilent({
          scopes: config.azure.scopes,
          account: accounts[0]
        });

        const accessToken = tokenResponse.accessToken;
        const userId = accounts[0].homeAccountId || 'user';
        const userName = accounts[0].name || accounts[0].username || 'User';

        // Start conversation through APIM
        const conversationResponse = await fetch(`${config.apim.endpoint}/v3/directline/conversations`, {
          method: 'POST',
          headers: {
            'Authorization': `Bearer ${accessToken}`,
            'Content-Type': 'application/json'
          }
        });

        if (!conversationResponse.ok) {
          throw new Error(`Failed to start conversation: ${conversationResponse.statusText}`);
        }

        const { conversationId, token: conversationToken } = await conversationResponse.json();

        // Create Direct Line connection with APIM endpoint
        const directLine = WebChat.createDirectLine({
          token: conversationToken,
          domain: `${config.apim.endpoint}`,
          webSocket: false // APIM may not support WebSocket in all tiers
        });

        // Create store middleware to inject access token for SSO
        const store = WebChat.createStore(
          {},
          ({ dispatch }: any) => (next: any) => (action: any) => {
            if (action.type === 'DIRECT_LINE/CONNECT_FULFILLED') {
              // Send initial event with SSO token
              dispatch({
                type: 'WEB_CHAT/SEND_EVENT',
                payload: {
                  name: 'webchat/join',
                  value: {
                    userId: userId,
                    userName: userName,
                    language: 'en-US'
                  }
                }
              });
            }

            // Inject access token into all outgoing activities
            if (action.type === 'DIRECT_LINE/POST_ACTIVITY') {
              action = {
                ...action,
                payload: {
                  ...action.payload,
                  activity: {
                    ...action.payload.activity,
                    channelData: {
                      ...action.payload.activity.channelData,
                      oauthAccessToken: accessToken
                    }
                  }
                }
              };
            }

            return next(action);
          }
        );

        // Get user initials
        const userInitials = userName.substring(0, 2).toUpperCase() || 'ME';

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
            store,
            styleOptions,
            userID: userId,
            username: userName
          },
          webchatRef.current
        );

        initializeRef.current = true;
      } catch (error) {
        console.error('Failed to initialize WebChat:', error);
      }
    };

    initializeWebChat();
  }, [instance, accounts]);

  return (
    <div className="webchat-container">
      <div ref={webchatRef} className="webchat"></div>
    </div>
  );
};

export default WebChat;
