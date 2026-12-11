# MFA Authentication in BudgetApp

This document walks through the MFA (multi-factor authentication) flow in BudgetApp. Each section shows code from the project, followed by an explanation of what it does and the concepts behind it.

## Flow overview

1. **Setup**: a logged-in user calls `POST api/auth/mfa/setup` and receives a secret to add to an authenticator app (Google Authenticator, Microsoft Authenticator, etc.).
2. **Login step 1**: the user calls `POST api/auth/login` with email and password. The server returns a short-lived **MFA challenge token**, not a real session.
3. **Login step 2**: the user calls `POST api/auth/login/mfa` with the challenge token and the 6-digit code from their authenticator app. The server returns an **access token** (JWT) and sets a **refresh token** cookie.

---

## 1. Configuration: `JwtOptions`

```csharp
public class JwtOptions
{
  public string Key { get; set; }
  public string Issuer { get; set; }
  public string Audience { get; set; }
  public int AccessTokenMinutes { get; set; }
  public int RefreshTokenDays { get; set; }
}
```

### Explanation

These values come from the `Jwt` section of configuration (`appsettings.json`, user secrets, environment variables).

- **Key**: the secret used to sign tokens. Anyone who knows it can forge tokens, so keep it out of source control (use user secrets or environment variables) and make it long and random.
- **Issuer (`iss`)**: *who created the token*. It is usually the name or URL of your API. The validator checks that the token says it was issued by the expected party.
- **Audience (`aud`)**: *who the token is intended for*. It is usually the API or app that will accept it. A token issued for a different audience should be rejected, which stops tokens from one service being replayed against another.
- **AccessTokenMinutes**: how long an access token is valid. It is kept short to limit the damage if a token leaks.
- **RefreshTokenDays**: how long a refresh token can be used to get new access tokens.

---

## 2. The user model

```csharp
public class ApplicationUser : IdentityUser
{
  public string FirstName { get; set; }
  public string LastName { get; set; }
  public bool MfaEnabled { get; set; }
  public string? MfaSecret { get; set; }
}
```

### Explanation

`ApplicationUser` extends ASP.NET Core Identity's `IdentityUser`, which already provides `Id`, `Email`, `PasswordHash`, and more.

- **MfaSecret**: the shared secret between your server and the user's authenticator app. It is stored Base32-encoded.
- **MfaEnabled**: a flag that the login flow checks. Login is refused if it is `false`.

**Hash concept:** `IdentityUser.PasswordHash` stores a *hash* of the password, not the password itself. A hash is a one-way function: you can compute it from a password but cannot reverse it. When the user logs in, Identity hashes the supplied password and compares the results. The MFA secret is different. It must be read back to compute codes, so it cannot be hashed. It is stored as-is, which makes protecting it at rest important (see [Security notes](#security-notes)).

---

## 3. Registering authentication in `Program.cs`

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
});
```

### Explanation

This tells ASP.NET Core to authenticate incoming requests by reading the `Authorization: Bearer <token>` header and validating the JWT.

- **ValidateIssuer / ValidateAudience**: reject tokens whose `iss` / `aud` do not match your configuration.
- **ValidateLifetime**: reject tokens whose `exp` (expiry) has passed.
- **ValidateIssuerSigningKey + IssuerSigningKey**: verify the token's **signature**. The signature is an HMAC-SHA256 hash computed over the token contents using your secret key. If anyone changes the payload (for example the user ID), the signature no longer matches and the token is rejected.

**What is a JWT?** A JSON Web Token has three Base64URL parts separated by dots: `header.payload.signature`. The payload is *encoded, not encrypted*, so anyone can read it. Never put secrets in it. The signature only guarantees it has not been tampered with.

---

## 4. Claims and generating the MFA challenge token

```csharp
public string GenerateMfaChallengeToken(ApplicationUser user)
{
    var key = _jwtOptions.Key;

    var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key!));

    var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

    var claims = new ClaimsIdentity(
    [
        new Claim(ClaimTypes.NameIdentifier, user.Id),
        new Claim("token_type", "mfa_challenge")
    ]);

    var descriptor = new SecurityTokenDescriptor
    {
        Issuer = _jwtOptions.Issuer,
        Audience = _jwtOptions.Audience,
        Subject = claims,
        Expires = DateTime.UtcNow.AddMinutes(5),
        SigningCredentials = credentials
    };

    var handler = new JsonWebTokenHandler();

    return handler.CreateToken(descriptor);
}
```

### Explanation

This is the token returned after a correct password. It proves "this user passed step 1" without granting full access.

- **Claim**: a statement about the user, as a key/value pair inside the token. Here:
  - `ClaimTypes.NameIdentifier` holds the user's ID, so step 2 knows who is verifying.
  - `token_type = mfa_challenge` is a custom claim that labels the token's purpose.
- **ClaimsIdentity**: a collection of claims describing one identity.
- **SigningCredentials with HmacSha256**: signs the token with your secret key (see section 3).
- **Expires = 5 minutes**: the challenge is deliberately short-lived, so the user must complete MFA quickly.
- **Issuer / Audience**: stamped into the token so validators can check them.
- **JsonWebTokenHandler.CreateToken**: builds and serializes the final JWT string.

Compare with `GenerateAccessToken`, which creates the full session token. It has the user ID and email claims, and uses `AccessTokenMinutes` for its lifetime. It has no `token_type` claim.

---

## 5. Login step 1: `LoginHandler`

```csharp
var user = await _userManager.FindByEmailAsync(request.Email);

if (user is null)
{
    throw new AppException("Invalid email or password.", StatusCodes.Status401Unauthorized);
}

var isValidPassword = await _userManager.CheckPasswordAsync(user, request.Password);

if (!isValidPassword)
{
    throw new AppException("Invalid email or password.", StatusCodes.Status401Unauthorized);
}

if (!user.MfaEnabled)
{
    throw new AppException("MFA must be configured before login.", StatusCodes.Status403Forbidden);
}

return new LoginResponse(_jwtService.GenerateMfaChallengeToken(user));
```

### Explanation

1. Look up the user by email.
2. `CheckPasswordAsync` hashes the supplied password and compares it with the stored `PasswordHash`.
3. If the email is unknown **or** the password is wrong, the *same* message is returned. This prevents attackers from discovering which emails are registered (user enumeration).
4. If MFA is not enabled, login is refused with `403 Forbidden`.
5. On success, the handler returns **only** an MFA challenge token. No access token or refresh token is issued yet.

---

## 6. MFA setup: `SetupMfaHandler`

```csharp
var user = await _userManager.FindByIdAsync(_userService.UserId);
if (user is null)
{
    throw new UnauthorizedAccessException();
}

if (!string.IsNullOrWhiteSpace(user.MfaSecret))
{
    throw new AppException("MFA is already configured.", StatusCodes.Status400BadRequest);
}

var secret = KeyGeneration.GenerateRandomKey(20);
var base32Secret = Base32Encoding.ToString(secret);
user.MfaSecret = base32Secret;

var result = await _userManager.UpdateAsync(user);

if (!result.Succeeded)
{
    throw new AppException("Failed to configure MFA.", StatusCodes.Status500InternalServerError);
}

return new SetupMfaResponse(base32Secret);
```

### Explanation

- The user is identified from the current request via `IUserService`, so this endpoint is for an already-authenticated user.
- If a secret already exists, setup is refused so the secret cannot be silently replaced.
- `KeyGeneration.GenerateRandomKey(20)` (from the **Otp.NET** library) creates 20 cryptographically random bytes (160 bits). That is the size recommended for TOTP (RFC 4226/6238).
- **Base32**: authenticator apps expect secrets as Base32 text, a letters-and-digits encoding that is easy to type or put in a QR code.
- The secret is saved on the user and returned once, so the user can add it to their authenticator app.

---

## 7. How TOTP works

The code the user types is a **TOTP** (Time-based One-Time Password, RFC 6238):

1. Server and authenticator app both hold the same **secret**.
2. Both take the current time and divide it into 30-second windows (the "time step").
3. Both compute an **HMAC-SHA1 hash** of (secret, time step) and reduce it to a 6-digit number.
4. Because both sides use the same secret and the same clock, they independently arrive at the same code. The code is never sent to the user by the server.

An attacker who sees one code cannot predict the next without the secret, and the code expires in about 30 seconds.

---

## 8. Login step 2: validating the challenge token

```csharp
public string? ValidateMfaChallengeToken(string challengeToken)
{
    try
    {
        var tokenHandler = new JwtSecurityTokenHandler();

        var principal = tokenHandler.ValidateToken(challengeToken, new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = _jwtOptions.Issuer,

            ValidateAudience = true,
            ValidAudience = _jwtOptions.Audience,

            ValidateLifetime = true,

            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtOptions.Key!)),

            ClockSkew = TimeSpan.Zero
        },
                out _);

        var tokenType = principal.FindFirst("token_type")?.Value;

        if (tokenType != "mfa_challenge")
        {
            return null;
        }

        return principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    }
    catch
    {
        return null;
    }
}
```

### Explanation

This method checks a challenge token and returns the user ID inside it, or `null` if anything is wrong.

- `ValidateToken` runs the same checks as section 3: signature, issuer, audience, and expiry.
- **ClockSkew = 0**: by default .NET adds a 5-minute tolerance to expiry checks. Setting it to zero makes the 5-minute challenge expire exactly on time.
- **Token-type check**: the method confirms the `token_type` claim is `mfa_challenge`. This ensures a normal access token cannot be used in place of a challenge token.
- **`FindFirst(ClaimTypes.NameIdentifier)`**: reads the user ID claim back out of the validated token (the **principal**).
- The `try/catch` returns `null` for any failure (bad signature, expired, malformed) so the caller never sees details that might help an attacker.

---

## 9. Login step 2: `VerifyMfaHandler`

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

if (string.IsNullOrWhiteSpace(user.MfaSecret))
{
    throw new AppException("MFA is not configured.", StatusCodes.Status400BadRequest);
}

var totp = new Totp(Base32Encoding.ToBytes(user.MfaSecret));

var isValid = totp.VerifyTotp(request.Code, out _);

if (!isValid)
{
    throw new AppException("Invalid MFA code.", StatusCodes.Status400BadRequest);
}
```

### Explanation

1. Validate the challenge token and get the user ID.
2. Load the user and make sure they have an MFA secret.
3. Convert the stored Base32 secret back to bytes and create a `Totp` object.
4. `VerifyTotp` computes the expected code(s) for the current time window and compares them with what the user typed. By default Otp.NET also accepts the adjacent window to allow for small clock drift. The `out _` discards the matched time step, which is the value you would need to prevent code reuse (see [Security notes](#security-notes)).
5. If anything fails, an `AppException` is thrown with the appropriate HTTP status.

---

## 10. Issuing the session: access and refresh tokens

```csharp
var accessToken = _jwtService.GenerateAccessToken(user);

var refreshToken = new Models.RefreshToken
{
    Token = _jwtService.GenerateRefreshToken(),
    UserId = user.Id,
    CreatedAt = DateTime.UtcNow,
    ExpiresAt = DateTime.UtcNow.AddDays(_jwtOptions.RefreshTokenDays)
};

_context.RefreshTokens.Add(refreshToken);

await _context.SaveChangesAsync(cancellationToken);

return new VerifyMfaResponse(
    accessToken,
    refreshToken.Token,
    DateTime.UtcNow.AddMinutes(_jwtOptions.AccessTokenMinutes));
```

And the refresh token generator:

```csharp
public string GenerateRefreshToken()
{
    return Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
}
```

### Explanation

Only after a valid MFA code does the user receive a real session.

- **Access token**: a short-lived JWT sent on API requests in the `Authorization` header.
- **Refresh token**: a long-lived, *random* string (64 cryptographically secure bytes). It is not a JWT and holds no data. It is just an unguessable identifier stored in the `RefreshTokens` table, which lets the server revoke it (`RevokedAt`) and check it (`IsActive`).
- Refresh tokens let the user get new access tokens without logging in and doing MFA again, while access tokens stay short-lived.

---

## 11. Delivering the refresh token: the cookie

```csharp
Response.Cookies.Append("refreshToken", result.RefreshToken, new CookieOptions
{
    HttpOnly = true,
    Secure = true,
    SameSite = SameSiteMode.None,
    Expires = DateTimeOffset.UtcNow.AddDays(_jwtOptions.RefreshTokenDays)
});

return Ok(new
{
    accessToken = result.AccessToken,
    expiresAt = result.ExpiresAt
});
```

### Explanation

The controller puts the refresh token in a cookie and returns only the access token in the JSON body.

- **HttpOnly**: JavaScript cannot read the cookie, which reduces the risk of theft through XSS.
- **Secure**: the cookie is only sent over HTTPS.
- **SameSite = None**: allows the cookie to be sent from a different origin (for example a separate frontend domain). This requires `Secure`, and it makes CORS configuration and CSRF protection important.
- **Expires**: matches the refresh token's lifetime.

---

## 12. Token rotation: `RefreshTokenHandler`

```csharp
var refreshToken = await _context.RefreshTokens.Include(x => x.User)
    .FirstOrDefaultAsync(x => x.Token == request.RefreshToken, cancellationToken);
if (refreshToken is null || !refreshToken.IsActive)
{
    throw new AppException("Invalid refresh token.", StatusCodes.Status401Unauthorized);
}

var accessToken = _jwtService.GenerateAccessToken(refreshToken.User);
refreshToken.RevokedAt = DateTime.UtcNow;

var newRefreshToken = new Models.RefreshToken { /* new random token */ };
```

### Explanation

When the access token expires, the client calls `POST api/auth/refresh`. The server checks the cookie's token, **revokes the old one**, and issues a new access token plus a new refresh token. This is **refresh token rotation**: each refresh token can be used only once, so a stolen token is detected and limited. MFA is not asked again during a refresh because it was already proven at login.

---

## Glossary

| Term | Meaning |
|------|---------|
| **Claim** | A key/value statement about a user stored in a token (for example user ID, email). |
| **Principal** | The validated identity (`ClaimsPrincipal`) built from a token's claims. |
| **Issuer (`iss`)** | Who created the token. |
| **Audience (`aud`)** | Who the token is meant for. |
| **Signature** | An HMAC hash proving the token was created with your key and not changed. |
| **Hash** | A one-way fingerprint of data. Used for passwords (`PasswordHash`) and token signatures. |
| **HMAC** | A hash combined with a secret key. Used to sign JWTs and generate TOTP codes. |
| **Secret / Key** | The private value used to sign tokens (JWT key) or generate codes (MFA secret). |
| **TOTP** | A 6-digit code derived from a shared secret and the current time. |
| **Base32** | A text encoding of bytes used for MFA secrets. |
| **Access token** | Short-lived JWT used to call the API. |
| **Refresh token** | Long-lived random token used to get new access tokens. |
| **Challenge token** | A 5-minute JWT proving step 1 (password) was passed, used for step 2 (MFA). |
| **Clock skew** | Tolerated time difference when checking expiry. |

---

## Security hardening (implemented)

1. **Challenge tokens cannot be used as access tokens**: they use a separate audience (`<Audience>:mfa-challenge`), so the JWT bearer middleware rejects them.
2. **Brute-force protection**: Identity lockout (5 failed attempts, 15 minute lock) is applied to `login/mfa` and `mfa/confirm`. A locked account gets HTTP 429.
3. **Replay protection**: `ApplicationUser.MfaLastUsedTimeStep` stores the last accepted TOTP step; codes from that step or earlier are rejected. The verification window is +/- 1 step (30 s).
4. **Secret encrypted at rest**: `MfaService` protects `MfaSecret` with ASP.NET Core Data Protection. In production, persist and protect the key ring (for example Azure Key Vault or a shared key store) so it survives restarts and is shared across instances.
5. **Explicit enrollment**: `mfa/setup` stores a pending secret, and `mfa/confirm` enables MFA (`MfaEnabled = true`) only after a valid code is submitted. Both endpoints require `[Authorize]`.

## Remaining recommendations

- Cookie `SameSite=None` requires strict CORS origins and CSRF protection on `refresh` and `logout`.
- Keep `Jwt:Key` out of source control, and use at least 32 random bytes.
- Count failed password attempts in `LoginHandler` toward lockout as well.
