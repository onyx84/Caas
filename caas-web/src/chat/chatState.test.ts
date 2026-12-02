import { describe, expect, it } from 'vitest'
import type { ChatMessage, Conversation } from '../api/types'
import { chatReducer, initialChatState, selectedConversation, type ChatState } from './chatState'

const ME = 'user-me'
const BOB = 'user-bob'
const CAROL = 'user-carol'

const group: Conversation = {
  roomId: 'room-group',
  type: 'Group',
  name: 'Acme & Globex',
  users: [{ userId: BOB, name: 'bob' }],
  unreadMessageCount: 0,
  isArchived: false,
  lastMessageAt: '2026-12-01T09:00:00Z',
}
const directWithBob: Conversation = { ...group, roomId: 'room-bob', type: 'Direct', name: null }
const contactCarol: Conversation = {
  roomId: null,
  type: 'Direct',
  name: null,
  users: [{ userId: CAROL, name: 'carol' }],
  unreadMessageCount: 0,
  isArchived: false,
  lastMessageAt: null,
}

function message(id: string, roomId: string, sentAt: string, sender = BOB): ChatMessage {
  return {
    messageId: id,
    chatRoomId: roomId,
    senderUserId: sender,
    senderUserName: sender,
    senderOrganizationId: 'org',
    content: `text ${id}`,
    sentAt,
  }
}

const loaded = (...conversations: Conversation[]): ChatState =>
  chatReducer(initialChatState, { type: 'conversationsLoaded', conversations })

const receive = (state: ChatState, msg: ChatMessage) =>
  chatReducer(state, { type: 'messageReceived', message: msg, currentUserId: ME })

describe('chatReducer', () => {
  it('merges history and live messages in time order without duplicates', () => {
    let state = loaded(group)
    state = chatReducer(state, {
      type: 'messagesLoaded',
      roomId: 'room-group',
      messages: [message('m2', 'room-group', '2026-12-01T09:02:00Z'), message('m1', 'room-group', '2026-12-01T09:01:00Z')],
    })
    state = receive(state, message('m2', 'room-group', '2026-12-01T09:02:00Z'))
    state = receive(state, message('m3', 'room-group', '2026-12-01T09:03:00Z'))

    expect(state.messagesByRoom['room-group'].map((m) => m.messageId)).toEqual(['m1', 'm2', 'm3'])
  })

  it('counts unread and moves the conversation to the top for messages in rooms that are not open', () => {
    const state = receive(loaded(group, directWithBob), message('m1', 'room-bob', '2026-12-01T10:00:00Z'))

    expect(state.conversations.map((c) => c.roomId)).toEqual(['room-bob', 'room-group'])
    expect(state.conversations[0]).toMatchObject({ unreadMessageCount: 1, lastMessageAt: '2026-12-01T10:00:00Z' })
  })

  it('does not count a duplicate delivery twice', () => {
    const msg = message('m1', 'room-bob', '2026-12-01T10:00:00Z')
    const state = receive(receive(loaded(directWithBob), msg), msg)

    expect(state.conversations[0].unreadMessageCount).toBe(1)
  })

  it('does not count messages in the open room or my own messages as unread', () => {
    let state = chatReducer(loaded(group, directWithBob), { type: 'conversationSelected', key: 'room-group' })
    state = receive(state, message('m1', 'room-group', '2026-12-01T10:00:00Z'))
    state = receive(state, message('m2', 'room-bob', '2026-12-01T10:01:00Z', ME))

    expect(state.conversations.every((c) => c.unreadMessageCount === 0)).toBe(true)
  })

  it('clears the unread count when a room is read', () => {
    let state = receive(loaded(directWithBob), message('m1', 'room-bob', '2026-12-01T10:00:00Z'))
    state = chatReducer(state, { type: 'roomRead', roomId: 'room-bob' })

    expect(state.conversations[0].unreadMessageCount).toBe(0)
  })

  it('turns a selected contact into its new direct room on the first message', () => {
    let state = chatReducer(loaded(group, contactCarol), { type: 'conversationSelected', key: `contact:${CAROL}` })
    state = chatReducer(state, { type: 'directRoomCreated', contactUserId: CAROL, roomId: 'room-carol' })

    expect(state.conversations[0].roomId).toBe('room-carol')
    expect(state.selectedKey).toBe('room-carol')
    expect(selectedConversation(state)?.users[0].name).toBe('carol')
  })

  it('keeps a selected contact selected when a reloaded list shows its new room', () => {
    let state = chatReducer(loaded(contactCarol), { type: 'conversationSelected', key: `contact:${CAROL}` })
    state = chatReducer(state, {
      type: 'conversationsLoaded',
      conversations: [{ ...contactCarol, roomId: 'room-carol', lastMessageAt: '2026-12-01T10:00:00Z' }],
    })

    expect(state.selectedKey).toBe('room-carol')
  })
})
