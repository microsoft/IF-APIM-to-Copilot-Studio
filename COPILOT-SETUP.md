# Copilot Studio Setup for APIM with SSO

This guide provides complete instructions for configuring Microsoft Copilot Studio to receive authenticated requests from Azure API Management (APIM) and handle Single Sign-On (SSO) tokens.

## Overview

When using APIM as a gateway, your Copilot Studio bot receives user requests that include:
- **User Identity**: Extracted from JWT tokens by APIM
- **SSO Tokens**: OAuth access tokens passed through for authentication
- **User Context**: User ID, name, email, and other claims

This guide covers how to configure Copilot Studio to accept and utilize this authenticated information.

## Prerequisites

- A Copilot Studio bot (created at [copilotstudio.microsoft.com](https://copilotstudio.microsoft.com))
- An Azure Entra ID app registration (same one used by your applications)
- Admin access to both Copilot Studio and Azure Portal

## Step 1: Enable Direct Line Channel

### 1.1 Configure Direct Line

1. Go to [Copilot Studio](https://copilotstudio.microsoft.com)
2. Open your bot
3. Navigate to **Settings** > **Channels**
4. Find **Direct Line** and click **Edit** (or **Turn on** if not enabled)
5. Configure the channel:
   - **Version**: 3.0 (default)
   - **Sites**: Add a new site or use the default
6. Click **Show** next to **Secret keys**
7. **Copy one of the secret keys** - you'll need this for APIM configuration
8. Click **Done**

### 1.2 Important Notes

- The Direct Line secret will be stored in APIM Named Values (see [APIM-SETUP.md](./APIM-SETUP.md))
- Never expose this secret to client applications
- Rotate secrets regularly for security
- You can have up to 2 active secrets to allow for rotation without downtime

## Step 2: Configure Authentication in Copilot Studio

To enable SSO and accept authenticated tokens from APIM, you need to configure authentication in your Copilot Studio bot.

### 2.1 Enable Manual Authentication

1. In your Copilot Studio bot, go to **Settings** > **Security** > **Authentication**
2. Select **Authenticate manually (with Microsoft Entra ID)**
3. Click **Add authentication**

### 2.2 Configure Azure AD Authentication

Configure the authentication settings:

#### Service Provider
- **Service provider**: Select **Azure Active Directory V2**

#### Azure AD Settings

1. **Client ID**:
   - Enter your Azure AD app registration **Client ID**
   - This is the same Client ID used in your applications

2. **Client Secret**:
   - Go to Azure Portal > Your App Registration > **Certificates & secrets**
   - Create a new **Client secret**
   - Copy the **Value** (not the Secret ID)
   - Paste it into Copilot Studio
   - **Important**: Save this secret securely; you can't view it again

3. **Tenant ID**:
   - Enter your Azure AD **Tenant ID**
   - Found in Azure Portal > Azure Active Directory > Overview

4. **Scopes**:
   - Enter the scopes your bot needs to access on behalf of users
   - Common scopes:
     ```
     openid profile User.Read
     ```
   - Add additional scopes if your bot needs to access other Microsoft Graph APIs:
     ```
     openid profile User.Read Mail.Read Calendars.Read
     ```

#### Token Exchange URL (Optional)
- Leave blank unless you're using token exchange
- For most scenarios with APIM, this is not required

### 2.3 Connection Name

After saving, Copilot Studio will generate a **Connection Name** (e.g., `oauth2-auth-code`).

**Important**: Note this connection name - it must match what's used in your APIM policies and application code.

### 2.4 Test Authentication

1. Click **Test your connection**
2. You'll be prompted to sign in with Azure AD
3. Grant the requested permissions
4. Verify the connection succeeds

## Step 3: Configure Bot to Handle SSO Tokens

### 3.1 Understanding Token Flow

When a user interacts with your bot through APIM:

1. User authenticates with Azure AD in the application
2. Application sends JWT token to APIM
3. APIM validates token and forwards request to Direct Line
4. **APIM injects the user's access token into the activity's `channelData`**
5. Copilot Studio receives the activity with the token
6. Bot can use the token to authenticate the user automatically

### 3.2 Create an Authentication Topic

To handle the SSO token, create a topic in Copilot Studio:

1. In Copilot Studio, go to **Topics**
2. Create a new topic called **"SSO Authentication"**
3. Set the trigger to **System** > **On Conversation Start** (or handle it in your greeting topic)

### 3.3 Use Pre-Built Authentication

Copilot Studio provides built-in authentication handling:

1. In your topic, add an **Authentication** node:
   - Click **+ Add node**
   - Select **Call an action** > **Authenticate**
   - Select your authentication connection

2. Configure the authentication:
   - **Connection**: Select the connection you created (e.g., `oauth2-auth-code`)
   - **Variable**: This will store the authentication result

3. The authentication node will:
   - Check if a valid token is in `channelData.oauthAccessToken`
   - If token exists and is valid, skip the login prompt (SSO!)
   - If no token, prompt the user to log in
   - Store the result in the variable you specified

### 3.4 Skip Manual Login with SSO

To properly handle SSO tokens from APIM, you may need to customize the authentication flow:

**Option A: Using Power Automate Flow**

Create a Power Automate flow to validate the token from channelData:

```
1. Trigger: When a new message is received
2. Parse the channelData to extract oauthAccessToken
3. Validate the token (call Microsoft Graph /me endpoint)
4. If valid, set a topic variable to indicate the user is authenticated
5. If invalid, fall back to standard authentication
```

**Option B: Using System Topics**

1. Edit the **Greeting** or **On Conversation Start** topic
2. Add a condition to check for the token:
   ```
   If Activity.Value.channelData.oauthAccessToken is not blank
   Then: Set IsAuthenticated = true
   Else: Trigger authentication
   ```

### 3.5 Access User Information

Once authenticated, you can access user information:

**From the token**:
- User ID: Available in the authentication result
- User email: Available in the authentication result
- User name: Available in the authentication result

**From channelData** (passed by APIM):
- `Activity.Value.channelData.userPrincipalName` - User's email
- `Activity.Value.channelData.tenantId` - Azure AD tenant ID
- `Activity.From.Id` - User ID (set by APIM from JWT `oid` claim)
- `Activity.From.Name` - User display name (set by APIM from JWT `name` claim)

## Step 4: Configure API Permissions (If Needed)

If your bot needs to access Microsoft Graph APIs on behalf of users:

### 4.1 Add API Permissions

1. Go to Azure Portal > Your App Registration
2. Navigate to **API permissions**
3. Click **+ Add a permission**
4. Select **Microsoft Graph** > **Delegated permissions**
5. Add the permissions your bot needs:
   - `User.Read` - Read user profile
   - `Mail.Read` - Read user's email
   - `Calendars.Read` - Read user's calendar
   - etc.

### 4.2 Grant Admin Consent

1. In the **API permissions** blade
2. Click **Grant admin consent for [Your Organization]**
3. Click **Yes** to confirm

**Note**: Admin consent is required for organization-wide access. Without it, each user will be prompted to consent individually.

## Step 5: Test SSO Flow End-to-End

### 5.1 Testing Checklist

1. **APIM Configuration**:
   - ✅ Direct Line secret stored in APIM Named Values
   - ✅ APIM policies configured to validate JWT
   - ✅ APIM policies inject token into channelData

2. **Copilot Studio Configuration**:
   - ✅ Direct Line channel enabled
   - ✅ Authentication configured with Azure AD
   - ✅ Connection name matches APIM/app configuration
   - ✅ Authentication topic created

3. **Application Configuration**:
   - ✅ App requests correct scopes
   - ✅ App sends token to APIM
   - ✅ App includes token in channelData

### 5.2 Test the Flow

1. **Start your application** (any of the 5 demos)
2. **Authenticate with Azure AD** - you'll see the login prompt
3. **Start chatting** with the bot
4. **Verify SSO**:
   - You should NOT see a second login prompt from the bot
   - The bot should recognize you immediately
   - Check bot responses for personalization (if implemented)

### 5.3 Verify in Copilot Studio

1. Go to Copilot Studio > **Analytics** > **Sessions**
2. Find your conversation
3. Click to view details
4. Verify:
   - User ID is correctly identified
   - Authentication status shows as authenticated
   - No authentication prompts were shown (SSO worked!)

## Step 6: Implement User Personalization

Now that you have SSO working, you can personalize the bot experience:

### 6.1 Use User Information in Topics

In your topics, you can reference user information:

```
- Welcome back, {User.Name}!
- Your email is {User.Email}
- You're signed in from tenant {Activity.Value.channelData.tenantId}
```

### 6.2 Call Microsoft Graph APIs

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

### 6.3 Example: Get User Profile

**Power Automate Flow**:
```
1. Trigger: When a Copilot Studio topic calls this flow
2. HTTP Request:
   - Method: GET
   - URI: https://graph.microsoft.com/v1.0/me
   - Headers:
     - Authorization: Bearer {token}
3. Parse JSON from the response
4. Return to Copilot Studio:
   - DisplayName
   - JobTitle
   - Department
```

**In Copilot Studio Topic**:
```
1. Call Power Automate flow
2. Store result in variable
3. Display: "Hello {DisplayName}, I see you're a {JobTitle} in {Department}"
```

## Step 7: Handle Token Expiration

### 7.1 Token Lifetime

Azure AD access tokens typically expire after 60-90 minutes. Your bot should handle this:

**Option A: Automatic Refresh** (Recommended)
- Applications refresh tokens automatically using MSAL
- New token is sent with each message
- No action needed in Copilot Studio

**Option B: Re-authentication Prompt**
- If token is expired and refresh fails
- Bot should detect this (Graph API call returns 401)
- Prompt user to re-authenticate

### 7.2 Implementing Token Validation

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

## Step 8: Security Best Practices

### 8.1 Token Handling

- ✅ **DO** validate tokens on the backend (APIM does this)
- ✅ **DO** use HTTPS for all communications
- ✅ **DO** log authentication events for auditing
- ❌ **DON'T** log or display actual tokens
- ❌ **DON'T** store tokens longer than necessary
- ❌ **DON'T** send tokens to third-party services

### 8.2 User Consent

- Clearly communicate what data the bot accesses
- Only request necessary permissions (principle of least privilege)
- Provide a privacy policy link
- Allow users to revoke consent

### 8.3 Monitoring

Monitor authentication in Copilot Studio:

1. Go to **Analytics** > **Sessions**
2. Filter by authentication status
3. Check for:
   - Failed authentication attempts
   - Unusual access patterns
   - Token validation failures

## Troubleshooting

### Issue: Bot prompts for login despite SSO

**Possible Causes**:
- Token not being passed in channelData
- Connection name mismatch
- Token expired or invalid
- Authentication not configured in bot

**Solutions**:
1. Check APIM policy - verify token is injected into channelData
2. Verify connection name matches in APIM, app code, and Copilot Studio
3. Check token expiration in APIM logs
4. Ensure authentication is enabled in Copilot Studio

### Issue: Graph API calls fail with 401

**Possible Causes**:
- Token expired
- Insufficient scopes/permissions
- Token not valid for Microsoft Graph

**Solutions**:
1. Check token expiration time
2. Verify scopes include `User.Read` or required permissions
3. Check that admin consent was granted
4. Validate token using jwt.ms

### Issue: User information not available

**Possible Causes**:
- APIM not extracting claims correctly
- User info not in JWT token
- Copilot Studio not receiving channelData

**Solutions**:
1. Check APIM policy extracts user-id, user-email from JWT
2. Verify Azure AD token includes name, email claims
3. Test Direct Line connection directly to verify channelData

### Issue: Different users see each other's data

**Possible Causes**:
- User ID not being passed correctly
- Bot not using user context
- Caching issues

**Solutions**:
1. Verify APIM sets from.id from JWT oid claim
2. Ensure bot uses Activity.From.Id for user identification
3. Clear any user-specific caches
4. Check that conversation IDs are unique per user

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

1. ✅ Configure Direct Line channel in Copilot Studio
2. ✅ Enable authentication with Azure AD V2
3. ✅ Note the connection name for use in APIM/apps
4. ✅ Create authentication topics in your bot
5. ✅ Test SSO flow with one of the demo applications
6. ✅ Implement user personalization
7. ✅ Add Microsoft Graph API calls if needed
8. ✅ Monitor authentication analytics

---

**Related Documentation**:
- [APIM Setup Guide](./APIM-SETUP.md) - Configure Azure API Management
- [Main README](./README.md) - Repository overview and application setup
