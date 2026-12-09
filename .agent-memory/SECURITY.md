# Security Memory

## Current Model

CorelMate runs locally inside CorelDRAW and communicates only on explicit user action with:
- Windows/Google Fonts public endpoints (when requested in `Fonts` Docker)
- ProPanel Client Fields API (`GET`, optional Bearer key)
- PrintFlow Template Import API (`POST multipart/form-data`, optional Bearer key)
- Decision AI `/v1/systemone` API (`POST application/json`, optional Bearer key)

## Rules & Protections

- Never commit API keys, tokens, credentials, private keys, or secrets.
- API keys persisted locally in `%LOCALAPPDATA%\CorelMate\*_config.txt` are encrypted per-user using Windows DPAPI (`ApiSecretStore` / `ProtectedData` with `DataProtectionScope.CurrentUser`); legacy plaintext `key=` entries are migrated automatically on load.
- Endpoint validation (`PrintFlowEndpointHelper.TryValidateEndpointUrl`) rejects embedded URL credentials (`user:pass@host`), restricts schemes to `http`/`https`, enforces TLS 1.2 (`SecurityProtocolType.Tls12`), and requires `https://` whenever sending an API key to any non-loopback host.
- Error snippets from HTTP responses are whitespace-normalized and truncated (`SanitizeErrorSnippet`), and secrets are never logged or surfaced in error messages.
- Treat CorelDRAW documents and artwork as sensitive user data.
