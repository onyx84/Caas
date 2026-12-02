// Mirrors of the Caas.Api contracts (camelCase JSON). Keep in sync with the C# records.

/** Caas.Application.Features.Auth.AuthTokens */
export interface AuthTokens {
  accessToken: string
  accessTokenExpiresAt: string
  refreshToken: string
  refreshTokenExpiresAt: string
  tokenType: string
}

/** Caas.Application.Features.Auth.GetCurrentUser.CurrentUserResponse */
export interface CurrentUser {
  id: string
  userName: string
  email: string | null
  organizationId: string
  organizationName: string
}

/** Caas.Domain.Entities.ChatRoomType, serialized as a string. */
export type ChatRoomType = 'Group' | 'Direct'

export interface ConversationUser {
  userId: string
  name: string
}

/** Caas.Application.Features.Chat.GetConversations.ConversationDto */
export interface Conversation {
  /** Null for a contact you have not messaged yet; the first direct message creates the room. */
  roomId: string | null
  type: ChatRoomType
  name: string | null
  /** The other participants (never includes the current user). */
  users: ConversationUser[]
  unreadMessageCount: number
  isArchived: boolean
  lastMessageAt: string | null
}

/** Caas.Abstractions.Chat.ChatMessageDto */
export interface ChatMessage {
  messageId: string
  chatRoomId: string
  senderUserId: string
  senderUserName: string
  senderOrganizationId: string
  content: string
  sentAt: string
}

/** Caas.Application.Features.Chat.SendMessage.SendChatMessageResult */
export interface SendMessageResult {
  chatRoomId: string | null
  messageId: string | null
  error: string | null
}
