# 2. EF Core for the domain, Dapper for the dashboard

Changing a client means loading it with its follow-ups, applying rules and saving everything together. EF
Core does that well, along with migrations and optimistic concurrency through PostgreSQL's `xmin`.

The dashboard is the opposite: five aggregated results, no rules, no changes. Written by hand it is one round
trip with SQL that can be pasted into `psql` and explained.

So writes and simple reads use EF Core, and only the dashboard uses Dapper, on the same connection.

**Consequences.** "Overdue" is expressed twice: in `FollowUp.IsOverdue` and in the dashboard's SQL. A test
checks that both give the same answer for the same follow-up.
