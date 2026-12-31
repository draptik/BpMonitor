# ADR 0013 — Optional OIDC login

**Date:** 2026-12-31  
**Status:** Accepted  
**Extends:** ADR 0006 (per-member authentication)

## Context

The homelab runs Authelia as an OpenID Connect (OIDC) provider, and other apps already use it for
single sign-on. BpMonitor members still need a separate password. ADR 0006 rejected reverse-proxy
authentication because it makes the app depend on its deployment; that objection doesn't apply to
an OIDC login that is optional and sits next to the existing one.

## Decision

Add an **optional OIDC login** (authorization code flow with PKCE). BpMonitor is the client, any
OIDC provider such as Authelia is the server.

- **The existing login stays unchanged.** Without OIDC configuration the app behaves as before,
  and password login keeps working when the provider is down.
- **Mapping:** an admin enters the provider's username on the member, stored in a new
  `Members.OidcUsername` column (`TEXT NOT NULL DEFAULT ''`, via `addColumnIfMissing`; empty means
  not mapped). At login it's compared with the `preferred_username` claim, ignoring case. The app
  rejects a username that another member already uses.
- **No fallback to the member's name:** an unmapped member can't sign in through OIDC, even if the
  names match.
- **No automatic accounts:** an unknown or inactive user is turned away.
- **No password needed:** a mapped member can sign in through OIDC without having claimed the
  account with a setup code (ADR 0012).
- **Session:** a successful OIDC login issues the same cookie as a password login, with the same
  credential stamp, so deactivation, admin changes and password resets still take effect at once.
  The login is always persistent, for `BpMonitor:RememberMeDays`.
- **Admin rights stay in BpMonitor;** provider groups are ignored.
- **Public URL:** the redirect URI and the link on the login page use the configured
  `BpMonitor:Oidc:PublicUrl`. Behind a proxy the app doesn't reliably know its own address, and the
  login has to start on the host it returns to, or its cookies are missing.
- **Logout is local:** it ends the BpMonitor session, not the one at the provider.

## Alternatives considered

- **Members link themselves by the `sub` claim.** `sub` never changes and is what the OIDC
  specification recommends as the key. It needs a second flow (link and unlink), and every member
  would first have to claim the account with a password. Rejected as too much for a household app.
- **Match by email address.** Members have no email address, and adding one only for this stores
  more personal data. Rejected.
- **Match by member name.** No new column, but renaming a member could hand their readings to
  someone else. Rejected.

## Consequences

- `preferred_username` identifies a member, so **use only a provider where users can't change their
  own username**. Authelia with a user file meets this.
- Blocking a user at the provider doesn't end a running BpMonitor session; deactivate the member in
  BpMonitor as well. Removing the link on a member doesn't end one either.
- Renaming a user at the provider means updating the member.
