# Mandatory MFA Enrollment and Login: A Step-by-Step Guide

This guide explains, step by step, how BudgetApp enforces **mandatory multi-factor authentication (MFA)** for every account. It is written like a lesson: each step shows the code, then explains why it exists and how it works. The project uses **CQRS with MediatR**, so every use case is a *command* (what the client asks for), a *handler* (the logic), and a *response* (what comes back).

> Companion document: `docs/MFA-Authentication.md` explains the underlying concepts (claims, issuer, audience, hashes, TOTP). Read it first if those words are new to you. This guide focuses on how the pieces are wired together.

---

## Table of contents

1. [The goal and the rules](#1-the-goal-and-the-rules)
2. [The big picture](#2-the-big-picture)
3. [Concept: why a special enrollment token?](#3-concept-why-a-special-enrollment-token)
4. [Step 1: Constants and audiences](#4-step-1-constants-and-audiences)
5. [Step 2: Issuing scoped tokens in `JwtService`](#5-step-2-issuing-scoped-tokens-in-jwtservice)
6. [Step 3: Registering the enrollment scheme in `Program.cs`](#6-step-3-registering-the-enrollment-scheme-in-programcs)
7. [Step 4: The session service (one place that creates sessions)](#7-step-4-the-session-service-one-place-that-creates-sessions)
8. [Step 5: The MFA service (secrets, QR URI, code checking)](#8-step-5-the-mfa-service-secrets-qr-uri-code-checking)
9. [Step 6: Login command (decides challenge vs. enrollment)](#9-step-6-login-command-decides-challenge-vs-enrollment)
10. [Step 7: Setup MFA command (returns the QR data)](#10-step-7-setup-mfa-command-returns-the-qr-data)
11. [Step 8: Confirm MFA command (enables MFA and logs the user in)](#11-step-8-confirm-mfa-command-enables-mfa-and-logs-the-user-in)
12. [Step 9: Verify MFA command (every later login)](#12-step-9-verify-mfa-command-every-later-login)
13. [Step 10: Validators](#13-step-10-validators)
14. [Step 11: The controller](#14-step-11-the-controller)
15. [Walking through the whole flow](#15-walking-through-the-whole-flow)
16. [What the frontend must do](#16-what-the-frontend-must-do)
17. [Why each security decision was made](#17-why-each-security-decision-was-made)
18. [How to test it manually](#18-how-to-test-it-manually)
19. [What is not built yet](#19-what-is-not-built-yet)

---

## 1. The goal and the rules

The business rules we are implementing:

1. **MFA is required for all accounts.** There is no "skip" button and no endpoint to turn MFA off.
2. A user registers with email and password. No session is created at registration.
3. On the **first login**, the password is checked. Because MFA is not enabled yet, the user is told to enroll and gets a **QR code** to scan with the **2FAS** authenticator app.
4. The user types the 6-digit code shown in 2FAS. If it is correct, MFA is turned on **and** the user receives their JWT in the same step.
5. On every **later login**, the user enters email and password, then the 6-digit code, and then receives the JWT.

The security rules we add on top:

- The tokens used during enrollment and MFA verification must **not** work as normal access tokens (otherwise they would bypass MFA).
- Wrong passwords and wrong codes lock the account after repeated failures.
- A code can be used only once (replay protection).
- The MFA secret is encrypted in the database.

---

## 2. The big picture

```
                       FIRST LOGIN (MFA not enabled yet)
Client                                         Server
  |  POST /api/auth/login {email, password}      |
  |--------------------------------------------->|  password OK, MfaEnabled = false
  |<---------------------------------------------|  { mfaEnrollmentRequired: true, mfaEnrollmentToken }
  |  POST /api/auth/mfa/setup  (Bearer enrollment token)
  |--------------------------------------------->|  generates + stores encrypted secret
  |<---------------------------------------------|  { secret, otpAuthUri }  -> frontend draws QR
  |  user scans QR with 2FAS, types 6-digit code |
  |  POST /api/auth/mfa/confirm {code} (Bearer enrollment token)
  |--------------------------------------------->|  code OK -> MfaEnabled = true -> create session
  |<---------------------------------------------|  { accessToken, expiresAt } + refresh cookie

                       EVERY LATER LOGIN (MFA enabled)
  |  POST /api/auth/login {email, password}      |
  |--------------------------------------------->|  password OK, MfaEnabled = true
  |<---------------------------------------------|  { mfaChallengeToken }
  |  POST /api/auth/login/mfa {challengeToken, code}
  |--------------------------------------------->|  code OK -> create session
  |<---------------------------------------------|  { accessToken, expiresAt } + refresh cookie
```

There are three kinds of JWT in this design. They are signed with the same key but are **not interchangeable**, because each has a different **audience**.

| Token | Audience | Lifetime | Where it is accepted |
|---|---|---|---|
| Access token | `<Audience>` | `AccessTokenMinutes` | All normal `[Authorize]` endpoints |
| MFA challenge token | `<Audience>:mfa-challenge` | 5 minutes | Only inside the `VerifyMfa` handler |
| MFA enrollment token | `<Audience>:mfa-enrollment` | 10 minutes | Only `mfa/setup` and `mfa/confirm` |

---

## 3. Concept: why a special enrollment token?

Think about the first login. The user has proven they know the password, but we cannot give them a normal access token yet, because that would let them use the app **without MFA**. At the same time, `mfa/setup` and `mfa/confirm` need to know **who** is calling. A call with no token at all cannot be trusted.

The solution is a **limited-purpose token**:

- It proves "this person passed the password check".
- It carries only the user ID.
- It is accepted by exactly two endpoints and nothing else.
- It expires quickly.

In ASP.NET Core, we implement "accepted by exactly two endpoints" with a **second authentication scheme**. A scheme is a named way of validating a request. The default scheme (`Bearer`) validates normal access tokens. The second scheme (`MfaEnrollment`) validates tokens with the enrollment audience. An endpoint chooses which scheme to use with `[Authorize(AuthenticationSchemes = "...")]`.

Because the audiences differ, a token for one scheme fails validation in the other. That is what keeps them separate.

---

## 4. Step 1: Constants and audiences

### Code

`Infrastructure/Configuration/AuthSchemes.cs`

```csharp
public static class AuthSchemes
{
    public const string MfaEnrollment = "MfaEnrollment";
}
```

`Infrastructure/Configuration/JwtOptions.cs` (added at the bottom)

```csharp
public string ChallengeAudience => $"{Audience}:mfa-challenge";

public string EnrollmentAudience => $"{Audience}:mfa-enrollment";
```

### Explanation

- `AuthSchemes.MfaEnrollment` is a **constant** so the scheme name is written once. It is used in `Program.cs` (to register the scheme) and in the controller (to select it). Typing the string in two places would risk a typo that silently breaks authorization.
- `ChallengeAudience` and `EnrollmentAudience` are **computed properties** on `JwtOptions`. They have no `set`, so the configuration binder ignores them. They always derive from the configured `Audience`, so you never need to add new settings to `appsettings.json`.
- Both the code that **creates** tokens and the code that **validates** tokens read the same property. That guarantees they match.

---

## 5. Step 2: Issuing scoped tokens in `JwtService`

### Code

`Infrastructure/Services/IJwtService.cs` (new method)

```csharp
string GenerateMfaEnrollmentToken(ApplicationUser user);
```

`Infrastructure/Services/JwtService.cs`

```csharp
public string GenerateMfaChallengeToken(ApplicationUser user)
{
    return CreateScopedToken(user, _jwtOptions.ChallengeAudience, "mfa_challenge", TimeSpan.FromMinutes(5));
}

public string GenerateMfaEnrollmentToken(ApplicationUser user)
{
    return CreateScopedToken(user, _jwtOptions.EnrollmentAudience, "mfa_enrollment", TimeSpan.FromMinutes(10));
}

private string CreateScopedToken(ApplicationUser user, string audience, string tokenType, TimeSpan lifetime)
{
    var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtOptions.Key!));

    var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

    var claims = new ClaimsIdentity(
    [
        new Claim(ClaimTypes.NameIdentifier, user.Id),
        new Claim("token_type", tokenType)
    ]);

    var descriptor = new SecurityTokenDescriptor
    {
        Issuer = _jwtOptions.Issuer,
        Audience = audience,
        Subject = claims,
        Expires = DateTime.UtcNow.Add(lifetime),
        SigningCredentials = credentials
    };

    return new JsonWebTokenHandler().CreateToken(descriptor);
}
```

### Explanation

Both short-lived tokens are built the same way. They differ only in **audience**, **token type**, and **lifetime**. Instead of copying 25 lines twice, we put the shared logic in one private method, `CreateScopedToken`, and pass the differences as parameters. This is the DRY principle (Don't Repeat Yourself): if we later change the signing algorithm, we change it once.

Line by line:

1. **`SymmetricSecurityKey`**: wraps the secret key bytes. "Symmetric" means the same key signs and verifies.
2. **`SigningCredentials` with HMAC-SHA256**: tells the handler how to sign. The signature is a hash that proves the token was created by us and not changed.
3. **`ClaimsIdentity` with two claims**:
   - `NameIdentifier` is the user ID. This is the only data the next step needs.
   - `token_type` is a label for humans and for defensive checks.
4. **`SecurityTokenDescriptor`**: the "recipe" for the token. `Issuer` says who made it. `Audience` says who it is for (this is what keeps tokens separate). `Expires` limits how long it works.
5. **`JsonWebTokenHandler.CreateToken`**: produces the final `header.payload.signature` string.

Notice that these tokens contain **no email** and no permissions. They carry the minimum needed (principle of least privilege).

---

## 6. Step 3: Registering the enrollment scheme in `Program.cs`

### Code

```csharp
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtOptions!.Issuer,
        ValidAudience = jwtOptions.Audience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Key))
    };
}).AddJwtBearer(AuthSchemes.MfaEnrollment, options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtOptions.Issuer,
        ValidAudience = jwtOptions.EnrollmentAudience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Key)),
        ClockSkew = TimeSpan.Zero
    };
});
```

Also added to the service registrations:

```csharp
builder.Services.AddDataProtection();
builder.Services.AddScoped<IMfaService, MfaService>();
builder.Services.AddScoped<ISessionService, SessionService>();
```

And in the Identity options:

```csharp
options.Lockout.AllowedForNewUsers = true;
options.Lockout.MaxFailedAccessAttempts = 5;
options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
```

### Explanation

- The first `AddJwtBearer` registers the **default scheme**. It validates normal access tokens with audience `<Audience>`. A token with audience `<Audience>:mfa-enrollment` fails `ValidateAudience`, so an enrollment token **cannot** be used on normal endpoints.
- The second `AddJwtBearer(AuthSchemes.MfaEnrollment, ...)` registers a **named scheme** that accepts only the enrollment audience. A normal access token fails here for the same reason, so an access token cannot be used to call `mfa/setup`.
- `ClockSkew = TimeSpan.Zero` removes .NET's default 5-minute tolerance, so the 10-minute enrollment token really expires after 10 minutes.
- `AddDataProtection()` registers the encryption system used by `MfaService`.
- The two `AddScoped` lines register our new services with dependency injection. Scoped means one instance per HTTP request.
- The **lockout** options turn on Identity's built-in brute-force protection. After 5 consecutive failures the account is locked for 15 minutes.

---

## 7. Step 4: The session service (one place that creates sessions)

### Code

`Infrastructure/Services/SessionTokens.cs`

```csharp
public record SessionTokens(string AccessToken, string RefreshToken, DateTime ExpiresAt);
```

`Infrastructure/Services/ISessionService.cs`

```csharp
public interface ISessionService
{
    Task<SessionTokens> CreateSessionAsync(ApplicationUser user, CancellationToken cancellationToken);
}
```

`Infrastructure/Services/SessionService.cs`

```csharp
public async Task<SessionTokens> CreateSessionAsync(ApplicationUser user, CancellationToken cancellationToken)
{
    var accessToken = _jwtService.GenerateAccessToken(user);

    var refreshToken = new RefreshToken
    {
        Token = _jwtService.GenerateRefreshToken(),
        UserId = user.Id,
        CreatedAt = DateTime.UtcNow,
        ExpiresAt = DateTime.UtcNow.AddDays(_jwtOptions.RefreshTokenDays)
    };

    _context.RefreshTokens.Add(refreshToken);

    await _context.SaveChangesAsync(cancellationToken);

    return new SessionTokens(
        accessToken,
        refreshToken.Token,
        DateTime.UtcNow.AddMinutes(_jwtOptions.AccessTokenMinutes));
}
```

### Explanation

There are now **two** places where a user becomes fully logged in: `ConfirmMfa` (first time) and `VerifyMfa` (every later time). Both need to create an access token, create and save a refresh token, and compute the expiry.

If each handler contained that code, a future change (for example, storing the device name) would have to be made twice, and the two copies could drift apart. So we extract it into a service. Handlers now say "create a session for this user" and do not know how.

This also makes the handlers simpler and easier to unit test: a test can replace `ISessionService` with a fake.

`SessionTokens` is a plain `record` (an immutable data holder) that carries the three values back to the handler.

---

## 8. Step 5: The MFA service (secrets, QR URI, code checking)

### Code

`Infrastructure/Services/MfaService.cs` (key parts)

```csharp
private static readonly VerificationWindow VerificationWindow = new(previous: 1, future: 1);

public string GenerateSecret()
{
    return Base32Encoding.ToString(KeyGeneration.GenerateRandomKey(20));
}

public string ProtectSecret(string secret)
{
    return _protector.Protect(secret);
}

public string BuildOtpAuthUri(string email, string secret)
{
    var issuer = Uri.EscapeDataString(AuthenticatorIssuer);
    var label = Uri.EscapeDataString(email);

    return $"otpauth://totp/{issuer}:{label}?secret={secret}&issuer={issuer}&algorithm=SHA1&digits=6&period=30";
}

public bool TryVerifyCode(ApplicationUser user, string code)
{
    if (string.IsNullOrWhiteSpace(user.MfaSecret) || string.IsNullOrWhiteSpace(code))
    {
        return false;
    }

    var secret = _protector.Unprotect(user.MfaSecret);
    var totp = new Totp(Base32Encoding.ToBytes(secret));

    if (!totp.VerifyTotp(code, out var timeStepMatched, VerificationWindow))
    {
        return false;
    }

    if (timeStepMatched <= user.MfaLastUsedTimeStep)
    {
        return false;
    }

    user.MfaLastUsedTimeStep = timeStepMatched;
    return true;
}
```

### Explanation

This class gathers everything about MFA that is **not** a business decision, so handlers stay readable.

**`GenerateSecret`**
- `KeyGeneration.GenerateRandomKey(20)` (from the Otp.NET package) returns 20 cryptographically secure random bytes (160 bits), the size recommended for TOTP.
- `Base32Encoding.ToString` converts the bytes to a text string, because authenticator apps expect secrets in Base32.

**`ProtectSecret`**
- Uses ASP.NET Core **Data Protection** to encrypt the secret before saving it. If someone steals a copy of the database, the secrets are unreadable without the Data Protection keys.
- Why not hash it? A hash cannot be reversed, but we must read the secret back to compute codes. So we encrypt, not hash.

**`BuildOtpAuthUri`**
- 2FAS (and Google Authenticator, Microsoft Authenticator, and others) import accounts from a QR code. The QR code simply contains this text URI.
- Format: `otpauth://totp/{issuer}:{account}?secret=...&issuer=...&digits=6&period=30`.
  - `totp` means time-based codes.
  - `secret` is the Base32 secret.
  - `issuer` is the app name displayed in 2FAS.
  - `digits=6` and `period=30` mean 6-digit codes that change every 30 seconds.
- `Uri.EscapeDataString` makes email addresses safe inside a URI (for example `@` becomes `%40`).
- The **server returns the text; the frontend draws the QR**. This keeps the secret off third-party QR image services.

**`TryVerifyCode`**
1. Decrypts the stored secret.
2. Builds a `Totp` calculator and checks the code. `VerificationWindow(previous: 1, future: 1)` accepts the current 30-second step plus one step before and after, to tolerate small clock differences between phone and server.
3. `out var timeStepMatched` tells us **which** 30-second step the code matched.
4. **Replay protection:** if that step is not newer than `MfaLastUsedTimeStep`, the code (or an older one) has already been used, so it is rejected. This stops someone who saw or recorded a code from using it again.
5. On success it stores the new step on the user object. The **caller** saves the user, so saving happens once, inside the handler's workflow.

---

## 9. Step 6: Login command (decides challenge vs. enrollment)

### Code

`Features/Authentication/Login/LoginResponse.cs`

```csharp
public record LoginResponse(
    string? MfaChallengeToken,
    string? MfaEnrollmentToken,
    bool MfaEnrollmentRequired);
```

`Features/Authentication/Login/LoginHandler.cs`

```csharp
var user = await _userManager.FindByEmailAsync(request.Email);

if (user is null)
{
    throw new AppException("Invalid email or password.", StatusCodes.Status401Unauthorized);
}

if (await _userManager.IsLockedOutAsync(user))
{
    throw new AppException("Too many failed attempts. Try again later.", StatusCodes.Status429TooManyRequests);
}

var isValidPassword = await _userManager.CheckPasswordAsync(user, request.Password);

if (!isValidPassword)
{
    await _userManager.AccessFailedAsync(user);
    throw new AppException("Invalid email or password.", StatusCodes.Status401Unauthorized);
}

if (!user.MfaEnabled)
{
    return new LoginResponse(null, _jwtService.GenerateMfaEnrollmentToken(user), true);
}

return new LoginResponse(_jwtService.GenerateMfaChallengeToken(user), null, false);
```

### Explanation

Login **never** returns an access token any more. It returns one of two things:

- MFA already enabled: a **challenge token** (next step: type a code).
- MFA not enabled: an **enrollment token** and `mfaEnrollmentRequired = true` (next step: set up MFA).

Because exactly one of the two token fields is filled in, the frontend only has to check `mfaEnrollmentRequired` to decide which screen to show.

Order of checks, and why:

1. **Find the user.** If not found, return the same message as a wrong password. If the messages differed, an attacker could discover which emails are registered ("user enumeration").
2. **Check lockout** before checking the password. A locked account is refused even if the password is correct.
3. **Check the password.** Identity hashes the supplied password and compares it with the stored hash. On failure we call `AccessFailedAsync`, which increases the failure counter and locks the account at 5.
4. **Branch on `MfaEnabled`.**

Important detail: we do **not** reset the failure counter after a correct password. The counter is reset only after a correct MFA code. If a correct password reset the counter, an attacker who knows the password could alternate "login, guess code, login, guess code" and never reach the lock threshold.

---

## 10. Step 7: Setup MFA command (returns the QR data)

### Code

`Features/Authentication/Mfa/SetupMfaCommand.cs`

```csharp
public record SetupMfaCommand : IRequest<SetupMfaResponse>;
```

`Features/Authentication/Mfa/SetupMfaResponse.cs`

```csharp
public record SetupMfaResponse(string Secret, string OtpAuthUri);
```

`Features/Authentication/Mfa/SetupMfaHandler.cs`

```csharp
var user = await _userManager.FindByIdAsync(_userService.UserId);
if (user is null)
{
    throw new UnauthorizedAccessException();
}

if (user.MfaEnabled)
{
    throw new AppException("MFA is already configured.", StatusCodes.Status400BadRequest);
}

var secret = _mfaService.GenerateSecret();
user.MfaSecret = _mfaService.ProtectSecret(secret);
user.MfaLastUsedTimeStep = 0;

var result = await _userManager.UpdateAsync(user);

if (!result.Succeeded)
{
    throw new AppException("Failed to configure MFA.", StatusCodes.Status500InternalServerError);
}

return new SetupMfaResponse(secret, _mfaService.BuildOtpAuthUri(user.Email!, secret));
```

### Explanation

**CQRS shape.** `SetupMfaCommand` has no properties, because the server already knows who is calling from the enrollment token. The handler reads the user ID from `IUserService` (which reads the claim from the authenticated request). Nothing sensitive travels in the request body.

**What the handler does:**

1. Loads the user from the ID in the token.
2. Refuses if MFA is already enabled. Once MFA is on, the secret must not be replaced by this endpoint. (Changing it later needs a separate, stronger flow, such as recovery codes or an admin process.)
3. Generates a new random secret and stores it **encrypted** on the user. Setting `MfaEnabled` is **not** done here. The secret is *pending* until the user proves they can produce a valid code.
4. Resets the replay counter.
5. Saves the user, then returns:
   - `Secret`: plain text, shown as a manual-entry fallback if the user cannot scan.
   - `OtpAuthUri`: the frontend turns this into a QR code.

**Calling setup twice before confirming** simply replaces the pending secret with a new one. That is safe, and it helps a user who closed the page before scanning.

This is the only time the plain secret leaves the server. It is never returned again.

---

## 11. Step 8: Confirm MFA command (enables MFA and logs the user in)

### Code

`Features/Authentication/Mfa/ConfirmMfaCommand.cs`

```csharp
public record ConfirmMfaCommand(string Code) : IRequest<ConfirmMfaResponse>;
```

`Features/Authentication/Mfa/ConfirmMfaResponse.cs`

```csharp
public record ConfirmMfaResponse(string AccessToken, string RefreshToken, DateTime ExpiresAt);
```

`Features/Authentication/Mfa/ConfirmMfaHandler.cs`

```csharp
var user = await _userManager.FindByIdAsync(_userService.UserId)
    ?? throw new UnauthorizedAccessException();

if (user.MfaEnabled)
{
    throw new AppException("MFA is already configured.", StatusCodes.Status400BadRequest);
}

if (string.IsNullOrWhiteSpace(user.MfaSecret))
{
    throw new AppException("MFA setup has not been started.", StatusCodes.Status400BadRequest);
}

if (await _userManager.IsLockedOutAsync(user))
{
    throw new AppException("Too many failed attempts. Try again later.", StatusCodes.Status429TooManyRequests);
}

if (!_mfaService.TryVerifyCode(user, request.Code))
{
    await _userManager.AccessFailedAsync(user);
    throw new AppException("Invalid MFA code.", StatusCodes.Status400BadRequest);
}

user.MfaEnabled = true;
await _userManager.ResetAccessFailedCountAsync(user);
await _userManager.UpdateAsync(user);

var session = await _sessionService.CreateSessionAsync(user, cancellationToken);

return new ConfirmMfaResponse(session.AccessToken, session.RefreshToken, session.ExpiresAt);
```

### Explanation

This handler is the **moment MFA becomes real** for the account.

**Guard checks first** (fail early, fail clearly):

- Already enabled: there is nothing to confirm.
- No pending secret: the user skipped `mfa/setup`.
- Locked out: too many wrong attempts.

**Verification.** `TryVerifyCode` checks the code against the pending secret. If it is wrong, we count a failed attempt and return an error. A wrong code does **not** enable MFA.

**On success**, in order:

1. `MfaEnabled = true`: from now on, logins require a code.
2. `ResetAccessFailedCountAsync`: clears the failure counter (a correct second factor was proven).
3. `UpdateAsync`: **saves** the user. This single save persists `MfaEnabled` and the new `MfaLastUsedTimeStep` that `TryVerifyCode` set in memory. Note that `ResetAccessFailedCountAsync` does nothing (and does not save) if the counter is already zero, so the explicit `UpdateAsync` is required.
4. `CreateSessionAsync`: creates the access and refresh tokens.

Why does it log the user in right away? The user has just proven **both** factors in one sitting: the password (at login) and possession of the authenticator (the code). Making them log in again would add friction without adding security.

**Why confirm at all?** Imagine the secret was marked enabled at setup time. If the user failed to scan the QR code correctly, they would be locked out forever. Confirmation proves the authenticator app and the server agree before we start enforcing MFA.

---

## 12. Step 9: Verify MFA command (every later login)

### Code

`Features/Authentication/Mfa/VerifyMfaHandler.cs`

```csharp
var userId = _jwtService.ValidateMfaChallengeToken(request.ChallengeToken);

if (string.IsNullOrWhiteSpace(userId))
{
    throw new AppException("Invalid MFA challenge token.", StatusCodes.Status401Unauthorized);
}

var user = await _userManager.FindByIdAsync(userId);

if (user is null)
{
    throw new AppException("User not found.", StatusCodes.Status401Unauthorized);
}

if (!user.MfaEnabled || string.IsNullOrWhiteSpace(user.MfaSecret))
{
    throw new AppException("MFA is not configured.", StatusCodes.Status400BadRequest);
}

if (await _userManager.IsLockedOutAsync(user))
{
    throw new AppException("Too many failed attempts. Try again later.", StatusCodes.Status429TooManyRequests);
}

if (!_mfaService.TryVerifyCode(user, request.Code))
{
    await _userManager.AccessFailedAsync(user);
    throw new AppException("Invalid MFA code.", StatusCodes.Status400BadRequest);
}

await _userManager.ResetAccessFailedCountAsync(user);
await _userManager.UpdateAsync(user);

var session = await _sessionService.CreateSessionAsync(user, cancellationToken);

return new VerifyMfaResponse(session.AccessToken, session.RefreshToken, session.ExpiresAt);
```

### Explanation

This is the **second step of a normal login**. Compare it with `ConfirmMfaHandler`: they are deliberately similar.

Differences:

| | ConfirmMfa | VerifyMfa |
|---|---|---|
| Who is the user? | From the enrollment token via the authentication middleware (`IUserService`) | From the challenge token, validated manually inside the handler |
| MFA state required | Not yet enabled | Already enabled |
| Changes `MfaEnabled`? | Yes, sets it to true | No |

Why is the challenge token validated in the handler and not by middleware? The challenge token is sent in the **request body** (`challengeToken` field), not in the `Authorization` header, so the JWT middleware never sees it. `ValidateMfaChallengeToken` performs the same checks (signature, issuer, audience, lifetime) and also confirms the `token_type` claim.

Note the handler no longer needs `AppDbContext` or `JwtOptions`: creating the session was moved into `ISessionService`, so the constructor is shorter and the class has fewer reasons to change.

---

## 13. Step 10: Validators

### Code

`Features/Authentication/Mfa/ConfirmMfaValidator.cs`

```csharp
public class ConfirmMfaValidator : AbstractValidator<ConfirmMfaCommand>
{
    public ConfirmMfaValidator()
    {
        RuleFor(x => x.Code).NotEmpty().Length(6).Matches("^[0-9]{6}$");
    }
}
```

`Features/Authentication/Mfa/VerifyMfaValidator.cs`

```csharp
public class VerifyMfaValidator : AbstractValidator<VerifyMfaCommand>
{
    public VerifyMfaValidator()
    {
        RuleFor(x => x.ChallengeToken).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().Length(6).Matches("^[0-9]{6}$");
    }
}
```

### Explanation

This project uses **FluentValidation** with a MediatR pipeline behavior (`ValidationBehavior`). Before any handler runs, the matching validator checks the command. Registration is automatic: `AddValidatorsFromAssemblyContaining<Program>()` finds every `AbstractValidator<T>` in the assembly.

The rule `^[0-9]{6}$` means "exactly six digits". Rejecting malformed input early has two benefits:

- The handler never spends work (decryption, hashing, database reads) on garbage input.
- Failed validation does **not** count toward lockout, because it never reaches the handler. Only real wrong codes do.

---

## 14. Step 11: The controller

### Code

`Features/Authentication/AuthenticationController.cs` (MFA-related parts)

```csharp
[Authorize(AuthenticationSchemes = AuthSchemes.MfaEnrollment)]
[HttpPost("mfa/setup")]
public async Task<ActionResult<SetupMfaResponse>> SetupMfa()
{
    var result = await _mediator.Send(new SetupMfaCommand());
    return Ok(result);
}

[Authorize(AuthenticationSchemes = AuthSchemes.MfaEnrollment)]
[HttpPost("mfa/confirm")]
public async Task<IActionResult> ConfirmMfa([FromBody] ConfirmMfaCommand command)
{
    var result = await _mediator.Send(command);

    SetRefreshTokenCookie(result.RefreshToken);

    return Ok(new
    {
        accessToken = result.AccessToken,
        expiresAt = result.ExpiresAt
    });
}

[HttpPost("login/mfa")]
public async Task<IActionResult> VerifyMfa([FromBody] VerifyMfaCommand command)
{
    var result = await _mediator.Send(command);

    SetRefreshTokenCookie(result.RefreshToken);

    return Ok(new
    {
        accessToken = result.AccessToken,
        expiresAt = result.ExpiresAt
    });
}

private void SetRefreshTokenCookie(string refreshToken)
{
    Response.Cookies.Append("refreshToken", refreshToken, new CookieOptions
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.None,
        Expires = DateTimeOffset.UtcNow.AddDays(_jwtOptions.RefreshTokenDays)
    });
}
```

### Explanation

In CQRS, the controller is **thin**. It does not contain business rules. It only:

1. Receives the HTTP request,
2. Sends a command through `IMediator`,
3. Turns the result into an HTTP response.

**Authorization attributes**

- `[Authorize(AuthenticationSchemes = AuthSchemes.MfaEnrollment)]` on `setup` and `confirm` means: "only a valid **enrollment token** may call this". An access token or a challenge token is rejected with 401.
- `login`, `login/mfa`, `register`, `refresh` and `session` stay anonymous, because the caller does not have a session yet.

**The refresh token goes in a cookie, not in the JSON.** The cookie is `HttpOnly` (JavaScript cannot read it, which limits theft by XSS), `Secure` (HTTPS only) and `SameSite=None` (so the separate React origin can send it; this is why CORS uses `AllowCredentials`).

The same cookie code was needed in three places (`refresh`, `login/mfa`, `mfa/confirm`), so it is now one private method, `SetRefreshTokenCookie`.

---

## 15. Walking through the whole flow

Here is a concrete example with a brand new user, `ada@example.com`.

**1. Register**

`POST /api/auth/register` creates the user with `MfaEnabled = false`. No tokens are returned.

**2. First login**

```
POST /api/auth/login
{ "email": "ada@example.com", "password": "Str0ng!Pass" }
```

Response:

```json
{
  "mfaChallengeToken": null,
  "mfaEnrollmentToken": "eyJhbGciOi...",
  "mfaEnrollmentRequired": true
}
```

The frontend sees `mfaEnrollmentRequired = true` and shows the setup screen.

**3. Setup**

```
POST /api/auth/mfa/setup
Authorization: Bearer <mfaEnrollmentToken>
```

Response:

```json
{
  "secret": "JBSWY3DPEHPK3PXP...",
  "otpAuthUri": "otpauth://totp/BudgetApp:ada%40example.com?secret=JBSWY3DP...&issuer=BudgetApp&algorithm=SHA1&digits=6&period=30"
}
```

The frontend draws a QR code from `otpAuthUri`. Ada opens 2FAS, taps add, scans, and 2FAS starts showing 6-digit codes.

**4. Confirm**

```
POST /api/auth/mfa/confirm
Authorization: Bearer <mfaEnrollmentToken>
{ "code": "123456" }
```

Response (plus a `Set-Cookie: refreshToken=...` header):

```json
{ "accessToken": "eyJhbGciOi...", "expiresAt": "2026-12-09T15:30:00Z" }
```

MFA is now enabled and Ada is logged in.

**5. Later login**

```
POST /api/auth/login
{ "email": "ada@example.com", "password": "Str0ng!Pass" }
```

Response:

```json
{ "mfaChallengeToken": "eyJhbGciOi...", "mfaEnrollmentToken": null, "mfaEnrollmentRequired": false }
```

Then:

```
POST /api/auth/login/mfa
{ "challengeToken": "eyJhbGciOi...", "code": "654321" }
```

Response: access token in the body, refresh token in the cookie.

---

## 16. What the frontend must do

1. Call `login`. Look at `mfaEnrollmentRequired`.
2. If `true`: store the `mfaEnrollmentToken` **in memory only** (not localStorage), call `mfa/setup` with it as a Bearer token, render a QR from `otpAuthUri` (for example with the `qrcode.react` library), show `secret` as a manual fallback, then ask for the code and call `mfa/confirm` with the same Bearer token.
3. If `false`: ask for the code and call `login/mfa` with `challengeToken` and `code`.
4. Keep the `accessToken` in memory and send it in `Authorization: Bearer ...`. Call `refresh` (with credentials included) when it expires.
5. Use `fetch(..., { credentials: "include" })` or Axios `withCredentials: true` so the refresh cookie is sent and stored.
6. Handle `429` by showing "too many attempts, try again later".

---

## 17. Why each security decision was made

| Decision | Reason |
|---|---|
| MFA cannot be skipped or disabled | The requirement is that every account has MFA. There is deliberately no disable endpoint. |
| Login never returns an access token | A password alone must never be enough. |
| Separate audience per token purpose | Stops one kind of token being used where another is expected (the MFA bypass bug found earlier). |
| Enrollment token is short-lived (10 min) and minimal | Limits damage if it leaks, and it can only reach two endpoints. |
| Pending secret + confirmation step | Proves the authenticator works before enforcement begins, and prevents lockouts from mis-scans. |
| Secret encrypted with Data Protection | A database leak alone does not reveal secrets. |
| Replay protection with `MfaLastUsedTimeStep` | A stolen or observed code cannot be reused. |
| Lockout at 5 failures (password and code) | Defeats brute-forcing a 6-digit code. |
| Counter reset only after MFA success | Prevents an attacker with the password from resetting the counter by logging in repeatedly. |
| Same error for unknown email and wrong password | Prevents discovering which emails are registered. |
| Validators reject non-6-digit codes | Saves work and keeps garbage out of the lockout counter. |
| Refresh token in HttpOnly cookie | JavaScript (and therefore XSS) cannot read it. |
| Server returns the otpauth URI, not a QR image | The secret is never sent to a third-party QR service. |

---

## 18. How to test it manually

Use Swagger, Postman, or the `.http` file in Visual Studio. Remember that the enrollment endpoints need the `Authorization: Bearer <token>` header.

1. Register a new user.
2. Log in. Confirm `mfaEnrollmentRequired` is `true`, `mfaEnrollmentToken` is set, and no access token exists.
3. Try `GET` on any normal `[Authorize]` endpoint using the enrollment token. Expect **401** (wrong audience).
4. Call `mfa/setup` with the enrollment token. Expect `secret` and `otpAuthUri`.
5. Add the account to 2FAS. You can paste `secret` manually if you do not have a QR renderer yet.
6. Call `mfa/confirm` with a wrong code. Expect **400**. Repeat 5 times to see the **429** lockout (wait for the lockout to expire or clear `LockoutEnd` in the database).
7. Call `mfa/confirm` with the correct code. Expect an access token and a `Set-Cookie` header.
8. Call `mfa/confirm` again. Expect **400** "already configured".
9. Log in again. Expect `mfaChallengeToken`.
10. Call `login/mfa` with the challenge token and the next code. Expect a session.
11. Submit the same code a second time within its 30-second window. Expect **400** (replay protection).
12. Try the challenge token as a Bearer token on a normal endpoint. Expect **401**.

Existing users from before this change have `MfaEnabled = false` and a plain-text `MfaSecret` (if they used the earlier version). On their next login they are forced to enroll; `mfa/setup` generates a fresh encrypted secret and replaces the old one.

---

## 19. What is not built yet

These were discussed but are intentionally left for later phases:

- **Recovery codes.** Without them, a user who loses their phone is locked out and needs an administrator. This is the most important next feature, and it needs a new table and migration (store only hashes of the codes, show them once).
- **Email confirmation on registration.** Needs an email-sending abstraction (`IEmailSender`) and a provider (see the cost discussion: free options exist for development, and low-cost services exist for production).
- **MFA reset flow** (admin-initiated or via recovery code), with audit logging.
- **Rate limiting middleware** (for example `AddRateLimiter`) as an extra layer on top of account lockout, to slow attacks across many accounts.
- **Persisted Data Protection keys** (for example Azure Key Vault or a shared key store). With the default settings, keys are stored locally, so encrypted secrets can become unreadable after redeployments or when running multiple instances.
- **CSRF protection** for the cookie-based `refresh` and `logout` endpoints, because the cookie uses `SameSite=None`.
- **Automated tests**: unit tests for `MfaService` (replay, window), handlers (lockout, state checks), and integration tests for the full flow.
