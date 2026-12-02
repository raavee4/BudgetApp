namespace BudgetApp.Features.Authentication.Login;

public record LoginResponse(string AccessToken,
     string RefreshToken,
     DateTime ExpiresAt);
