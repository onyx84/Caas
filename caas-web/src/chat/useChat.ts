import { useCallback, useEffect, useReducer, useRef, useState } from 'react'
import type { CaasApi } from '../api/caasApi'
import type { ChatMessage } from '../api/types'
import { createChatConnection, type ChatConnection, type ConnectionStatus } from './chatConnection'
import { chatReducer, hasRoom, initialChatState, selectedConversation, selectedRoomId } from './chatState'

/**
 * Wires the API and the SignalR connection to the chat state:
 * loads conversations, loads and marks rooms read as they are opened, applies live messages, and catches up after a reconnect.
 */
export function useChat(api: CaasApi, currentUserId: string) {
  const [state, dispatch] = useReducer(chatReducer, initialChatState)
  const [status, setStatus] = useState<ConnectionStatus>('connecting')
  const [error, setError] = useState<string | null>(null)
  const connectionRef = useRef<ChatConnection | null>(null)
  // Connection callbacks outlive renders; they read the latest state through this ref.
  const stateRef = useRef(state)
  useEffect(() => {
    stateRef.current = state
  }, [state])

  const reportError = useCallback((reason: unknown) => {
    setError(reason instanceof Error ? reason.message : String(reason))
  }, [])

  const reloadConversations = useCallback(
    () => api.conversations().then((conversations) => dispatch({ type: 'conversationsLoaded', conversations }), reportError),
    [api, reportError],
  )

  const markRead = useCallback(
    (roomId: string) => {
      dispatch({ type: 'roomRead', roomId })
      api.markRoomRead(roomId).catch(reportError)
    },
    [api, reportError],
  )

  useEffect(() => {
    const onMessage = (message: ChatMessage) => {
      const current = stateRef.current
      dispatch({ type: 'messageReceived', message, currentUserId })
      // A room we don't know yet (e.g. someone just messaged us for the first time): fetch its details.
      if (!hasRoom(current, message.chatRoomId)) void reloadConversations()
      else if (selectedRoomId(current) === message.chatRoomId && message.senderUserId !== currentUserId)
        markRead(message.chatRoomId)
    }

    const onReconnected = async () => {
      await reloadConversations()
      const roomId = selectedRoomId(stateRef.current)
      if (!roomId || !connectionRef.current) return
      const known = stateRef.current.messagesByRoom[roomId] ?? []
      const missed = await connectionRef.current.syncMessages(roomId, known[known.length - 1]?.messageId ?? null)
      dispatch({ type: 'messagesLoaded', roomId, messages: missed })
    }

    const connection = createChatConnection(api.baseUrl, api.session.getAccessToken, {
      onMessage,
      onStatusChange: setStatus,
      onReconnected: () => void onReconnected().catch(reportError),
    })
    connectionRef.current = connection

    let disposed = false
    void reloadConversations()
    connection.start().catch((reason) => {
      if (!disposed) reportError(reason)
    })

    return () => {
      disposed = true
      connectionRef.current = null
      void connection.stop()
    }
  }, [api, currentUserId, markRead, reloadConversations, reportError])

  const openRoomId = selectedRoomId(state)
  useEffect(() => {
    if (!openRoomId) return
    api
      .roomMessages(openRoomId)
      .then((messages) => dispatch({ type: 'messagesLoaded', roomId: openRoomId, messages }))
      .then(() => markRead(openRoomId))
      .catch(reportError)
  }, [api, openRoomId, markRead, reportError])

  const select = useCallback((key: string) => dispatch({ type: 'conversationSelected', key }), [])

  /** Sends to the open conversation. Resolves to the server's rejection reason, or null when accepted. */
  const send = useCallback(async (content: string): Promise<string | null> => {
    const conversation = selectedConversation(stateRef.current)
    const connection = connectionRef.current
    if (!conversation || !connection) return 'Not connected.'

    if (conversation.roomId) return (await connection.sendMessage(conversation.roomId, content)).error

    const contactUserId = conversation.users[0].userId
    const result = await connection.sendDirectMessage(contactUserId, content)
    if (result.chatRoomId) dispatch({ type: 'directRoomCreated', contactUserId, roomId: result.chatRoomId })
    return result.error
  }, [])

  const conversation = selectedConversation(state)
  return {
    conversations: state.conversations,
    selectedKey: state.selectedKey,
    conversation,
    messages: conversation?.roomId ? (state.messagesByRoom[conversation.roomId] ?? []) : [],
    status,
    error,
    dismissError: () => setError(null),
    select,
    send,
  }
}
