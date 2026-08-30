namespace Identity.Application.Features.Commands;

public record RegisterUserCommand(string Username, string Email, string Password);
