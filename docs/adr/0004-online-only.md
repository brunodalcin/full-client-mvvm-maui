# 4. The app needs a connection

Working offline would need a local database, a queue of pending changes and a policy for conflicts: roughly
a second application. This is a tool for a team that is online while working.

The app handles a bad connection instead of the absence of one: reads are repeated automatically, failures
offer "Try again", typed text survives a failed save, and being offline at launch does not sign the user out.
Writes are never repeated automatically, because a lost answer does not mean a lost request.

**Consequences.** Nothing can be done without a connection. Adding it later would start with idempotency
keys on writes.
