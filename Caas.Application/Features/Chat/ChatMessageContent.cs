using Caas.Domain.Entities;

namespace Caas.Application.Features.Chat;

public static class ChatMessageContent
{
    /// <returns>Why the content is not acceptable, or null when it is.</returns>
    public static string? Validate(string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
            return "content is required.";

        if (content.Length > ChatMessage.MaxContentLength)
            return $"content cannot exceed {ChatMessage.MaxContentLength} characters.";

        return null;
    }
}
