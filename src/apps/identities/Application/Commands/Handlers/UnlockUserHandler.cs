using Genocs.Common.CQRS.Commands;
using Genocs.Identities.Application.Domain.Repositories;
using Genocs.Identities.Application.Events;
using Genocs.Identities.Application.Exceptions;
using Genocs.Identities.Application.Services;

namespace Genocs.Identities.Application.Commands.Handlers;

public sealed class UnlockUserHandler(IUserRepository userRepository, IMessageBroker messageBroker)
    : ICommandHandler<UnlockUser>
{
    private readonly IUserRepository _userRepository = userRepository;
    private readonly IMessageBroker _messageBroker = messageBroker;

    public async Task HandleAsync(UnlockUser command, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetAsync(command.UserId, cancellationToken)
            ?? throw new UserNotFoundException(command.UserId);

        if (user.Unlock())
        {
            await _userRepository.UpdateAsync(user, cancellationToken);
            await _messageBroker.PublishAsync(cancellationToken, new UserUnlocked(user.Id));
        }
    }
}