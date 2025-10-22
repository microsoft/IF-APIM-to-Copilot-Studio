/**
 * Main Application Component
 *
 * This component demonstrates integrating Microsoft Copilot Studio with Azure AD authentication
 * through Azure API Management (APIM). Key features:
 *
 * 1. Azure AD Authentication: Users authenticate via MSAL (Microsoft Authentication Library)
 * 2. APIM Gateway: All requests to Copilot Studio go through APIM for security and monitoring
 * 3. Bot Framework WebChat: Embedded chat interface using WebChat SDK
 * 4. Token Management: Automatic token refresh and injection into all API requests
 *
 * Architecture Flow:
 * User → Azure AD (auth) → Angular App → APIM (JWT validation) → Copilot Studio
 */

import { Component, OnInit, OnDestroy, ElementRef, ViewChild, AfterViewInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { MsalService, MsalBroadcastService } from '@azure/msal-angular';
import { Subject, filter, takeUntil } from 'rxjs';
import { EventMessage, EventType, InteractionStatus, AuthenticationResult } from '@azure/msal-browser';
import { environment } from '../environments/environment';

// Import BotFramework WebChat
declare const window: any;

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './app.html',
  styleUrl: './app.css'
})
export class App implements OnInit, OnDestroy, AfterViewInit {
  @ViewChild('webchat', { static: false }) webchatContainer!: ElementRef;

  title = 'Copilot Studio Chat';
  isAuthenticated = false;
  userName: string | null = null;
  private readonly _destroying$ = new Subject<void>();

  constructor(
    private authService: MsalService,
    private msalBroadcastService: MsalBroadcastService
  ) {}

  ngOnInit(): void {
    // Subscribe to authentication state changes
    this.msalBroadcastService.inProgress$
      .pipe(
        filter((status: InteractionStatus) => status === InteractionStatus.None),
        takeUntil(this._destroying$)
      )
      .subscribe(() => {
        this.checkAndSetActiveAccount();
      });

    // Subscribe to login success events
    this.msalBroadcastService.msalSubject$
      .pipe(
        filter((msg: EventMessage) => msg.eventType === EventType.LOGIN_SUCCESS),
        takeUntil(this._destroying$)
      )
      .subscribe((result: EventMessage) => {
        const payload = result.payload as AuthenticationResult;
        this.authService.instance.setActiveAccount(payload.account);
        this.checkAndSetActiveAccount();
      });

    // Check authentication status
    this.checkAndSetActiveAccount();
  }

  ngAfterViewInit(): void {
    // Initialize webchat after view is ready and user is authenticated
    if (this.isAuthenticated) {
      this.initializeWebChat();
    }
  }

  checkAndSetActiveAccount(): void {
    const accounts = this.authService.instance.getAllAccounts();

    if (accounts.length > 0) {
      this.authService.instance.setActiveAccount(accounts[0]);
      this.isAuthenticated = true;
      this.userName = accounts[0].name || accounts[0].username;

      // Initialize webchat after authentication
      if (this.webchatContainer) {
        this.initializeWebChat();
      }
    } else {
      this.isAuthenticated = false;
      this.userName = null;
    }
  }

  login(): void {
    this.authService.loginRedirect({
      scopes: environment.azure.scopes,
      redirectUri: environment.azure.redirectUri
    });
  }

  logout(): void {
    this.authService.logoutRedirect();
  }

  async initializeWebChat(): Promise<void> {
    if (!this.webchatContainer || !this.isAuthenticated) {
      return;
    }

    try {
      // Access WebChat from global window object (loaded from CDN)
      const WebChat = (window as any).WebChat;

      if (!WebChat) {
        console.error('WebChat SDK not loaded. Make sure the CDN script is included in index.html');
        return;
      }

      // Get access token for APIM
      const account = this.authService.instance.getActiveAccount();
      if (!account) {
        console.error('No active account found');
        return;
      }

      const tokenResponse = await this.authService.instance.acquireTokenSilent({
        scopes: environment.azure.scopes,
        account: account
      });

      const accessToken = tokenResponse.accessToken;
      const userId = account.homeAccountId || 'user';
      const userName = account.name || 'User';

      /**
       * XMLHttpRequest Interception for Token Management
       *
       * WebChat uses XMLHttpRequest (not fetch) for all API calls. We intercept XHR
       * to inject fresh Azure AD JWT tokens into requests going to APIM.
       *
       * Why this is needed:
       * - WebChat doesn't provide a way to customize authentication headers
       * - APIM validates Azure AD JWT tokens, not Direct Line tokens
       * - Tokens expire after ~1 hour and need to be refreshed
       *
       * How it works:
       * 1. Intercept XHR open() to capture the request URL
       * 2. Intercept setRequestHeader() to skip WebChat's Authorization header
       * 3. Intercept send() to inject fresh Azure AD JWT before sending
       */
      const originalXHROpen = XMLHttpRequest.prototype.open;
      const originalXHRSetRequestHeader = XMLHttpRequest.prototype.setRequestHeader;
      const originalXHRSend = XMLHttpRequest.prototype.send;
      const authService = this.authService; // Capture in closure

      XMLHttpRequest.prototype.open = function(method: string, url: string | URL, ...rest: any[]) {
        (this as any)._url = url.toString();
        (this as any)._method = method;
        return originalXHROpen.apply(this, [method, url, ...rest] as any);
      };

      XMLHttpRequest.prototype.setRequestHeader = function(name: string, value: string) {
        // Skip Authorization header for APIM requests - we'll add it in send()
        if (name === 'Authorization' && (this as any)._url?.includes(environment.apim.endpoint)) {
          (this as any)._skipAuth = true;
          return;
        }

        return originalXHRSetRequestHeader.apply(this, [name, value]);
      };

      XMLHttpRequest.prototype.send = function(body?: Document | XMLHttpRequestBodyInit | null) {
        const url = (this as any)._url;

        if (url && url.includes(environment.apim.endpoint)) {
          // Get fresh token
          const activeAccount = authService.instance.getActiveAccount();
          if (activeAccount) {
            authService.instance.acquireTokenSilent({
              scopes: environment.azure.scopes,
              account: activeAccount
            }).then(tokenResponse => {
              originalXHRSetRequestHeader.call(this, 'Authorization', `Bearer ${tokenResponse.accessToken}`);
              originalXHRSend.apply(this, [body]);
            }).catch(error => {
              console.error('Failed to get token:', error);
              originalXHRSend.apply(this, [body]);
            });
            return;
          }
        }

        return originalXHRSend.apply(this, [body]);
      };

      // Function to get fresh token for each request
      const getToken = async (): Promise<string> => {
        try {
          const account = this.authService.instance.getActiveAccount();
          if (!account) {
            throw new Error('No active account');
          }

          const tokenResponse = await this.authService.instance.acquireTokenSilent({
            scopes: environment.azure.scopes,
            account: account
          });

          return tokenResponse.accessToken;
        } catch (error) {
          console.error('Failed to refresh token:', error);
          throw error;
        }
      };

      /**
       * WebChat Direct Line Configuration
       *
       * Creates a Direct Line connection to Copilot Studio through APIM.
       * - token: Initial Azure AD JWT for authentication
       * - domain: APIM endpoint (not directline.botframework.com)
       * - webSocket: Disabled to use polling (simpler for demo)
       *
       * Note: XHR interception (above) handles token refresh for all requests
       */
      const directLine = WebChat.createDirectLine({
        token: accessToken, // Initial Azure AD JWT
        domain: `${environment.apim.endpoint}/v3/directline`,
        webSocket: false
      });

      /**
       * WebChat Store Middleware
       *
       * Intercepts WebChat actions to:
       * 1. Send user info when connection is established (webchat/join event)
       * 2. Inject fresh OAuth token into outgoing messages for SSO (if using Manual Auth in Copilot Studio)
       *
       * The oauthAccessToken in channelData enables Single Sign-On with Copilot Studio,
       * preventing additional login prompts when the bot needs to access user resources.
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
            const freshToken = await getToken();
            action = {
              ...action,
              payload: {
                ...action.payload,
                activity: {
                  ...action.payload.activity,
                  channelData: {
                    ...action.payload.activity.channelData,
                    oauthAccessToken: freshToken
                  }
                }
              }
            };
          }

          return next(action);
        }
      );

      // Style options for the webchat
      const styleOptions = {
        hideUploadButton: true,
        botAvatarInitials: 'CS',
        userAvatarInitials: userName.substring(0, 2).toUpperCase() || 'ME',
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
        this.webchatContainer.nativeElement
      );

    } catch (error) {
      console.error('Failed to initialize WebChat:', error);
    }
  }

  ngOnDestroy(): void {
    this._destroying$.next(undefined);
    this._destroying$.complete();
  }
}
