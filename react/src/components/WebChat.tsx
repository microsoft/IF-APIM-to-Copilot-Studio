/**
 * WebChat Component
 *
 * Integrates Bot Framework WebChat with Azure AD authentication through APIM.
 * Handles token management and XMLHttpRequest interception to ensure all
 * requests to APIM use Azure AD JWT tokens instead of Direct Line tokens.
 */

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
    /**
     * WebChat Initialization Effect
     *
     * Runs once when the component mounts and user is authenticated.
     * Sets up XHR interception, creates Direct Line connection, and renders WebChat.
     *
     * Guards:
     * - Only runs once (initializeRef prevents re-initialization)
     * - Requires DOM element (webchatRef.current)
     * - Requires authenticated user (accounts.length > 0)
     */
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

        /**
         * XMLHttpRequest Interception for Token Management
         *
         * WebChat uses XMLHttpRequest for all API calls. We intercept XHR to inject
         * fresh Azure AD JWT tokens into requests going to APIM.
         *
         * This ensures:
         * - All requests use Azure AD JWT (not Direct Line token)
         * - Tokens are automatically refreshed (preventing 401 errors)
         * - APIM can validate and authorize all requests
         */
        const originalXHROpen = XMLHttpRequest.prototype.open;
        const originalXHRSetRequestHeader = XMLHttpRequest.prototype.setRequestHeader;
        const originalXHRSend = XMLHttpRequest.prototype.send;

        // Step 1: Capture the URL when XHR request is opened
        XMLHttpRequest.prototype.open = function(method: string, url: string | URL, ...rest: any[]) {
          (this as any)._url = url.toString();
          (this as any)._method = method;
          return originalXHROpen.apply(this, [method, url, ...rest] as any);
        };

        // Step 2: Intercept Authorization header to prevent WebChat from using Direct Line token
        XMLHttpRequest.prototype.setRequestHeader = function(name: string, value: string) {
          // Skip Authorization header for APIM requests - we'll add our own in send()
          if (name === 'Authorization' && (this as any)._url?.includes(config.apim.endpoint)) {
            (this as any)._skipAuth = true;
            return;
          }

          return originalXHRSetRequestHeader.apply(this, [name, value]);
        };

        // Step 3: Inject fresh Azure AD JWT before sending request to APIM
        XMLHttpRequest.prototype.send = function(body?: Document | XMLHttpRequestBodyInit | null) {
          const url = (this as any)._url;

          // Only intercept requests going to APIM
          if (url && url.includes(config.apim.endpoint)) {
            // Get fresh Azure AD token (handles automatic refresh)
            instance.acquireTokenSilent({
              scopes: config.azure.scopes,
              account: accounts[0]
            }).then(tokenResponse => {
              // Set Azure AD JWT as Authorization header
              originalXHRSetRequestHeader.call(this, 'Authorization', `Bearer ${tokenResponse.accessToken}`);
              originalXHRSend.apply(this, [body]);
            }).catch(error => {
              console.error('Failed to get token:', error);
              originalXHRSend.apply(this, [body]);
            });
            return;
          }

          // Pass through other requests unchanged
          return originalXHRSend.apply(this, [body]);
        };

        // Create Direct Line connection with APIM endpoint
        const directLine = WebChat.createDirectLine({
          token: accessToken, // Use Azure AD JWT, not Direct Line token
          domain: `${config.apim.endpoint}/v3/directline`,
          webSocket: false
        });

        /**
         * WebChat Store Middleware
         *
         * Intercepts WebChat actions to:
         * 1. Send user info when connection is established
         * 2. Inject fresh OAuth token into outgoing messages for SSO with Copilot Studio
         *
         * The oauthAccessToken in channelData enables Single Sign-On, preventing
         * additional login prompts when the bot needs to access user resources.
         */
        const store = WebChat.createStore(
          {},
          ({ dispatch }: any) => (next: any) => async (action: any) => {
            if (action.type === 'DIRECT_LINE/CONNECT_FULFILLED') {
              // Send initial event with user info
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

            // Inject fresh access token into outgoing messages for SSO
            if (action.type === 'DIRECT_LINE/POST_ACTIVITY') {
              try {
                const freshTokenResponse = await instance.acquireTokenSilent({
                  scopes: config.azure.scopes,
                  account: accounts[0]
                });

                action = {
                  ...action,
                  payload: {
                    ...action.payload,
                    activity: {
                      ...action.payload.activity,
                      channelData: {
                        ...action.payload.activity.channelData,
                        oauthAccessToken: freshTokenResponse.accessToken
                      }
                    }
                  }
                };
              } catch (error) {
                console.error('Failed to get fresh token for SSO:', error);
              }
            }

            return next(action);
          }
        );

        // Get user initials for avatar
        const userInitials = userName.substring(0, 2).toUpperCase() || 'ME';

        // WebChat style customization
        const styleOptions = {
          hideUploadButton: true, // Hide file upload (optional - remove if needed)
          botAvatarInitials: 'CS', // Copilot Studio avatar
          userAvatarInitials: userInitials, // User's initials
        };

        /**
         * Render WebChat
         *
         * Initializes the Bot Framework WebChat UI with:
         * - Direct Line connection (through APIM)
         * - Store middleware (for SSO token injection)
         * - Style customization
         * - User identification
         */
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

        // Mark as initialized to prevent re-initialization
        initializeRef.current = true;
      } catch (error) {
        console.error('Failed to initialize WebChat:', error);
      }
    };

    initializeWebChat();
  }, [instance, accounts]);

  return (
    <div className="webchat-container">
      {/* WebChat will be rendered into this div by Bot Framework WebChat SDK */}
      <div ref={webchatRef} className="webchat"></div>
    </div>
  );
};

export default WebChat;
