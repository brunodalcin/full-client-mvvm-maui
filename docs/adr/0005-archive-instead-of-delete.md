# 5. Archiving instead of deleting

Deleting a client would take the history with it, or leave interactions pointing at nobody.

The delete endpoint sets `archived_at`. A global query filter hides archived clients from every EF Core
query, and the unique index on email covers only the ones that are not archived.

**Consequences.** Handwritten SQL has to filter by itself, and the dashboard does. Archived personal data is
still stored, so a request for erasure would need a separate operation that this project does not have.
