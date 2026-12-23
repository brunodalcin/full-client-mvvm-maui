# Glossary

The words this project uses, in the code, the API and the screens. If a name here and a name in the code
differ, one of them is wrong.

**Client**: a person the team sells to. Identified by email, which no two current clients share.

**Lead**: a client who has not bought yet. Everyone starts here and nobody returns.

**Active**: a client being served.

**Inactive**: a client no longer served. Can be reactivated. Has no pending follow-ups and gets no new ones.

**Archive**: what replaces deletion. The client leaves every list and cannot be changed, pending follow-ups
are cancelled, the history stays and the email becomes free again. There is no way back in the app.

**Interaction**: something that happened with a client: a call, an email, a meeting or a note. Never edited
or removed.

**Timeline**: a client's interactions, newest first.

**Follow-up**: a promise to get back to a client by a day, with one person responsible. It is *pending* until
someone completes it or the client's status cancels it.

**Overdue**: a pending follow-up whose day has passed. Worked out from today's date, never stored. A
follow-up due today is on time.

**Today**: the current day in the team's time zone (`Business:TimeZone`), not the server's.

**Import**: adding many clients from a CSV file. All rows or none.

**Preview**: checking an import file without saving anything.

**Agent**: a user who does the daily work. Sees every client.

**Admin**: an agent who can also archive and import.
