# 0004. Asynchronous send pipeline over RabbitMQ, idempotent by message id

- **Status:** Accepted
- **Date:** 2026-11-27
- **Related:** [0009](0009-persist-then-broadcast-at-least-once.md)

## Context
Sending must stay fast for the sender and keep working across several server instances, while each message is stored exactly once.

## Decision
- The send handler validates and publishes `ChatMessageSent` to the durable topic exchange `caas.chat` (routing key `chat.message.sent`); the queue `caas.chat.messages` is bound with `chat.#`. Topology is declared by one shared `RabbitMqConnection`.
- Publishes use publisher confirms. A generic `QueueProcessor<TMessage>` consumes and dispatches to a scoped `IMessageHandler<TMessage>`; competing consumers mean one instance handles each message.
- The message id is generated at send time (UUIDv7), so redelivery is detected and the insert is skipped.
- A failed message is requeued once; failing again (or a malformed payload) drops it so it cannot block the queue.

## Options considered
- **Queue between send and persist** — fast sends, natural load levelling, works across instances.
- **Write to the database synchronously in the hub** — simpler, but couples send latency to the database and complicates scale-out.

## Consequences
- Delivery is at-least-once; consumers must be idempotent.
- Dropped messages are only logged — a dead-letter queue is a known follow-up.
