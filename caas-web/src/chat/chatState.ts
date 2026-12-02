import type { ChatMessage, Conversation } from '../api/types'

/**
 * Client-side chat state: the conversation list (left) and loaded messages per room (right).
 * Pure, so every rule here is unit-tested. Delivery is at-least-once (ADR 0009): messages are de-duplicated by id.
 */
export interface ChatState {
  conversations: Conversation[]
  messagesByRoom: Record<string, ChatMessage[]>
  selectedKey: string | null
}

export type ChatAction =
  | { type: 'conversationsLoaded'; conversations: Conversation[] }
  | { type: 'conversationSelected'; key: string }
  | { type: 'messagesLoaded'; roomId: string; messages: ChatMessage[] }
  | { type: 'messageReceived'; message: ChatMessage; currentUserId: string }
  | { type: 'directRoomCreated'; contactUserId: string; roomId: string }
  | { type: 'roomRead'; roomId: string }

export const initialChatState: ChatState = { conversations: [], messagesByRoom: {}, selectedKey: null }

/** Stable identity for a conversation: its room id, or the contact for a 1:1 that has no room yet. */
export const conversationKey = (conversation: Conversation) =>
  conversation.roomId ?? contactKey(conversation.users[0]?.userId ?? '')

const contactKey = (userId: string) => `contact:${userId}`

export const selectedConversation = (state: ChatState) =>
  state.conversations.find((conversation) => conversationKey(conversation) === state.selectedKey) ?? null

export const selectedRoomId = (state: ChatState) => selectedConversation(state)?.roomId ?? null

export const hasRoom = (state: ChatState, roomId: string) =>
  state.conversations.some((conversation) => conversation.roomId === roomId)

export function chatReducer(state: ChatState, action: ChatAction): ChatState {
  switch (action.type) {
    case 'conversationsLoaded':
      return { ...state, conversations: action.conversations, selectedKey: reselect(state, action.conversations) }

    case 'conversationSelected':
      return { ...state, selectedKey: action.key }

    case 'messagesLoaded':
      return { ...state, messagesByRoom: mergeMessages(state.messagesByRoom, action.roomId, action.messages) }

    case 'messageReceived':
      return receiveMessage(state, action.message, action.currentUserId)

    case 'directRoomCreated':
      return createDirectRoom(state, action.contactUserId, action.roomId)

    case 'roomRead':
      return {
        ...state,
        conversations: state.conversations.map((conversation) =>
          conversation.roomId === action.roomId ? { ...conversation, unreadMessageCount: 0 } : conversation,
        ),
      }
  }
}

function receiveMessage(state: ChatState, message: ChatMessage, currentUserId: string): ChatState {
  const roomId = message.chatRoomId
  const known = state.messagesByRoom[roomId] ?? []
  if (known.some((existing) => existing.messageId === message.messageId)) return state

  const isOpen = selectedRoomId(state) === roomId
  const countsAsUnread = !isOpen && message.senderUserId !== currentUserId
  const updated = state.conversations.map((conversation) =>
    conversation.roomId === roomId
      ? {
          ...conversation,
          lastMessageAt: latest(conversation.lastMessageAt, message.sentAt),
          unreadMessageCount: conversation.unreadMessageCount + (countsAsUnread ? 1 : 0),
        }
      : conversation,
  )

  return {
    ...state,
    conversations: moveToTop(updated, (conversation) => conversation.roomId === roomId),
    messagesByRoom: mergeMessages(state.messagesByRoom, roomId, [message]),
  }
}

/** The first direct message turns a contact entry into a room; keep it selected if it was. */
function createDirectRoom(state: ChatState, contactUserId: string, roomId: string): ChatState {
  if (hasRoom(state, roomId)) return state

  const isContact = (conversation: Conversation) =>
    conversation.roomId === null && conversation.users[0]?.userId === contactUserId
  const conversations = state.conversations.map((conversation) =>
    isContact(conversation) ? { ...conversation, roomId } : conversation,
  )

  return {
    ...state,
    conversations: moveToTop(conversations, (conversation) => conversation.roomId === roomId),
    selectedKey: state.selectedKey === contactKey(contactUserId) ? roomId : state.selectedKey,
  }
}

/** After a reload of the list, keep the selection, following a contact whose direct room now exists. */
function reselect(state: ChatState, conversations: Conversation[]): string | null {
  const selected = selectedConversation(state)
  if (!selected) return state.selectedKey
  if (selected.roomId) return selected.roomId

  const contactId = selected.users[0]?.userId
  const nowWithRoom = conversations.find(
    (conversation) => conversation.type === 'Direct' && conversation.users[0]?.userId === contactId,
  )
  return nowWithRoom ? conversationKey(nowWithRoom) : state.selectedKey
}

function mergeMessages(messagesByRoom: Record<string, ChatMessage[]>, roomId: string, incoming: ChatMessage[]) {
  const byId = new Map((messagesByRoom[roomId] ?? []).map((message) => [message.messageId, message]))
  incoming.forEach((message) => byId.set(message.messageId, message))
  const merged = [...byId.values()].sort(
    (a, b) => Date.parse(a.sentAt) - Date.parse(b.sentAt) || a.messageId.localeCompare(b.messageId),
  )
  return { ...messagesByRoom, [roomId]: merged }
}

function moveToTop<T>(items: T[], predicate: (item: T) => boolean): T[] {
  const index = items.findIndex(predicate)
  return index <= 0 ? items : [items[index], ...items.slice(0, index), ...items.slice(index + 1)]
}

const latest = (current: string | null, candidate: string) =>
  current && Date.parse(current) >= Date.parse(candidate) ? current : candidate
