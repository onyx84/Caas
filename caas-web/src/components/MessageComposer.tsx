import { useState, type FormEvent } from 'react'

/** Matches ChatMessage.MaxContentLength on the server. */
const MAX_CONTENT_LENGTH = 4000

interface MessageComposerProps {
  disabled: boolean
  placeholder: string
  /** Resolves to a rejection reason, or null when the message was accepted. */
  onSend(content: string): Promise<string | null>
}

export function MessageComposer({ disabled, placeholder, onSend }: MessageComposerProps) {
  const [content, setContent] = useState('')
  const [sending, setSending] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const canSend = !disabled && !sending && content.trim().length > 0

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    if (!canSend) return
    setSending(true)
    setError(null)
    try {
      const rejection = await onSend(content)
      if (rejection) setError(rejection)
      else setContent('')
    } catch {
      setError('Message could not be sent. Check your connection.')
    } finally {
      setSending(false)
    }
  }

  return (
    <form className="composer" onSubmit={submit}>
      {error && (
        <p className="error" role="alert">
          {error}
        </p>
      )}
      <div className="composer-row">
        <input
          aria-label="Message"
          value={content}
          onChange={(event) => setContent(event.target.value)}
          placeholder={placeholder}
          maxLength={MAX_CONTENT_LENGTH}
          disabled={disabled}
        />
        <button type="submit" disabled={!canSend}>
          Send
        </button>
      </div>
    </form>
  )
}
