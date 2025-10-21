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
    this.authService.loginPopup()
      .subscribe({
        next: (result: AuthenticationResult) => {
          this.authService.instance.setActiveAccount(result.account);
          this.checkAndSetActiveAccount();
        },
        error: (error) => console.error('Login failed:', error)
      });
  }

  logout(): void {
    this.authService.logoutPopup()
      .subscribe({
        next: () => {
          this.isAuthenticated = false;
          this.userName = null;
        },
        error: (error) => console.error('Logout failed:', error)
      });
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

      // Create Direct Line connection
      const directLine = WebChat.createDirectLine({
        secret: environment.copilotStudio.directLineSecret
      });

      // Style options for the webchat
      const styleOptions = {
        hideUploadButton: true,
        botAvatarInitials: 'CS',
        userAvatarInitials: this.userName?.substring(0, 2).toUpperCase() || 'ME',
      };

      // Render the webchat
      WebChat.renderWebChat(
        {
          directLine,
          styleOptions,
          userID: this.authService.instance.getActiveAccount()?.homeAccountId || 'user'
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
