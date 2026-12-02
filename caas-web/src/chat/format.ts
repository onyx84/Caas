import type { Conversation } from '../api/types'

/** Group name, or the other participants' names for a direct conversation. */
export const conversationTitle = (conversation: Conversation) =>
  conversation.name ?? conversation.users.map((user) => user.name).join(', ')

export const initials = (title: string) => title.trim().slice(0, 1).toUpperCase() || '?'

/** Time for today's messages, otherwise the date. */
export function formatTimestamp(iso: string, now = new Date()) {
  const date = new Date(iso)
  return date.toDateString() === now.toDateString()
    ? date.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' })
    : date.toLocaleDateString([], { month: 'short', day: 'numeric' })
}
