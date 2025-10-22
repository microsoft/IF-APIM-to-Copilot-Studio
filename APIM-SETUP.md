# Azure API Management (APIM) Setup Guide

This document provides complete instructions for setting up Azure API Management as a secure gateway between your applications and Copilot Studio.

## Architecture Overview

```
┌─────────────┐        ┌──────────┐        ┌─────────────┐        ┌────────────────┐
│  Web/Desktop│        │  Entra   │        │    APIM     │        │ Copilot Studio │
│     App     │───────▶│   ID     │───────▶│   Gateway   │───────▶│  (Direct Line) │
│             │  Auth  │          │  JWT   │             │ Secret │                │
└─────────────┘        └──────────┘        └─────────────┘        └────────────────┘
```

**Old (Traditional) Flow**: `App → Direct Line (with secret) → Copilot Studio`

**New (Enhanced) Flow**: `App → Entra ID (get JWT) → APIM (validate JWT) → Direct Line → Copilot Studio`

## Benefits of Using APIM

1. **Security**
   - Direct Line secret never exposed to client applications
   - Centralized JWT token validation
   - User-based rate limiting and throttling
   - IP filtering and access control

2. **Monitoring & Analytics**
   - Track all bot interactions
   - Monitor API usage patterns
   - Set up alerts for failures or high latency
   - Integration with Application Insights

3. **Management**
   - Centralized policy management
   - Request/response transformation
   - Caching capabilities
   - API versioning support

## Prerequisites

- An Azure subscription
- A Copilot Studio bot with Direct Line channel enabled
- An Azure Entra ID app registration
- Owner or Contributor access to create APIM resources

## Step 1: Create APIM Instance

### 1.1 Create APIM Resource

1. Go to [Azure Portal](https://portal.azure.com)
2. Click **Create a resource** > **Integration** > **API Management**
3. Configure the instance:
   - **Subscription**: Your subscription
   - **Resource group**: Create new or select existing
   - **Region**: Choose region closest to your users
   - **Resource name**: `your-apim-name` (must be globally unique)
   - **Organization name**: Your organization
   - **Administrator email**: Your email
   - **Pricing tier**:
     - **Developer**: For testing/development ($50/month)
     - **Standard**: For production ($700/month)
     - **Premium**: For enterprise ($3500/month, includes VNet support)

4. Click **Review + create** then **Create**

**Note**: APIM deployment can take 30-45 minutes.

### 1.2 Note Your APIM Endpoint

Once deployed, note your APIM gateway URL:
```
https://your-apim-name.azure-api.net
```

## Step 2: Configure Direct Line Secret in APIM

### 2.1 Store Direct Line Secret as Named Value

1. In your APIM instance, go to **APIs** > **Named values**
2. Click **+ Add**
3. Configure:
   - **Display name**: `direct-line-secret`
   - **Name**: `direct-line-secret`
   - **Type**: Secret
   - **Value**: Your Direct Line secret from Copilot Studio
   - **Secret**: Check this box
4. Click **Save**

### 2.2 Get Your Direct Line Secret

If you don't have it:
1. Go to [Copilot Studio](https://copilotstudio.microsoft.com)
2. Open your bot
3. Navigate to **Settings** > **Security** > **Web channel security**
4. Find **Require secured access** and **Turn on** if not enabled)
   - If you enable secured access, a modal will confirm your choice.
5. **Copy one of the secret keys** - you'll need this for APIM configuration

**📘 For complete Copilot Studio configuration including SSO setup, see [COPILOT-SETUP.md](./COPILOT-SETUP.md)**

## Step 3: Create API in APIM

### 3.1 Create the API

1. In APIM, go to **APIs** > **+ Add API**
2. Select **HTTP** (manual API)
3. Configure:
   - **Display name**: `Copilot Studio Bot`
   - **Name**: `copilot-studio-bot`
   - **Web service URL**: `https://directline.botframework.com`
   - **API URL suffix**: `bot`
   - **Products**: Select `Unlimited` (or create a new product)

4. Click **Create**

### 3.2 Add API Operations

Add the following operations to your API:

#### Operation 1: Start Conversation
- **Display name**: `Start Conversation`
- **Name**: `start-conversation`
- **URL**: `POST /v3/directline/conversations`

#### Operation 2: Send Activity
- **Display name**: `Send Activity`
- **Name**: `send-activity`
- **URL**: `POST /v3/directline/conversations/{conversationId}/activities`
- **Template parameters**:
  - Name: `conversationId`, Type: `string`, Required: `true`

#### Operation 3: Get Activities
- **Display name**: `Get Activities`
- **Name**: `get-activities`
- **URL**: `GET /v3/directline/conversations/{conversationId}/activities`
- **Template parameters**:
  - Name: `conversationId`, Type: `string`, Required: `true`
- **Query parameters**:
  - Name: `watermark`, Type: `string`, Required: `false`

#### Operation 4: Refresh Token (Optional)
- **Display name**: `Refresh Token`
- **Name**: `refresh-token`
- **URL**: `POST /v3/directline/tokens/refresh`

## Step 4: Configure APIM Policies

### 4.1 All Operations Policy

Go to **All operations** policy editor and add this inbound policy:

```xml
<policies>
    <inbound>
        <base />

        <!-- CORS Configuration for Browser-Based Apps -->
        <cors allow-credentials="true">
            <allowed-origins>
                <origin>http://localhost:4200</origin> <!-- Angular -->
                <origin>http://localhost:5173</origin> <!-- React/Vite -->
                <origin>https://localhost:7000</origin> <!-- MVC HTTPS -->
                <origin>http://localhost:5000</origin> <!-- MVC HTTP -->
                <origin>https://wpf-app.local</origin> <!-- WPF App -->
                <!-- Add your production domains here -->
            </allowed-origins>
            <allowed-methods>
                <method>GET</method>
                <method>POST</method>
                <method>PUT</method>
                <method>DELETE</method>
                <method>OPTIONS</method>
            </allowed-methods>
            <allowed-headers>
                <header>*</header>
            </allowed-headers>
            <expose-headers>
                <header>*</header>
            </expose-headers>
        </cors>

        <!-- Validate Entra ID JWT Token -->
        <validate-jwt
            header-name="Authorization"
            failed-validation-httpcode="401"
            failed-validation-error-message="Unauthorized. Invalid or expired token."
            require-expiration-time="true"
            require-signed-tokens="true"
            output-token-variable-name="validated-jwt">

            <!-- Entra ID OpenID configuration -->
            <openid-config url="https://login.microsoftonline.com/YOUR_TENANT_ID/v2.0/.well-known/openid-configuration" />

            <!-- Validate audience (your app's client ID or API URI) -->
            <audiences>
                <audience>api://YOUR_CLIENT_ID</audience>
                <audience>YOUR_CLIENT_ID</audience>
            </audiences>

            <!-- Validate issuer -->
            <issuers>
                <issuer>https://login.microsoftonline.com/YOUR_TENANT_ID/v2.0</issuer>
                <issuer>https://sts.windows.net/YOUR_TENANT_ID/</issuer>
            </issuers>

            <!-- Optional: Require specific claims/scopes -->
            <!-- Note: Only require access_as_user scope. Web apps may also have Graph scopes -->
            <!-- (Sites.Read.All, Files.Read.All) but desktop apps won't. This validates both. -->
            <required-claims>
                <claim name="scp" match="any">
                    <value>access_as_user</value>
                </claim>
            </required-claims>
        </validate-jwt>

        <!-- Extract user information from JWT -->
        <set-variable name="user-id" value="@{
            var jwt = (Jwt)context.Variables["validated-jwt"];
            return jwt.Claims.GetValueOrDefault("oid", "unknown");
        }" />

        <set-variable name="user-email" value="@{
            var jwt = (Jwt)context.Variables["validated-jwt"];
            return jwt.Claims.GetValueOrDefault("preferred_username", "unknown");
        }" />

        <set-variable name="user-name" value="@{
            var jwt = (Jwt)context.Variables["validated-jwt"];
            return jwt.Claims.GetValueOrDefault("name", "User");
        }" />

        <!-- User-specific rate limiting (100 requests per minute per user) -->
        <rate-limit-by-key
            calls="100"
            renewal-period="60"
            counter-key="@((string)context.Variables["user-id"])" />

        <!-- Global throttling (10000 requests per hour) -->
        <quota-by-key
            calls="10000"
            renewal-period="3600"
            counter-key="@((string)context.Variables["user-id"])" />

        <!-- Replace user's token with Direct Line secret for backend -->
        <set-header name="Authorization" exists-action="override">
            <value>@("Bearer " + "{{direct-line-secret}}")</value>
        </set-header>

        <!-- Add user context headers for logging -->
        <set-header name="X-User-Id" exists-action="override">
            <value>@((string)context.Variables["user-id"])</value>
        </set-header>

        <set-header name="X-User-Email" exists-action="override">
            <value>@((string)context.Variables["user-email"])</value>
        </set-header>

    </inbound>

    <backend>
        <base />
    </backend>

    <outbound>
        <base />

        <!-- Remove sensitive headers from response -->
        <set-header name="X-Powered-By" exists-action="delete" />
        <set-header name="Server" exists-action="delete" />

        <!-- Add user info to response headers (optional) -->
        <set-header name="X-Authenticated-User" exists-action="override">
            <value>@((string)context.Variables["user-email"])</value>
        </set-header>
    </outbound>

    <on-error>
        <base />

        <!-- Custom error response with CORS headers -->
        <return-response>
            <set-status code="@(context.Response.StatusCode)" reason="@(context.Response.StatusReason)" />

            <!-- CRITICAL: Add CORS headers to error responses for browser-based apps -->
            <set-header name="Access-Control-Allow-Origin" exists-action="override">
                <value>@{
                    var origin = context.Request.Headers.GetValueOrDefault("Origin", "");
                    var allowedOrigins = new[] {
                        "http://localhost:4200",
                        "http://localhost:5173",
                        "https://localhost:7000",
                        "http://localhost:5000",
                        "https://wpf-app.local"
                    };
                    return allowedOrigins.Contains(origin) ? origin : allowedOrigins[0];
                }</value>
            </set-header>
            <set-header name="Access-Control-Allow-Credentials" exists-action="override">
                <value>true</value>
            </set-header>
            <set-header name="Access-Control-Expose-Headers" exists-action="override">
                <value>*</value>
            </set-header>

            <set-header name="Content-Type" exists-action="override">
                <value>application/json</value>
            </set-header>
            <set-body>@{
                return new JObject(
                    new JProperty("error", new JObject(
                        new JProperty("code", context.Response.StatusCode),
                        new JProperty("message", context.LastError?.Message ?? "An error occurred")
                    ))
                ).ToString();
            }</set-body>
        </return-response>
    </on-error>
</policies>
```

**Important**: Replace `YOUR_TENANT_ID` and `YOUR_CLIENT_ID` with your actual values.

### 4.2 Start Conversation Operation Policy (Set Default User)

For the "Start Conversation" operation, add this inbound policy to set the default user for the conversation.

**This policy ensures user identity is established from the very start of the conversation.**

```xml
<policies>
    <inbound>
        <base />

        <!-- Set default user for the conversation -->
        <set-body>@{
            var jwt = (Jwt)context.Variables["validated-jwt"];

            // Create request body with user identity
            var body = new JObject();
            body["user"] = new JObject();
            body["user"]["id"] = jwt.Claims.GetValueOrDefault("oid", "unknown");
            body["user"]["name"] = jwt.Claims.GetValueOrDefault("name", "User");

            return body.ToString();
        }</set-body>
    </inbound>

    <outbound>
        <base />

        <!-- CRITICAL FOR BROWSER APPS: Remove Direct Line token from response -->
        <!-- This forces WebChat to continue using Azure AD JWT for all requests -->
        <set-body>@{
            var body = context.Response.Body.As<JObject>(preserveContent: true);

            if (body != null && body["token"] != null) {
                // Remove the Direct Line token so browser apps keep using Azure AD JWT
                body.Remove("token");
            }

            return body.ToString();
        }</set-body>
    </outbound>
</policies>
```

**What this policy does**:

**Inbound (Request)**:
- Creates a request body with a `user` object containing:
  - `id`: User's Azure AD object ID (from `oid` claim)
  - `name`: User's display name (from `name` claim)
- Sets this as the default user for the entire Direct Line conversation
- This ensures Copilot Studio knows the user identity from the very beginning

**Outbound (Response)**:
- **Removes the Direct Line token from the response** before sending to browser apps
- This is CRITICAL for WebChat integration - without this, WebChat will switch from using your Azure AD JWT to using the Direct Line token
- Ensures all subsequent requests (activities, etc.) continue using Azure AD JWT authentication
- Does NOT affect the conversationId or other response data

**Why remove the token?**
- Browser apps like Angular/React use Azure AD JWTs for authentication through APIM
- If WebChat sees a Direct Line token in the response, it automatically switches to using that token
- The Direct Line token has issuer `https://directline.botframework.com/` which fails APIM's JWT validation
- By removing it, WebChat keeps using the Azure AD JWT for all requests

**Note**: This policy sets the default user at the conversation level. The Send Activity policy (below) reinforces this identity on each message.

### 4.3 Send Activity Operation Policy (Required for User Identity)

For the "Send Activity" operation, add this inbound policy to pass user identity to Copilot Studio.

**This policy is REQUIRED** for Copilot Studio to recognize the authenticated user.

```xml
<policies>
    <inbound>
        <base />

        <!-- Store the user's access token (for Approach 2 - SSO with authentication) -->
        <set-variable name="user-token" value="@{
            var authHeader = context.Request.Headers.GetValueOrDefault("Authorization", "");
            return authHeader.Replace("Bearer ", "");
        }" />

        <!-- CRITICAL: Inject user identity into activity for Copilot Studio -->
        <set-body>@{
            var body = context.Request.Body.As<JObject>(preserveContent: true);
            var jwt = (Jwt)context.Variables["validated-jwt"];

            if (body != null) {
                // REQUIRED: Set user identity in from.id and from.name
                // This is how Copilot Studio identifies the user
                if (body["from"] == null) {
                    body["from"] = new JObject();
                }
                body["from"]["id"] = jwt.Claims.GetValueOrDefault("oid", "unknown");
                body["from"]["name"] = jwt.Claims.GetValueOrDefault("name", "User");

                // REQUIRED: Pass additional user context via channelData
                if (body["channelData"] == null) {
                    body["channelData"] = new JObject();
                }

                body["channelData"]["userPrincipalName"] = jwt.Claims.GetValueOrDefault("preferred_username", "");
                body["channelData"]["tenantId"] = jwt.Claims.GetValueOrDefault("tid", "");

                // OPTIONAL: Add OAuth token for SSO (only if using Approach 2 - Manual Authentication)
                // If using Approach 1 (No Authentication), you can comment out or remove this line
                // The token enables SSO and prevents login prompts in Copilot Studio
                body["channelData"]["oauthAccessToken"] = (string)context.Variables["user-token"];
            }

            return body.ToString();
        }</set-body>
    </inbound>
</policies>
```

**What this policy does**:

1. **Extracts user identity from validated JWT**: Gets `oid` (user ID), `name` (display name), `preferred_username` (email)
2. **Sets `from.id` and `from.name`**: Required for Copilot Studio to identify the user
   - Accessible in bot as `Activity.From.Id` and `Activity.From.Name`
3. **Passes user context in `channelData`**: Additional user information
   - Accessible in bot as `Activity.Value.channelData.userPrincipalName` and `Activity.Value.channelData.tenantId`
4. **Passes access token (optional)**: For SSO with manual authentication
   - Only needed if you configure authentication in Copilot Studio (Approach 2)
   - Enables SSO to prevent login prompts

**Configuration for different Copilot Studio authentication approaches**:

- **Approach 1 (No Authentication)**: Use the policy as-is, or comment out the `oauthAccessToken` line
- **Approach 2 (Manual Authentication)**: Use the policy as-is with the `oauthAccessToken` line included

## Step 5: Configure Entra ID App Registration

### 5.1 Expose an API

1. Go to [Azure Portal](https://portal.azure.com) > **Entra ID** > **App registrations**
2. Select your app registration
3. Go to **Expose an API**
4. Click **+ Add a scope**
5. If no Application ID URI is set, click **Set** and accept the default `api://YOUR_CLIENT_ID`
6. Create scope:
   - **Scope name**: `access_as_user`
   - **Who can consent**: Admins and users
   - **Admin consent display name**: `Access bot as user`
   - **Admin consent description**: `Allows the app to access the bot on behalf of the signed-in user`
   - **User consent display name**: `Chat with bot`
   - **User consent description**: `Allows you to chat with the bot`
   - **State**: Enabled
7. Click **Add scope**

### 5.2 Update Application Redirect URIs

Ensure redirect URIs are configured. It's best to only configure a single platform at a time as Azure may have conflicts with simultaneously platforms.

**For SPAs (Angular, React)**:
- Platform: Single-page application
- URIs:
  - `http://localhost:4200` (Angular)
  - `http://localhost:5173` (React)

**For Web (MVC)**:
- Platform: Web
- URIs:
  - `https://localhost:7000/signin-oidc`
  - `http://localhost:5000/signin-oidc`

**For Desktop (WPF, Console)**:
- Platform: Mobile and desktop applications
- URI: `http://localhost`

### 5.3 Additional Settings

#### 5.3.1 Enable Public Client Flows (for Web (MVC) App ONLY)

1. Under the app registration, go to **Authentication**
2. Scroll down to **Implicit grant and hybrid flows**
3. **Check** both boxes
   - Access tokens (used for implicit flows)
   - ID tokens (used for implicit and hybrid flows)
4. Click **Save**

#### 5.3.2 Enable Public Client Flows (for Console & WPF Apps ONLY)

1. Under the app registration, go to **Authentication**
2. Scroll down to **Advanced settings** > **Allow public client flows**
3. Set **Enable the following mobile and desktop flows** to **Yes**
4. Click **Save**

### 5.4 Grant Microsoft Graph API Permissions for SharePoint Access

**Required for SharePoint knowledge sources in Copilot Studio** when using Manual Authentication (Approach 2).

If your bot uses SharePoint sites or OneDrive files as knowledge sources, you need to add Microsoft Graph permissions:

1. Go to **API permissions**
2. Click **+ Add a permission**
3. Select **Microsoft Graph** > **Delegated permissions**
4. Search for and add these permissions:
   - ✅ `User.Read` - Read user profile (should already exist)
   - ✅ `Sites.Read.All` - Read items in all site collections
   - ✅ `Files.Read.All` - Read all files user can access

   Optional (if you need write access):
   - `Sites.ReadWrite.All` - Read and write items in all site collections
   - `Files.ReadWrite.All` - Have full access to all files user can access

5. Click **Add permissions**
6. Click **Grant admin consent for [Your Organization]**
7. Verify all permissions show **"Granted for [Org]"** in the Status column

**Additional Permissions** (as needed):
- If your bot needs to call other Microsoft Graph APIs on behalf of users, add those permissions here
- Examples: `Mail.Read`, `Calendars.Read`, `Contacts.Read`, etc.
- Always request the minimum permissions needed (principle of least privilege)

### 5.5 Grant Default API Permissions

Configure permissions from all users.  
(NOTE: An administrator may be required to do this.)

1. Go to **API permissions**
2. Click **+ Add a permission**
3. Select the **APIs my organization uses** tab
4. Enter the Client Id of the current App Registration and select it
5. Under **Permissions**, select **access_as_user**
6. Click **Add permission**
7. Click **Grant admin content**
8. Now, in the **API / Permissions** list, click on **access_as_user**
9. Copy the URL (first box) (e.g., `api://your_client_id/access_as_user`)
10. Open a shell/cmd prompt (must have Azure CLI installed), enter the following:

    ```bash
    az login --use-device-code --tenant "your_tenant_id" --scope "api://your_client_id/access_as_user"
    ```

    This will open a prompt for you to authenticate along with a dialog box asking to grant permissions to the API. Grant consent, and make sure you check the box to grant consent for your entire organization.

### 5.6 Configure On-Behalf-Of (OBO) Token Exchange for SharePoint

**Critical for SharePoint knowledge sources** - This enables Copilot Studio to exchange your app's token for a Microsoft Graph token.

**Why This Is Needed**:
- Your applications get tokens with audience `api://your-client-id/access_as_user`
- Copilot Studio needs tokens with audience `https://graph.microsoft.com` to access SharePoint
- OBO flow allows automatic token exchange without additional user prompts

**Configuration Steps**:

1. In your App Registration, go to **Expose an API**
2. Scroll down to **Authorized client applications**
3. Click **+ Add a client application**
4. **Client ID**: Enter `00000003-0000-0000-c000-000000000000`
   - This is Microsoft Graph's application ID
5. Under **Authorized scopes**, check:
   - ✅ `api://your-client-id/access_as_user`
6. Click **Add application**

**Verification**:
- Microsoft Graph should now appear in the "Authorized client applications" list
- The `access_as_user` scope should be checked

**What This Enables**:
- Copilot Studio can exchange your app token for a Graph token automatically
- Users see a login button in Copilot Studio the first time they access SharePoint
- After first consent, SharePoint access is seamless (consent is cached)
- No additional authentication prompts in subsequent sessions

**For complete Copilot Studio configuration including federated authentication setup, see [COPILOT-SETUP.md](./COPILOT-SETUP.md) Step 6.**

## Step 6: Test Your APIM Configuration

### 6.1 Test with Postman or curl

```bash
# 1. Get an access token
# Use your app to authenticate and get a token, or use Azure CLI:
az login
TOKEN=$(az account get-access-token --resource api://YOUR_CLIENT_ID --query accessToken -o tsv)

# 2. Start a conversation
curl -X POST \
  https://your-apim-name.azure-api.net/bot/v3/directline/conversations \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json"

# 3. Send a message (replace {conversationId} with the ID from step 2)
curl -X POST \
  https://your-apim-name.azure-api.net/bot/v3/directline/conversations/{conversationId}/activities \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "type": "message",
    "text": "Hello bot!"
  }'

# 4. Get responses
curl -X GET \
  "https://your-apim-name.azure-api.net/bot/v3/directline/conversations/{conversationId}/activities" \
  -H "Authorization: Bearer $TOKEN"
```

### 6.2 Test with Your Applications

1. Update each app's configuration with your APIM endpoint
2. Run the application
3. Authenticate with Entra ID
4. Try sending messages to the bot
5. Check APIM analytics to see the requests

## Step 7: Monitor and Optimize

### 7.1 Enable Application Insights

1. In APIM, go to **Application Insights**
2. Click **+ Add**
3. Create new or select existing Application Insights
4. Enable for all APIs
5. Set sampling to 100% for testing, lower for production

### 7.2 View Analytics

- **APIM Analytics**: Go to **Analytics** in APIM portal
- **Application Insights**: View detailed telemetry in Application Insights
- **Metrics**: Monitor request rates, latency, errors in **Metrics** blade

### 7.3 Set Up Alerts

1. Go to **Alerts** in APIM
2. Create alert rules for:
   - High error rate (>5% failures)
   - High latency (>2 seconds)
   - Rate limit exceeded
   - Quota exceeded

## Advanced Configuration

### Group-Based Access Control

Restrict access based on Entra ID group membership:

```xml
<validate-jwt header-name="Authorization">
    <!-- ... existing config ... -->
    <required-claims>
        <claim name="groups" match="any">
            <value>GROUP_ID_1</value> <!-- Replace with actual group IDs -->
            <value>GROUP_ID_2</value>
        </claim>
    </required-claims>
</validate-jwt>
```

### Role-Based Rate Limiting

Different limits for different users:

```xml
<choose>
    <when condition="@{
        var jwt = (Jwt)context.Variables["validated-jwt"];
        var roles = jwt.Claims.GetValueOrDefault("roles", "");
        return roles.Contains("PremiumUser");
    }">
        <!-- Premium users get higher limits -->
        <rate-limit-by-key calls="500" renewal-period="60"
                          counter-key="@((string)context.Variables["user-id"])" />
    </when>
    <otherwise>
        <!-- Standard users -->
        <rate-limit-by-key calls="100" renewal-period="60"
                          counter-key="@((string)context.Variables["user-id"])" />
    </otherwise>
</choose>
```

### Response Caching

Cache bot responses for frequently asked questions:

```xml
<cache-lookup vary-by-developer="false" vary-by-developer-groups="false">
    <vary-by-query-parameter>watermark</vary-by-query-parameter>
</cache-lookup>

<!-- In outbound policy -->
<cache-store duration="60" />
```

### IP Whitelisting

Restrict access to specific IP addresses:

```xml
<ip-filter action="allow">
    <address>13.66.201.0/24</address>
    <address>13.66.140.128/25</address>
    <address-range from="192.168.1.1" to="192.168.1.100" />
</ip-filter>
```

## Troubleshooting

### Common Issues

**401 Unauthorized**
- Verify JWT token is valid and not expired
- Check that audience and issuer match your Entra ID configuration
- Ensure scopes are correctly configured

**403 Forbidden**
- Check rate limiting/quota policies
- Verify user has required claims or group membership
- Check IP filtering rules

**404 Not Found**
- Verify APIM endpoint URL is correct
- Check that API operations are configured correctly
- Ensure backend URL is `https://directline.botframework.com`

**500 Internal Server Error**
- Check APIM policy syntax
- Review Application Insights for detailed errors
- Verify Direct Line secret is correct

**CORS Errors**
- Add your application origin to CORS policy
- Ensure `OPTIONS` method is allowed
- Check that credentials are allowed

### Debug Tips

1. **Enable APIM Tracing**
   ```
   Add header: Ocp-Apim-Trace: true
   Add header: Ocp-Apim-Subscription-Key: YOUR_SUBSCRIPTION_KEY
   ```

2. **Check Policy Execution**
   - Use `trace()` statements in policies
   - View execution in trace output

3. **Test Backend Directly**
   - Try calling Direct Line API directly with your secret
   - Isolate whether issue is in APIM or Direct Line

## Security Best Practices

1. **Never expose Direct Line secret to clients**
2. **Always use HTTPS in production**
3. **Implement proper rate limiting per user**
4. **Enable Application Insights for monitoring**
5. **Rotate Direct Line secrets regularly**
6. **Use managed identities where possible**
7. **Implement IP filtering for internal apps**
8. **Set up alerts for unusual activity**
9. **Use separate APIM instances for dev/prod**
10. **Regularly review and audit access logs**

## Cost Optimization

- **Developer tier**: ~$50/month, good for testing
- **Standard tier**: ~$700/month, production ready
- Use **caching** to reduce backend calls
- Monitor and optimize rate limits
- Consider **consumption tier** for variable workloads

## Next Steps

1. ✅ Configure APIM with policies from this guide:
   - **Step 4.1**: All Operations policy (JWT validation, rate limiting)
   - **Step 4.2**: Start Conversation policy (set default user) - **CRITICAL**
   - **Step 4.3**: Send Activity policy (pass user identity in each message) - **CRITICAL**
2. ✅ **Choose and configure Copilot Studio authentication approach** - See [COPILOT-SETUP.md](./COPILOT-SETUP.md)
   - Approach 1 (Recommended): No Authentication - user identity passed via `from.id` and `from.name`
   - Approach 2 (Advanced): Manual Authentication - full SSO with token exchange
3. ✅ Update all 5 demo applications with APIM endpoint
4. ✅ Test user identity flow end-to-end
   - Verify user is recognized by bot from the start (bot has user.id and user.name when On Conversation Start fires)
   - Verify bot greets user by name in first interaction
   - Approach 2 only: Verify no second login prompt appears (SSO works!)
5. ✅ Monitor usage in Application Insights
6. ✅ Fine-tune rate limits and quotas based on usage
7. ✅ Set up production APIM instance
8. ✅ Configure custom domains and SSL certificates
9. ✅ Implement CI/CD for APIM policy deployment

## Resources

### Related Guides
- [Copilot Studio Setup Guide](./COPILOT-SETUP.md) - Configure Copilot Studio for SSO
- [Main README](./README.md) - Repository overview and quick start

### Microsoft Documentation
- [APIM Documentation](https://docs.microsoft.com/azure/api-management/)
- [APIM Policy Reference](https://docs.microsoft.com/azure/api-management/api-management-policies)
- [Direct Line API Reference](https://docs.microsoft.com/azure/bot-service/rest-api/bot-framework-rest-direct-line-3-0-concepts)
- [Entra ID Documentation](https://docs.microsoft.com/azure/active-directory/)
- [Bot Framework Documentation](https://docs.microsoft.com/azure/bot-service/)
- [Copilot Studio Documentation](https://docs.microsoft.com/power-virtual-agents/)

