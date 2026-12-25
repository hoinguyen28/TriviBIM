# A2. Accounts and sign-in

JSON uses camelCase. Ids are GUIDs. Errors use `application/problem+json`. Validation errors are 422 with an `errors` object whose keys are the field names. There is no self-registration.
A web session ends after 12 hours without a request, accurate to one minute. Lengths count UTF-16 units, as .NET does. All time limits follow the server clock (`TimeProvider`).

## First administrator
1. `BimPlatform.API create-admin --username <name>` reads the password as one line from standard input, creates an active administrator and exits with code 0. It brings an empty database to the current schema first. It does not start the web server.
2. It fails with a non-zero exit code and changes nothing when the user name already exists, or the user name or password breaks the rules below. The password is never printed and is not accepted as a command line argument.
3. The server starts without any account and without any password in its settings.

## Account rules
4. User name: 3–64 characters, only letters `a-z A-Z`, digits, `.`, `_`, `-`, `@`. Unique without regard to case. Sign-in ignores case.
5. Password: 10–128 characters, anything allowed including spaces and Unicode, not equal to the user name (ignoring case). It is never trimmed.
6. Display name: 1–100 characters after trimming, without a NUL character.
7. Passwords are stored only as salted hashes.

## Web sign-in (cookie)
8. `POST /api/v1/auth/login` `{username, password}` → 200 with the profile and a session cookie. Profile: `{userId, username, displayName, isAdmin}`.
9. The cookie is `HttpOnly`, `Secure`, `SameSite=Strict`, path `/`, with a name starting with `__Host-`.
10. `GET /api/v1/auth/me` → 200 with the profile, or 401 without a session. API responses are never redirects to a login page.
11. `POST /api/v1/auth/logout` → 204. The same cookie value, even if it was copied before, no longer works. Other sessions of the user keep working.
12. A session survives a server restart.
13. Failed sign-in is 401. Wrong password, unknown user, disabled account and locked account give the same status and the same body.
14. After 5 failed sign-ins in a row for one account, sign-in to it fails for 15 minutes, also with the right password. A successful sign-in resets the count. Sessions that already exist keep working. Other accounts are not affected. Failures on `login` and `token` count together. Attempts during the 15 minutes do not extend them. After them the count starts at zero again.

## Cross-site request forgery
15. Every request with method POST, PUT, PATCH or DELETE under `/api/` that is not authenticated with a bearer token needs the header `X-CSRF: 1`, `login` and `token` included. Without it: 403 and nothing changes. GET needs no header.
    The checks run in this order: unknown path 404, not signed in 401, missing right 403, missing header 403. `login` and `token` need no sign-in, so for them the header is checked first.

## Add-in sign-in (token)
16. `POST /api/v1/auth/token` `{username, password, deviceName}` → 200 `{token, tokenId, expiresAt, user}` where `user` is the profile. It sets no cookie. `deviceName` is 1–100 characters after trimming. The token is valid for 90 days.
17. Requests send `Authorization: Bearer <token>`. They need no `X-CSRF` header.
18. The token text is not stored anywhere in the database, in plain or simply encoded form.
19. `GET /api/v1/auth/tokens` → 200, the caller's own active tokens `[{tokenId, deviceName, createdAt, expiresAt}]`, without the token text.
20. `DELETE /api/v1/auth/tokens/{tokenId}` → 204 and the token stops working at once. Unknown ids and other people's tokens → 404.
21. `logout` called with a bearer token revokes that token. `logout` without a valid session or token → 401.
22. A bearer token cannot be used for account administration (rules 25–29) or to change a password: 403, also for an administrator.
23. A request with an invalid, revoked or expired bearer token is 401, even when it also carries a valid session cookie. `login`, `token` and `/health` ignore the bearer token.

## Own password
24. `POST /api/v1/auth/change-password` `{currentPassword, newPassword}` → 204. The current session continues. All other sessions and all tokens of the user stop working. A wrong current password → 422 with key `currentPassword`, and it counts as a failed sign-in. During the 15-minute lock every current password is treated as wrong, so a stolen session cannot be used to guess it.

## Administration (administrators only)
Not signed in → 401. Signed in but not an administrator → 403.

25. `GET /api/v1/users` → 200 `[{userId, username, displayName, isAdmin, isDisabled}]` ordered by user name.
26. `POST /api/v1/users` `{username, displayName, password, isAdmin}` → 201 with the same shape as one list item. All four fields are required. Existing user name → 409.
27. `PUT /api/v1/users/{userId}` `{displayName, isAdmin, isDisabled}` → 200 with the item. All three fields are required. Unknown id → 404.
28. `POST /api/v1/users/{userId}/reset-password` `{newPassword}` → 204. All sessions and tokens of that user stop working, and the 15-minute lock is cleared.
29. At least one enabled administrator always remains: a change that would remove the last one → 409 and nothing changes. This also holds when two administrators remove each other at the same moment.
30. Disabling an account, or removing its administrator right, takes effect on its next request, for sessions and tokens. A re-enabled account must sign in again; old sessions and tokens stay invalid.

## Removed
31. The old JWT settings (`Jwt:*`) and `Auth:Users` have no effect.
