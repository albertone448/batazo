namespace Batazo.Api.Contracts.Auth;

public sealed record CurrentUserResponse(Guid Id, string Username, string Email, bool IsAdmin);
