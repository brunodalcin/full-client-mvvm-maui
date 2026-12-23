# 1. An API between the app and the database

The first version of the app connected to PostgreSQL directly. That put the database password inside
every installed copy, and on a phone `localhost` is the phone, so it only worked on a developer's desktop.

The app now talks to an ASP.NET Core API, and only the API knows the database.

**Consequences.** Credentials stay on the server, permissions can be enforced, and the rules live in one
place for every client. The cost is one more thing to run, which `docker compose up` hides in development.
It stays a single deployable: nothing here needs independent scaling, so there are no microservices.
