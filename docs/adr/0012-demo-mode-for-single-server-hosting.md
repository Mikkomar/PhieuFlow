# ADR 0012: Demo mode for single-server hosting

Date: 2026-12-21

## Status

Accepted

## Context

The two UIs should run on a small Linux server as a public demo. Visitors must not be
able to add or change stored data. The full system also needs the Hub, SQL Server,
Keycloak and RabbitMQ, and the server does not have the resources for them.

Neither UI works without the Hub. The form-builder reads and writes through it, the
form-filler reads published forms from it, and every call needs a Keycloak token.

## Decision

- **One setting, `UseDemoMode`, selects the integrations at startup.** It is off by
  default. Each UI has one extension method that registers either the real clients or
  the in-memory stand-ins behind the same interfaces (`IHubFormsClient`,
  `ISubmissionPublisher`).
- **The form-builder stand-in is scoped to the circuit.** Each visitor has a private
  copy of the sample forms. It follows the Hub's rules for revisions, version forks,
  publishing and deletion, and reuses `FormPublishValidator`.
- **The form-filler stand-in validates and then discards a submission.** The page says
  that the response was not saved.
- **The sample data is in `PhieuFlow.Demo`, as DTOs.** The seed service builds database
  entities, which the UIs must not depend on.
- **The form-builder does not prerender in demo mode.** A prerender has its own scope,
  so a form created there is gone before the circuit opens.
- **Docker Compose runs the two containers.** ADR 0004 still names Kubernetes as the
  target for the full system.

## Consequences

- The demo cannot change stored data, because it has no connection to any.
- The demo does not show the Hub, the queue or service authentication.
- The two UIs do not share state. A form published in one does not appear in the other.
- The stand-in repeats the Hub's versioning rules. A change to those rules must be made
  in both places.
