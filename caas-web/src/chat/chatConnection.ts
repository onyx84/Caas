import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr'
import type { ChatMessage, SendMessageResult } from '../api/types'

export type ConnectionStatus = 'connecting' | 'connected' | 'reconnecting' | 'disconnected'

export interface ChatConnectionHandlers {
  onMessage(message: ChatMessage): void
  onStatusChange(status: ConnectionStatus): void
  /** Fired after an automatic reconnect: anything sent while the connection was down must be synced. */
  onReconnected(): void
}

export interface ChatConnection {
  start(): Promise<void>
  stop(): Promise<void>
  sendMessage(roomId: string, content: string): Promise<SendMessageResult>
  /** The first message to a contact creates the direct room; the result carries its id. */
  sendDirectMessage(recipientUserId: string, content: string): Promise<SendMessageResult>
  /** Messages after the given id (or the latest page when null), oldest first. */
  syncMessages(roomId: string, afterMessageId: string | null): Promise<ChatMessage[]>
}

/** Thin typed wrapper over the /hubs/chat SignalR hub (see ChatHub.cs). */
export function createChatConnection(
  baseUrl: string,
  getAccessToken: () => Promise<string | null>,
  handlers: ChatConnectionHandlers,
): ChatConnection {
  const connection = new HubConnectionBuilder()
    .withUrl(`${baseUrl}/hubs/chat`, { accessTokenFactory: async () => (await getAccessToken()) ?? '' })
    .withAutomaticReconnect()
    .configureLogging(LogLevel.Warning)
    .build()

  connection.on('MessageReceived', handlers.onMessage)
  connection.onreconnecting(() => handlers.onStatusChange('reconnecting'))
  connection.onreconnected(() => {
    handlers.onStatusChange('connected')
    handlers.onReconnected()
  })
  connection.onclose(() => handlers.onStatusChange('disconnected'))

  return {
    async start() {
      handlers.onStatusChange('connecting')
      await connection.start()
      handlers.onStatusChange('connected')
    },
    stop: () => connection.stop(),
    sendMessage: (roomId, content) => connection.invoke<SendMessageResult>('SendMessage', roomId, content),
    sendDirectMessage: (recipientUserId, content) =>
      connection.invoke<SendMessageResult>('SendDirectMessage', recipientUserId, content),
    syncMessages: (roomId, afterMessageId) => connection.invoke<ChatMessage[]>('SyncMessages', roomId, afterMessageId),
  }
}
