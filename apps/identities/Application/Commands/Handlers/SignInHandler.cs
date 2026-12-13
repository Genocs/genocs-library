using Genocs.Common.CQRS.Commands;
using Genocs.Identities.Application.Domain.Entities;
using Genocs.Identities.Application.Domain.Exceptions;
using Genocs.Identities.Application.Domain.Repositories;
using Genocs.Identities.Application.Events;
using Genocs.Identities.Application.Services;
using Microsoft.Extensions.Logging;

namespace Genocs.Identities.Application.Commands.Handlers;

public sealed class SignInHandler : ICommandHandler<SignIn>
{
    private readonly IUserRepository _userRepository;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IPasswordService _passwordService;
    private readonly IJwtProvider _jwtProvider;
    private readonly IRng _rng;
    private readonly ITokenStorage _storage;
    private readonly IMessageBroker _messageBroker;
    private readonly ILogger<SignInHandler> _logger;

    public SignInHandler(
                            IUserRepository userRepository,
                            IRefreshTokenRepository refreshTokenRepository,
                            IPasswordService passwordService,
                            IJwtProvider jwtProvider,
                            IRng rng,
                            ITokenStorage storage,
                            IMessageBroker messageBroker,
                            ILogger<SignInHandler> logger)
    {
        _userRepository = userRepository;
        _refreshTokenRepository = refreshTokenRepository;
        _passwordService = passwordService;
        _jwtProvider = jwtProvider;
        _rng = rng;
        _storage = storage;
        _messageBroker = messageBroker;
        _logger = logger;
    }

    public async Task HandleAsync(SignIn command, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByNameAsync(command.Name, cancellationToken);
        if (user is null || !_passwordService.IsValid(user.Password, command.Password))
        {
            _logger.LogError($"User with name: {command.Name} was not found.");
            throw new InvalidCredentialsException(command.Name);
        }

        if (user.Locked)
        {
            throw new UserLockedException(user.Id);
        }

        var claims = user.Permissions.Any()
            ? new Dictionary<string, IEnumerable<string>>
            {
                ["permissions"] = user.Permissions
            }
            : null;

        var auth = _jwtProvider.Create(user.Id, user.Name, user.Roles, claims: claims);
        auth.RefreshToken = await CreateRefreshTokenAsync(user.Id, cancellationToken);
        _storage.Set(command.Id, auth);
        _logger.LogInformation($"User with id: {user.Id} has been authenticated.");
        await _messageBroker.PublishAsync(cancellationToken, new SignedIn(user.Id));
    }

    private async Task<string> CreateRefreshTokenAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        string token = _rng.Generate(30, true);
        var refreshToken = new RefreshToken(new AggregateId(), userId, token, DateTime.UtcNow);
        await _refreshTokenRepository.AddAsync(refreshToken, cancellationToken);

        return token;
    }
}