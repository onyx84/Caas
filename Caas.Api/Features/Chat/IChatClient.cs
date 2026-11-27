using Caas.Abstractions.Chat;

namespace Caas.Api.Features.Chat;

/// <summary>Methods the server invokes on connected chat clients.</summary>
public interface IChatClient
{
    Task MessageReceived(ChatMessageDto message);
}
