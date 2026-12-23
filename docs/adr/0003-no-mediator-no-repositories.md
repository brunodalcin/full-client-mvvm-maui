# 3. No mediator and no repositories

A common .NET template adds MediatR, a repository per entity and a project per layer. Here each endpoint
would become a request, a handler, a repository interface and its only implementation, all to reach the
same three lines.

Endpoints use the `DbContext` directly and are grouped by feature. The rules are in the domain types, which
is where the complexity is. An interface is added when there are two real implementations: `IClientHubApi`
and the platform services have one for the app and one for the tests.

**Consequences.** Less to read and fewer files per change. The API is tested over HTTP against a real
PostgreSQL instead of with mocked repositories, which also covers the SQL, the mapping and the permissions.
If the same operation is ever needed outside HTTP, it has to be extracted from the endpoint then.
