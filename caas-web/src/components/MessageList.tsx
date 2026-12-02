import { useEffect, useRef } from 'react'
import type { ChatMessage } from '../api/types'
import { formatTimestamp } from '../chat/format'

interface MessageListProps {
  messages: ChatMessage[]
  currentUserId: string
}

export function MessageList({ messages, currentUserId }: MessageListProps) {
  const endRef = useRef<HTMLDivElement>(null)

  useEffect(() => {
    endRef.current?.scrollIntoView({ block: 'end' })
  }, [messages])

  return (
    <div className="messages" role="log" aria-live="polite">
      {messages.length === 0 && <p className="empty muted">No messages yet. Say hello!</p>}
      {messages.map((message) => {
        const mine = message.senderUserId === currentUserId
        return (
          <div key={message.messageId} className={`message${mine ? ' mine' : ''}`}>
            {!mine && <span className="message-sender">{message.senderUserName}</span>}
            <span className="message-content">{message.content}</span>
            <time className="message-time" dateTime={message.sentAt}>
              {formatTimestamp(message.sentAt)}
            </time>
          </div>
        )
      })}
      <div ref={endRef} />
    </div>
  )
}
