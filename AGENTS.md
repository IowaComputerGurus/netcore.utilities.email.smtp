# AGENTS.md

Guidance for AI coding agents working **in this repository** and in applications that **use** `ICG.NetCore.Utilities.Email.Smtp`.

## Using this provider in an application (no secrets needed)

- Never ask for, or commit, an SMTP secret to make email work locally or in tests.
- Register as usual: `services.UseIcgNetCoreUtilitiesEmailSmtp(configuration);`
- Outside Production, leave `SmtpServiceOptions:Server` unset: every email is **captured** to `.email-outbox/` instead of being sent, and a warning is logged. Or set the mode explicitly:
  ```json
  { "EmailDeliveryOptions": { "Mode": "Capture" } }
  ```
- Captured files: `*.json` (metadata), `*.html` (rendered body) and `*.eml` (the full MIME message). The newest files have the largest timestamp prefix.
- To verify an email was sent, use one of these from [ICG.NetCore.Utilities.Email](https://github.com/IowaComputerGurus/netcore.utilities.email#ai-agents-mcp-server-icg-email-outbox):
  - **MCP server** `icg-email-outbox` (`dnx ICG.NetCore.Utilities.Email.OutboxMcp --yes`): `clear_outbox`, trigger the feature, then `list_emails` / `get_email latest`.
  - **HTTP** (when the app calls `app.MapIcgEmailOutbox()` from `ICG.NetCore.Utilities.Email.AspNetCore`): `GET /_dev/emails/api/emails`.
  - **Tests**: `services.UseIcgEmailCapture()` + `outbox.ShouldHaveSentAsync(...)` from `ICG.NetCore.Utilities.Email.Testing`.
- Never set `EmailDeliveryOptions:AllowNonLiveModeInProduction` to make something work. Any non-`Live` mode in Production is meant to fail at startup.
- Authentication only happens when `SenderUsername` is set, so a local SMTP catcher (Mailpit, smtp4dev) works in `Live` mode with just `Server`/`Port`.

## Working on this repository

- Solution: `src/NetCore.Utilities.Email.Smtp.sln`. Run commands from `src/`.
- Build: `dotnet build NetCore.Utilities.Email.Smtp.sln`. Test: `dotnet test NetCore.Utilities.Email.Smtp.sln`. Tests need no SMTP credentials.
- Package versions are managed centrally in `Directory.Packages.props` (repository root). Add `<PackageReference Include="..." />` without a version, and add the version there.
- Projects:
  - `NetCore.Utilities.Email.Smtp` – the provider. `DeliveryModeMimeKitService` wraps the low-level sender and asks `IEmailDeliveryModeResolver` (core package) whether to send, capture or redirect. `MimeMessageCaptureConverter` turns the native message into a `CapturedEmail`.
  - `NetCore.Utilities.Email.Smtp.Tests` – xUnit tests
- Delivery modes, the outbox and production safety rules live in the core repository, [netcore.utilities.email](https://github.com/IowaComputerGurus/netcore.utilities.email). Change behavior there, not here.
- Pull request descriptions start with `* fixes #<issue>` for each issue resolved.
