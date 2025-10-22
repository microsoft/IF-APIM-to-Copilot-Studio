# Copilot Studio Setup for APIM Integration

This guide provides complete instructions for configuring Microsoft Copilot Studio to receive authenticated requests from Azure API Management (APIM) and handle user identity.

## Overview

When using APIM as a gateway, your Copilot Studio bot receives user requests that include:
- **User Identity**: Extracted from JWT tokens by APIM and passed via `Activity.From.Id` and `Activity.From.Name`
- **User Context**: User ID, name, email, and other claims from channelData
- **Optional SSO Tokens**: OAuth access tokens for advanced scenarios

This guide covers two approaches for integrating Copilot Studio with APIM:
- **Approach 1 (Simplest: Sufficient for most scenarios)**: No Authentication - User identity passed via Direct Line Activity
- **Approach 2 (Recommended: Advanced SSO scenarios)**: Manual Authentication with token exchange

## Prerequisites

- A Copilot Studio bot (created at [copilotstudio.microsoft.com](https://copilotstudio.microsoft.com))
- An Azure Entra ID app registration (same one used by your applications)
- Admin access to both Copilot Studio and Azure Portal

## Step 1: Enable Direct Line Channel

### 1.1 Configure Direct Line

1. Go to [Copilot Studio](https://copilotstudio.microsoft.com)
2. Open your bot
3. Navigate to **Settings** > **Security** > **Web channel security**
4. Find **Require secured access** and **Turn on** if not enabled)
   - If you enable secured access, a modal will confirm your choice.
5. **Copy one of the secret keys** - you'll need this for APIM configuration
6. Click the back arrow to return to the security page.

### 1.2 Important Notes

- The Direct Line secret will be stored in APIM Named Values (see [APIM-SETUP.md](./APIM-SETUP.md))
- Never expose this secret to client applications
- Rotate secrets regularly for security
- You can have up to 2 active secrets to allow for rotation without downtime

## Step 2: Choose Your Authentication Approach

You have two options for handling user identity in Copilot Studio when using APIM:

### Approach 1: No Authentication (Not Recommended)

**Best for**: Most scenarios where user identity needs to be passed from APIM to Copilot Studio

**How it works**:
- APIM validates the user's JWT token
- APIM extracts user information (ID, name, email) from the JWT
- APIM passes user identity to Copilot Studio via `Activity.From.Id` and `Activity.From.Name` in the Direct Line API call
- Copilot Studio accesses user identity via system variables (`Activity.From.Name`) without requiring separate authentication

**Configuration**:
1. In Copilot Studio, go to **Settings** > **Security** > **Authentication**
2. Select **No authentication**
3. Click **Save**

**Accessing User Information in Your Bot**:
- In the **On Conversation Start** system topic, create global variables:
  ```
  Set Global Variable: Global.UserName = Activity.From.Name
  Set Global Variable: Global.UserId = Activity.From.Id
  ```
- Access `Activity.ChannelData.userPrincipalName` for user's email (passed by APIM)
- Access `Activity.ChannelData.tenantId` for Azure AD tenant ID (passed by APIM)
- Use these global variables throughout your bot topics

**Pros**:
- ✅ Simpler setup - no authentication configuration needed in Copilot Studio
- ✅ User identity automatically available from APIM
- ✅ No login prompts for users
- ✅ Works for most common scenarios

**Cons**:
- ❌ Cannot use `User.AccessToken` variable for calling Microsoft Graph APIs
- ❌ Cannot leverage Copilot Studio's built-in authentication actions

**When to use**: Use this approach when you only need to identify who the user is and don't need to call Microsoft Graph APIs on behalf of the user from within Copilot Studio.

---

### Approach 2: Manual Authentication with SSO (Advanced)

**Best for**: Advanced scenarios where the bot needs to call Microsoft Graph APIs on behalf of the user

**How it works**:
- APIM validates the user's JWT token
- APIM passes both user identity AND the access token to Copilot Studio via `channelData.oauthAccessToken`
- Copilot Studio is configured with manual authentication (Azure Entra ID)
- Token exchange allows SSO - user doesn't see a login prompt
- Bot can use `User.AccessToken` variable to call Microsoft Graph APIs

**Configuration**:

#### 2.1 Enable Manual Authentication

1. In your Copilot Studio bot, go to **Settings** > **Security** > **Authentication**
2. Select **Authenticate manually**
3. Uncheck (disable) **Require users to sign in**

#### 2.2 Configure Azure AD Authentication

Choose one of the following options:

**Option A - Federated Credentials (Recommended)**:
- **Service provider**: Select **Microsoft Entra ID V2 with federated credentials**
- **Client ID**: Enter your Azure AD app registration Client ID
- Copy the returned **Federated credential issuer** and **value**
- In Azure Portal, go to your App Registration > **Certificates & secrets** > **Federated credentials** > **Add credential**
- Paste the issuer and value from Copilot Studio
- **Scopes**: Enter `profile openid User.Read` (add additional scopes as needed, e.g., `Read Sites.Read.All Files.Read.All` if SharePoint access is needed)

**Option B - Client Secrets**:
- **Service provider**: Select **Microsoft Entra ID V2 with client secrets**
- **Client ID**: Enter your Azure AD app registration Client ID
- **Client secret**: Enter a client secret from Azure Portal > App Registration > **Certificates & secrets**
- **Scopes**: Enter `profile openid User.Read` (add additional scopes as needed, e.g., `Read Sites.Read.All Files.Read.All` if SharePoint access is needed)

3. Click **Save**

#### 2.3 Azure Portal Configuration

1. Go to Azure Portal > Your App Registration
2. Under **Authentication**, add redirect URI: `https://token.botframework.com/.auth/web/redirect` (Web platform)
3. Select both **Access tokens** and **ID tokens** checkboxes
4. Under **API permissions**, grant admin consent for Microsoft Graph permissions
5. Ensure `openid`, `profile`, and any required Microsoft Graph permissions are added

#### 2.4 Test Authentication

1. In Copilot Studio, test the bot in the Test canvas
2. You should see an authentication prompt (this will be bypassed with SSO when using APIM)
3. Sign in and verify the connection works

**Accessing User Information and Token**:
- Add an **Authenticate** node to your topics (under **Call an action** > **Authenticate**)
- Access `User.DisplayName`, `User.Id`, and `User.IsLoggedIn` variables
- Access `User.AccessToken` to call Microsoft Graph APIs via Power Automate flows

**Pros**:
- ✅ Full SSO support with token exchange
- ✅ Access to `User.AccessToken` for Microsoft Graph API calls
- ✅ Built-in authentication actions and variables

**Cons**:
- ❌ More complex setup required
- ❌ Requires Azure AD app registration configuration
- ❌ Need to manage client secrets or federated credentials

**When to use**: Use this approach when your bot needs to call Microsoft Graph APIs (read email, calendar, files, etc.) on behalf of the user.

---

## Step 3: Configure User Identity Passthrough from APIM

Ensure your APIM policy is configured to pass user identity to Copilot Studio. See [APIM-SETUP.md](./APIM-SETUP.md) for the complete APIM policy configuration.

**Key requirements for both approaches**:

The APIM "Send Activity" operation policy must:
1. Extract user information from the validated JWT token
2. Set `from.id` to the user's Azure AD object ID (`oid` claim)
3. Set `from.name` to the user's display name (`name` claim)
4. Pass additional user context via `channelData`

**For Approach 1 (No Authentication)**:
```xml
body["from"]["id"] = jwt.Claims.GetValueOrDefault("oid", "unknown");
body["from"]["name"] = jwt.Claims.GetValueOrDefault("name", "User");
body["channelData"]["userPrincipalName"] = jwt.Claims.GetValueOrDefault("preferred_username", "");
body["channelData"]["tenantId"] = jwt.Claims.GetValueOrDefault("tid", "");
```

**For Approach 2 (Manual Authentication)**:
In addition to the above, also pass the access token:
```xml
body["channelData"]["oauthAccessToken"] = (string)context.Variables["user-token"];
```

This enables SSO and prevents the login prompt from appearing.

## Step 4: Implement User Identification in Your Bot Topics

Depending on which approach you chose, here's how to access user information in your bot:

### For Approach 1 (No Authentication):

**In the "On Conversation Start" system topic**:

1. Create global variables to store user identity:
   ```
   Set Variable: Global.UserName = Activity.From.Name
   Set Variable: Global.UserId = Activity.From.Id
   ```

2. If you need to access channelData (for email, tenant ID):
   - Create a global variable for user email
   - Use Power Fx to parse: `Activity.ChannelData.userPrincipalName`
   - Note: You may need to use "Parse value" in Variable Management for complex channelData access

3. Use these global variables throughout your bot:
   ```
   Message: "Welcome back, {Global.UserName}!"
   Message: "Your user ID is {Global.UserId}"
   ```

**Example On Conversation Start Topic**:
```
[System] On Conversation Start
  ├─ Set Variable: Global.UserName = Activity.From.Name
  ├─ Set Variable: Global.UserId = Activity.From.Id
  └─ Message: "Hi {Global.UserName}, how can I help you today?"
```

### For Approach 2 (Manual Authentication):

**Add authentication to your topics**:

1. In your topic, add an **Authenticate** node:
   - Click **+ Add node**
   - Select **Call an action** > **Authenticate**

2. The authentication node will:
   - Check for token in `channelData.oauthAccessToken` (passed by APIM)
   - If valid token exists, skip login prompt (SSO!)
   - If no token, prompt user to authenticate

3. After authentication, access built-in variables:
   - `User.DisplayName` - User's display name
   - `User.Id` - User's ID from identity provider
   - `User.AccessToken` - Token for calling Microsoft Graph APIs
   - `User.IsLoggedIn` - Boolean indicating authentication status

**Example Topic with Authentication**:
```
[Custom Topic]
  ├─ Authenticate (Call an action)
  │  └─ Success path
  │     ├─ Message: "Welcome {User.DisplayName}!"
  │     └─ [Continue with authenticated actions]
  └─ Failure path
     └─ Message: "Authentication failed. Please try again."
```

**Calling Microsoft Graph APIs**:

Use the `User.AccessToken` variable in Power Automate flows:
1. Create a Power Automate flow
2. Add HTTP action
3. Set Authorization header: `Bearer {User.AccessToken}`
4. Call Microsoft Graph endpoint (e.g., `https://graph.microsoft.com/v1.0/me`)
5. Return results to Copilot Studio

## Step 5: Configure API Permissions (For Approach 2 Only)

**Note**: This step is only required if you chose Approach 2 (Manual Authentication) and your bot needs to access Microsoft Graph APIs.

### 5.1 Add API Permissions

1. Go to Azure Portal > Your App Registration
2. Navigate to **API permissions**
3. Click **+ Add a permission**
4. Select **Microsoft Graph** > **Delegated permissions**
5. Add the permissions your bot needs:
   - `User.Read` - Read user profile
   - `Mail.Read` - Read user's email
   - `Calendars.Read` - Read user's calendar
   - etc.

### 5.2 Grant Admin Consent

1. In the **API permissions** blade
2. Click **Grant admin consent for [Your Organization]**
3. Click **Yes** to confirm

**Note**: Admin consent is required for organization-wide access. Without it, each user will be prompted to consent individually.

## Step 6: Configure SharePoint and Knowledge Source Access (Approach 2 Only)

**Note**: This step is only required if you're using Approach 2 (Manual Authentication) and your bot needs to access SharePoint sites, OneDrive files, or other Microsoft Graph-based knowledge sources.

### Why This Is Needed

When Copilot Studio uses knowledge sources like SharePoint sites, it needs Microsoft Graph API permissions to read those files on behalf of the authenticated user. This requires:

1. **Additional API Permissions** in Azure AD for Microsoft Graph
2. **Updated Scopes** in Copilot Studio federated authentication
3. **On-Behalf-Of (OBO) Token Exchange** configuration in Azure AD

### 6.1 Update Copilot Studio Authentication Scopes

Update your federated authentication configuration in Copilot Studio to include SharePoint scopes:

**Previous Scopes** (basic identity only):
```
profile openid User.Read
```

**Updated Scopes** (with SharePoint access):
```
profile openid User.Read Sites.Read.All Files.Read.All
```

Or if you need write access:
```
profile openid User.Read Sites.ReadWrite.All Files.ReadWrite.All
```

**Where to Update**:
1. Go to **Copilot Studio** → **Settings** → **Security** → **Authentication**
2. Find your **Manual Authentication** configuration
3. Locate the **Scopes** field
4. Update to include `Sites.Read.All` and `Files.Read.All`
5. Click **Save**

### 6.2 Add Microsoft Graph API Permissions in Azure Portal

Your Azure AD app registration needs explicit permissions to access Microsoft Graph on behalf of users.

**Steps**:

1. Go to **Azure Portal** → **App Registrations** → Your App
2. Navigate to **API permissions**
3. Click **+ Add a permission**
4. Select **Microsoft Graph**
5. Select **Delegated permissions**
6. Search for and add these permissions:
   - ✅ `User.Read` (should already exist)
   - ✅ `Sites.Read.All` - Read items in all site collections
   - ✅ `Files.Read.All` - Read all files user can access

   Optional (if you need write access):
   - `Sites.ReadWrite.All` - Read and write items in all site collections
   - `Files.ReadWrite.All` - Have full access to all files user can access

7. Click **Add permissions**
8. Click **Grant admin consent for [Your Organization]**
9. Click **Yes** to confirm

**Verify Permissions**:
After granting consent, you should see in the API permissions list:
- Microsoft Graph (3 permissions minimum)
  - `User.Read` - Delegated - Status: **Granted for [Org]**
  - `Sites.Read.All` - Delegated - Status: **Granted for [Org]**
  - `Files.Read.All` - Delegated - Status: **Granted for [Org]**

### 6.3 Configure On-Behalf-Of (OBO) Token Exchange

This is the critical step that allows Copilot Studio to exchange the token your app provides for a Microsoft Graph token with SharePoint permissions.

**Why OBO Is Needed**:
- Your applications authenticate users and get tokens with audience `api://your-client-id/access_as_user`
- These tokens are passed to Copilot Studio via `channelData.oauthAccessToken`
- Copilot Studio needs tokens with audience `https://graph.microsoft.com` to access SharePoint
- OBO flow allows Copilot Studio to exchange your app's token for a Graph token
- This happens automatically without prompting the user again

**Configuration Steps**:

1. Go to **Azure Portal** → **App Registrations** → Your App
2. Navigate to **Expose an API** (in the left menu)
3. Scroll down to **Authorized client applications**
4. Click **+ Add a client application**
5. **Client ID**: Enter `00000003-0000-0000-c000-000000000000`
   - This is Microsoft Graph's application ID
6. Under **Authorized scopes**, check your exposed scope:
   - ✅ `api://your-client-id/access_as_user`
7. Click **Add application**

**What This Does**:
- Allows Microsoft Graph to request tokens on behalf of users authenticated by your app
- Enables the OBO (On-Behalf-Of) flow that Copilot Studio uses for token exchange
- When Copilot needs SharePoint access, it exchanges your app token for a Graph token automatically
- Users don't see additional login prompts (true SSO!)

### 6.4 User Experience with SharePoint Knowledge Sources

**First Time a User Accesses SharePoint Data**:

1. User opens your app (Angular/React/MVC/WPF) and signs in
2. User starts chatting with the bot - basic questions work fine
3. User asks a question that requires SharePoint knowledge source
4. **Copilot Studio shows a "Sign in" button** (first time only)
5. User clicks the button and consents to SharePoint access
6. Consent is cached - **future sessions won't show the button**
7. Bot can now access SharePoint data for this user

**Subsequent Sessions**:
- User signs into your app
- Bot can immediately access SharePoint - no login button
- Consent is remembered (cached by Azure AD)
- Seamless experience!

### 6.5 Desktop App Limitations with Graph Scopes (WPF and Console Apps)

Desktop applications (WPF and console apps) have limitations when requesting multiple resource scopes in a single authentication request.

**The Issue**:

**WPF App** - WAM (Windows Account Manager) limitation:
- Windows Account Manager has compatibility issues with Microsoft Graph scopes
- Error `-895352830` (WAM_E_INCORRECT_CONFIGURATION) occurs
- WAM works perfectly with your API scope but fails when adding Graph scopes

**Console App** - Multi-resource limitation:
- Azure AD error: `AADSTS28000: Provided value for the input parameter scope is not valid because it contains more than one resource`
- Console apps using device code or interactive flows cannot request scopes from multiple resources (your API + Microsoft Graph) in one authentication call
- This is a platform limitation, not an app configuration issue

**The Solution**:
- Keep desktop app scopes simple - only request `api://your-client-id/access_as_user`
- Let Copilot Studio handle SharePoint authentication via the login button
- This provides better separation of concerns and follows Microsoft's recommended pattern

**Configuration for Desktop Apps**:

**WPF** (`wpf/appsettings.json`):
```json
"Scopes": [
  "api://your-client-id/access_as_user"
]
```

**Console** (`dotnetcore/appsettings.json`):
```json
"Scopes": [
  "api://your-client-id/access_as_user"
]
```

Do NOT include Graph scopes in desktop apps - they will cause authentication failures.

### 6.6 Angular, React, and MVC Apps

The web apps (Angular, React, MVC) CAN include Graph scopes if desired, but it's **not required** for SharePoint access in Copilot Studio.

**Recommended Configuration** (keep it simple):
```javascript
scopes: ['api://YOUR_CLIENT_ID/access_as_user']
```

**Alternative** (include Graph scopes - will work but adds complexity):
```javascript
scopes: [
  'api://YOUR_CLIENT_ID/access_as_user',
  'https://graph.microsoft.com/Sites.Read.All',
  'https://graph.microsoft.com/Files.Read.All'
]
```

**Why Simple Is Better**:
- ✅ Faster initial authentication (fewer scopes to consent)
- ✅ Follows principle of least privilege
- ✅ Copilot Studio handles SharePoint auth when needed
- ✅ Better separation of concerns

### 6.7 Troubleshooting SharePoint Access

**Issue**: Login button appears every time, consent not cached

**Possible Causes**:
- Admin consent not granted in Azure Portal
- OBO configuration missing (Microsoft Graph not added as authorized client)
- Scopes mismatch between app and Copilot Studio

**Solutions**:
1. Verify admin consent shows "Granted for [Org]" in API permissions
2. Check Microsoft Graph (`00000003-0000-0000-c000-000000000000`) is listed under Expose an API → Authorized client applications
3. Ensure Copilot Studio scopes match the permissions granted in Azure AD
4. Clear browser cache and test in incognito mode

**Issue**: "You don't have access to this bot" error after clicking login button

**Possible Causes**:
- OBO flow not configured (Microsoft Graph not authorized)
- Token audience mismatch
- Missing API permissions

**Solutions**:
1. Add Microsoft Graph as authorized client application (see section 6.3)
2. Verify app exposes the `access_as_user` scope
3. Grant admin consent for all Microsoft Graph permissions
4. Wait a few minutes for Azure AD changes to propagate

**Issue**: Bot cannot access SharePoint files

**Possible Causes**:
- User doesn't have permissions to the SharePoint site
- SharePoint scopes not included in Copilot Studio configuration
- Token doesn't include required scopes

**Solutions**:
1. Verify user has access to the SharePoint site in SharePoint directly
2. Check Copilot Studio authentication scopes include `Sites.Read.All`
3. Verify Microsoft Graph permissions are granted in Azure Portal
4. Test using Graph Explorer to confirm user can access the site

## Step 7: Test User Identity Flow End-to-End

### 7.1 Testing Checklist

**For Approach 1 (No Authentication)**:
- ✅ Direct Line channel enabled in Copilot Studio
- ✅ Authentication set to "No authentication"
- ✅ APIM policies configured to validate JWT
- ✅ APIM policies set `from.id` and `from.name` in activities
- ✅ APIM policies inject user context into `channelData`
- ✅ Bot topics access `Activity.From.Name` and create global variables
- ✅ Application authenticates users with Azure AD
- ✅ Application sends JWT token to APIM

**For Approach 2 (Manual Authentication)**:
- ✅ Direct Line channel enabled in Copilot Studio
- ✅ Manual authentication configured with Azure AD
- ✅ APIM policies configured to validate JWT
- ✅ APIM policies set `from.id`, `from.name`, AND `channelData.oauthAccessToken`
- ✅ Authentication node added to bot topics
- ✅ Microsoft Graph API permissions granted (if needed)
- ✅ Application authenticates users with Azure AD
- ✅ Application sends JWT token to APIM

### 7.2 Test the Flow

1. **Start your application** (any of the 5 demos)
2. **Authenticate with Azure AD** - you'll see the login prompt in the app
3. **Start chatting** with the bot
4. **Verify user identity is recognized**:
   - **Approach 1**: Bot should greet you by name immediately (e.g., "Hi John Doe!")
   - **Approach 2**: You should NOT see a second login prompt from the bot (SSO works!)
   - The bot should have access to your user information
   - Check bot responses for personalization

### 7.3 Verify in Copilot Studio

1. Go to Copilot Studio > **Analytics** > **Sessions**
2. Find your conversation
3. Click to view details
4. Verify:
   - User ID is correctly identified (check the conversation transcript)
   - **Approach 1**: User identity shows from Direct Line `from.id`
   - **Approach 2**: Authentication status shows as authenticated
   - Messages show the correct user name

## Step 8: Implement User Personalization

Now that you have user identity working, you can personalize the bot experience:

### 8.1 Use User Information in Topics

**For Approach 1**:
In your topics, reference the global variables you created:
```
Message: "Welcome back, {Global.UserName}!"
Message: "Your user ID is {Global.UserId}"
```

**For Approach 2**:
In your topics, use the built-in authentication variables:
```
Message: "Welcome back, {User.DisplayName}!"
Message: "Your email is {User.Id}"
```

### 8.2 Call Microsoft Graph APIs (Approach 2 Only)

With the user's token, you can call Microsoft Graph:

1. Create a **Power Automate** flow
2. Use the **HTTP** action
3. Call Microsoft Graph endpoints:
   ```
   GET https://graph.microsoft.com/v1.0/me
   Authorization: Bearer {token}
   ```

4. Use the response in your bot:
   - Display user's profile picture
   - Show calendar events
   - Access emails
   - etc.

### 8.3 Example: Get User Profile (Approach 2 Only)

**Power Automate Flow**:
```
1. Trigger: When a Copilot Studio topic calls this flow
2. Input: token (text) - pass {User.AccessToken}
3. HTTP Request:
   - Method: GET
   - URI: https://graph.microsoft.com/v1.0/me
   - Headers:
     - Authorization: Bearer @{triggerBody()['token']}
4. Parse JSON from the response
5. Return to Copilot Studio:
   - DisplayName
   - JobTitle
   - Department
```

**In Copilot Studio Topic**:
```
1. Authenticate (Call an action)
2. Call Power Automate flow, passing {User.AccessToken}
3. Store result in variable
4. Display: "Hello {DisplayName}, I see you're a {JobTitle} in {Department}"
```

## Step 9: Handle Token Expiration (Approach 2 Only)

**Note**: This step is only relevant for Approach 2 (Manual Authentication).

### 9.1 Token Lifetime

Azure AD access tokens typically expire after 60-90 minutes. Your bot should handle this:

**Option A: Automatic Refresh** (Recommended)
- Applications refresh tokens automatically using MSAL
- New token is sent with each message
- No action needed in Copilot Studio

**Option B: Re-authentication Prompt**
- If token is expired and refresh fails
- Bot should detect this (Graph API call returns 401)
- Prompt user to re-authenticate

### 9.2 Implementing Token Validation

Create a reusable topic or flow:

```
1. Before calling Graph API, validate token
2. Make a test call to /me endpoint
3. If 401 Unauthorized:
   - Clear authentication
   - Prompt user to re-authenticate
4. If 200 OK:
   - Proceed with the operation
```

## Step 10: Security Best Practices

### 10.1 Token Handling

- ✅ **DO** validate tokens on the backend (APIM does this)
- ✅ **DO** use HTTPS for all communications
- ✅ **DO** log authentication events for auditing
- ❌ **DON'T** log or display actual tokens
- ❌ **DON'T** store tokens longer than necessary
- ❌ **DON'T** send tokens to third-party services

### 10.2 User Consent

- Clearly communicate what data the bot accesses
- Only request necessary permissions (principle of least privilege)
- Provide a privacy policy link
- Allow users to revoke consent

### 10.3 Monitoring

Monitor user interactions in Copilot Studio:

1. Go to **Analytics** > **Sessions**
2. Check for:
   - **Approach 1**: User ID consistency across conversations
   - **Approach 2**: Authentication success rates
   - Unusual access patterns
   - Failed requests

## Troubleshooting

### Issue: Bot doesn't recognize user identity (Approach 1)

**Possible Causes**:
- APIM not setting `from.id` and `from.name` correctly
- Bot not accessing `Activity.From.Name` in topics
- Global variables not created in On Conversation Start topic

**Solutions**:
1. Check APIM policy - verify `from.id` and `from.name` are set in the activity body
2. Verify bot topics are accessing `Activity.From.Name`
3. Ensure global variables are created in the On Conversation Start system topic
4. Check APIM logs to see the activity JSON being sent to Direct Line

### Issue: Bot prompts for login despite SSO (Approach 2)

**Possible Causes**:
- Token not being passed in channelData.oauthAccessToken
- Token expired or invalid
- Authentication not configured correctly in Copilot Studio

**Solutions**:
1. Check APIM policy - verify token is injected into channelData.oauthAccessToken
2. Check token expiration in APIM logs
3. Ensure manual authentication is enabled in Copilot Studio
4. Verify the authentication node is added to topics

### Issue: Graph API calls fail with 401 (Approach 2)

**Possible Causes**:
- Token expired
- Insufficient scopes/permissions
- Token not valid for Microsoft Graph

**Solutions**:
1. Check token expiration time
2. Verify scopes include `User.Read` or required permissions
3. Check that admin consent was granted in Azure Portal
4. Validate token using [jwt.ms](https://jwt.ms)

### Issue: User information not available in bot

**Possible Causes**:
- APIM not extracting claims correctly from JWT
- User info not included in JWT token
- Bot not accessing the correct variables

**Solutions**:
1. Check APIM policy extracts `oid`, `name`, `preferred_username` from JWT
2. Verify Azure AD token includes required claims (use jwt.ms to inspect)
3. Test Direct Line connection directly to verify activity structure
4. **Approach 1**: Ensure bot accesses `Activity.From.Name` in On Conversation Start topic
5. **Approach 2**: Ensure authentication node is added before accessing User variables

### Issue: Different users see each other's data

**Possible Causes**:
- User ID not being passed correctly
- Bot not using user context properly
- Conversation ID reuse

**Solutions**:
1. Verify APIM sets `from.id` from JWT `oid` claim
2. **Approach 1**: Ensure bot stores Activity.From.Id in unique global variables per conversation
3. **Approach 2**: Ensure bot uses User.Id for user identification
4. Check that each user gets a unique conversation ID
5. Verify APIM rate limiting is per-user (using `user-id` variable)

## Advanced Configuration

### Custom Claims

If you need custom claims from Azure AD:

1. **Add Optional Claims** in Azure Portal:
   - Go to App Registration > **Token configuration**
   - Click **Add optional claim**
   - Select **Access** token type
   - Add claims (e.g., `upn`, `groups`, `roles`)

2. **Extract in APIM**:
   ```xml
   <set-variable name="user-role" value="@{
       var jwt = (Jwt)context.Variables["validated-jwt"];
       return jwt.Claims.GetValueOrDefault("roles", "user");
   }" />
   ```

3. **Pass to Copilot Studio**:
   ```xml
   body["channelData"]["userRole"] = context.Variables["user-role"];
   ```

4. **Use in Bot**:
   Access via `Activity.Value.channelData.userRole`

### Multi-Tenant Support

For multi-tenant bots:

1. **Azure AD Configuration**:
   - Set **Supported account types** to "Multitenant"
   - Update authority URL to use `common`: `https://login.microsoftonline.com/common`

2. **APIM Configuration**:
   ```xml
   <issuers>
       <issuer>https://login.microsoftonline.com/{tid}/v2.0</issuer>
       <issuer>https://sts.windows.net/{tid}/</issuer>
   </issuers>
   ```

3. **Copilot Studio**:
   - Use the `tenantId` from channelData to identify tenant
   - Implement tenant-specific logic if needed

## Testing Tools

### Test JWT Token

Use [jwt.ms](https://jwt.ms) to decode and validate tokens:
1. Copy the access token from your app
2. Paste into jwt.ms
3. Verify:
   - `aud` (audience) matches your Client ID
   - `iss` (issuer) is from your tenant
   - `scp` (scopes) includes required permissions
   - `exp` (expiration) is in the future

### Test Graph API

Use [Graph Explorer](https://developer.microsoft.com/graph/graph-explorer):
1. Sign in with your account
2. Try the same Graph API calls your bot will make
3. Verify permissions and responses

### Test Direct Line

Use the [Bot Framework Emulator](https://github.com/Microsoft/BotFramework-Emulator):
1. Connect using Direct Line secret
2. Send test messages
3. Verify bot responses

## Resources

- [Copilot Studio Authentication](https://docs.microsoft.com/power-virtual-agents/advanced-end-user-authentication)
- [Azure AD App Registration](https://docs.microsoft.com/azure/active-directory/develop/quickstart-register-app)
- [Microsoft Graph API](https://docs.microsoft.com/graph/overview)
- [Bot Framework Direct Line](https://docs.microsoft.com/azure/bot-service/rest-api/bot-framework-rest-direct-line-3-0-concepts)
- [MSAL.js Documentation](https://docs.microsoft.com/azure/active-directory/develop/msal-overview)

## Next Steps

### For Approach 1 (No Authentication):
1. ✅ Configure Direct Line channel in Copilot Studio
2. ✅ Set authentication to "No authentication"
3. ✅ Configure APIM policies to pass user identity (see [APIM-SETUP.md](./APIM-SETUP.md))
4. ✅ Create global variables in On Conversation Start topic to capture Activity.From.Name
5. ✅ Test user identity flow with one of the demo applications
6. ✅ Implement user personalization using global variables
7. ✅ Monitor user sessions in Analytics

### For Approach 2 (Manual Authentication with SSO):
1. ✅ Configure Direct Line channel in Copilot Studio
2. ✅ Enable manual authentication with Azure Entra ID (federated credentials or client secrets)
3. ✅ Configure Azure AD app registration with redirect URI and permissions
4. ✅ Configure APIM policies to pass user identity and access token (see [APIM-SETUP.md](./APIM-SETUP.md))
5. ✅ Add authentication nodes to your bot topics
6. ✅ Test SSO flow with one of the demo applications (verify no second login prompt)
7. ✅ Implement user personalization using User.DisplayName variables
8. ✅ Add Microsoft Graph API calls if needed using User.AccessToken
9. ✅ Monitor authentication analytics

### For SharePoint/Knowledge Source Access (Approach 2 Only):
1. ✅ Update Copilot Studio authentication scopes to include `Sites.Read.All` and `Files.Read.All`
2. ✅ Add Microsoft Graph API permissions in Azure Portal (`Sites.Read.All`, `Files.Read.All`)
3. ✅ Grant admin consent for Microsoft Graph permissions
4. ✅ Configure On-Behalf-Of (OBO) flow - Add Microsoft Graph (`00000003-0000-0000-c000-000000000000`) as authorized client application
5. ✅ Test SharePoint access - login button will appear first time only, then cached
6. ✅ **Web apps (Angular/React/MVC)**: Can include Graph scopes for seamless SharePoint access
7. ✅ **Desktop apps (WPF/Console)**: Keep scopes simple (`api://your-client-id/access_as_user` only) - authentication limitations
8. ✅ Verify consent is cached for subsequent sessions

---

**Related Documentation**:
- [APIM Setup Guide](./APIM-SETUP.md) - Configure Azure API Management
- [Main README](./README.md) - Repository overview and application setup
