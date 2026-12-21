# Release checklist

Filled by the orchestrator from every slice's report: new settings, tables, routes, packages, steps. S30 turns it into the
order an operator follows.

## Settings to provide
Connection string, Authentik authority, client id and secret, Data Protection certificate, known networks of Traefik
(`docs/bootstrap.md`, Settings).

## Per slice

- **S01:** table `flint_blobs`; route `/files/{token}` (anonymous, by capability); 12 packages, all MIT or Apache-2.0.
