import type { Conversation } from '../api/types'
import { conversationKey } from '../chat/chatState'
import { conversationTitle, formatTimestamp, initials } from '../chat/format'

interface ConversationListProps {
  conversations: Conversation[]
  selectedKey: string | null
  onSelect(key: string): void
}

export function ConversationList({ conversations, selectedKey, onSelect }: ConversationListProps) {
  if (conversations.length === 0) return <p className="empty muted">No conversations yet.</p>

  return (
    <ul className="conversations">
      {conversations.map((conversation) => {
        const key = conversationKey(conversation)
        const title = conversationTitle(conversation)
        return (
          <li key={key}>
            <button
              className={`conversation${key === selectedKey ? ' selected' : ''}`}
              onClick={() => onSelect(key)}
              aria-current={key === selectedKey}
            >
              <span className={`avatar ${conversation.type === 'Group' ? 'group' : ''}`}>{initials(title)}</span>
              <span className="conversation-body">
                <span className="conversation-title">{title}</span>
                <span className="conversation-meta muted">
                  {conversation.type === 'Group' ? 'Group' : conversation.roomId ? 'Direct' : 'New contact'}
                  {conversation.isArchived && ' · read-only'}
                </span>
              </span>
              <span className="conversation-side">
                {conversation.lastMessageAt && (
                  <span className="muted small">{formatTimestamp(conversation.lastMessageAt)}</span>
                )}
                {conversation.unreadMessageCount > 0 && (
                  <span className="badge" aria-label={`${conversation.unreadMessageCount} unread`}>
                    {conversation.unreadMessageCount}
                  </span>
                )}
              </span>
            </button>
          </li>
        )
      })}
    </ul>
  )
}
