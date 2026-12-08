# Twilio credentials — deployment configuration

## Security policy

Do not commit a Twilio Account SID, Auth Token, or any live credentials into source control, including Web.config in this repository. Previous source revisions contained credentials: rotate/revoke the old Twilio Auth Token in the Twilio console and update the deployment environment. Removing a literal from the latest commit does not purge Git history.

## Runtime settings

The shared `Public` helper now reads these settings in the following order: **environment variable**, then `System.Configuration.ConfigurationManager.AppSettings` (deployment-only Web.config), then empty string if unspecified.

| Environment variable | AppSettings alternative | Purpose |
| --- | --- | --- |
| `TWILIO_ACCOUNT_SID` | `TwilioAccountSid` | Account SID |
| `TWILIO_AUTH_TOKEN` | `TwilioAuthToken` | Auth Token |
| `TWILIO_FROM_NUMBER` | `TwilioFromNumber` | Approved sending number |

Use an IIS application-pool scoped environment setting, a secure server-side secret injection mechanism, or a deployment-managed Web.config that is **not committed** to this repository. Use separate test and production credentials. Do not put the values in GitHub Issues, CI logs, patches, screenshots, or this documentation.

Example deployment-only config keys (no real credentials; place actual values only into secure deployment configuration):

```xml
<appSettings>
  <add key="TwilioAccountSid" value="" />
  <add key="TwilioAuthToken" value="" />
  <add key="TwilioFromNumber" value="" />
</appSettings>
```

Do not copy this block over any existing appSettings entries. For environment variables, configure the application-pool process and recycle the pool only during an approved maintenance window. Environment variables take precedence over appSettings.

## Verification before production deployment

1. Confirm the server receives all three values without logging the values themselves.
2. Verify with a safe test account that the existing Twilio integration can send a test message, if messaging is in service.
3. Revoke the previously exposed Auth Token and verify the new token works in each authorized environment.
4. Run the regular AncoTrading UI/DB acceptance tests separately; source commits alone are not runtime acceptance.

Where implemented: `App_Code/Public.cs -> TwilioSetting, accountSid, authToken, fromTwillo`. The original static member names were preserved to reduce downstream changes.
