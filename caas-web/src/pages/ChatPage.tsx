import type { CaasApi } from '../api/caasApi'
import type { CurrentUser } from '../api/types'
import { ConversationList } from '../components/ConversationList'
import { MessageComposer } from '../components/MessageComposer'
import { MessageList } from '../components/MessageList'
import { conversationTitle } from '../chat/format'
import { useChat } from '../chat/useChat'

interface ChatPageProps {
  api: CaasApi
  user: CurrentUser
  onLogout(): void
}

const STATUS_LABEL = {
  connecting: 'Connecting…',
  connected: 'Online',
  reconnecting: 'Reconnecting…',
  disconnected: 'Offline',
} as const

export function ChatPage({ api, user, onLogout }: ChatPageProps) {
  const chat = useChat(api, user.id)
  const { conversation } = chat

  return (
    <div className="chat">
      <aside className="sidebar">
        <header className="sidebar-header">
          <div>
            <strong>{user.userName}</strong>
            <span className="muted small">{user.organizationName}</span>
          </div>
          <button className="link" onClick={onLogout}>
            Log out
          </button>
        </header>
        <div className={`status status-${chat.status}`}>{STATUS_LABEL[chat.status]}</div>
        <ConversationList conversations={chat.conversations} selectedKey={chat.selectedKey} onSelect={chat.select} />
      </aside>

      <main className="room">
        {chat.error && (
          <div className="banner error" role="alert">
            {chat.error}
            <button className="link" onClick={chat.dismissError}>
              Dismiss
            </button>
          </div>
        )}
        {conversation ? (
          <>
            <header className="room-header">
              <h2>{conversationTitle(conversation)}</h2>
              <span className="muted small">
                {conversation.type === 'Group'
                  ? `${conversation.users.length + 1} members`
                  : conversation.roomId
                    ? 'Direct message'
                    : 'Send a message to start the conversation'}
              </span>
            </header>
            <MessageList messages={chat.messages} currentUserId={user.id} />
            <MessageComposer
              key={chat.selectedKey}
              disabled={conversation.isArchived || chat.status !== 'connected'}
              placeholder={conversation.isArchived ? 'This conversation is read-only' : 'Type a message'}
              onSend={chat.send}
            />
          </>
        ) : (
          <p className="empty muted">Select a conversation to start chatting.</p>
        )}
      </main>
    </div>
  )
}
