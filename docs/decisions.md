# Design decisions

Each entry gives the choice, the alternatives and the reason.

## 1. One address for the API and the front end

- **Choice:** in production the API will serve the built front end. In development, Vite forwards API calls.
- **Alternatives:** host the front end separately and allow cross-origin requests.
- **Reason:** the browser sees one site, so login cookies stay simple and there is one app to host.

## 2. The health check tests the database

- **Choice:** `/health` returns 200 only if the API can connect to PostgreSQL, otherwise 503.
- **Alternatives:** report only that the API process is running.
- **Reason:** the app cannot do anything useful without its database. The response says only "Healthy" or "Unhealthy", so it reveals no details publicly.

## 3. Integration tests use a real PostgreSQL container

- **Choice:** Testcontainers starts a temporary PostgreSQL for the tests, with the same major version as local development.
- **Alternatives:** EF Core's in-memory provider, SQLite, or a shared test database.
- **Reason:** other databases behave differently from PostgreSQL, and a shared one lets old data affect results.

## 4. PostgreSQL 18

- **Choice:** version 18.
- **Alternatives:** version 19, which has only its first release.
- **Reason:** 18 has had several fix releases and is supported until November 2030.

## 5. The database enforces the most important data rules

- **Choice:** PostgreSQL itself rejects an internal note written by a customer, a staff message without an author, and a closing time that doesn't match the status.
- **Alternatives:** check these rules only in the API code.
- **Reason:** a mistake in the code then causes an error instead of storing wrong data. The rules for changing status stay in the API, because they depend on the previous status.

## 6. Only the hash of a private link is stored

- **Choice:** store a SHA-256 hash of the customer's link token.
- **Alternatives:** store the token itself, or use a slow password hash.
- **Reason:** someone who sees the database cannot open customers' tickets. Tokens will be long and random, so they cannot be guessed and a slow hash adds nothing. The cost is that a lost link cannot be recovered, only replaced.

## 7. `UnansweredSince` is stored on the ticket

- **Choice:** save when the customer began waiting, and clear it when staff reply.
- **Alternatives:** work it out from the messages each time the list is shown.
- **Reason:** "oldest unanswered first" becomes a simple sort on an indexed column. The cost is that every new message must keep it correct.

## 8. The second of two conflicting edits fails

- **Choice:** use PostgreSQL's built-in row version (`xmin`) to detect that a ticket changed since it was loaded.
- **Alternatives:** let the last save win, or lock the ticket while someone edits it.
- **Reason:** no agent silently overwrites another's change, and no one is blocked by a forgotten lock.

## 9. Role is a column on the user

- **Choice:** one `Role` column, with ASP.NET Core Identity's separate role tables left out.
- **Alternatives:** Identity's role tables.
- **Reason:** each user has exactly one of two fixed roles.

## 10. Migrations are a separate step

- **Choice:** the app never changes the database structure when it starts. Only the local seed command applies migrations by itself.
- **Alternatives:** apply migrations at every start.
- **Reason:** in production, a backup and a review must come before a change to the tables.

## 11. Status rules live in one plain class

- **Choice:** `StatusRules` has no database or web code. Any code that changes a status must ask it first.
- **Alternatives:** check the rules inside each endpoint, use a state machine library, or use a database trigger.
- **Reason:** the rules can be read in one place and tested in milliseconds. There are only seven allowed changes, so a library would add more than it saves.
- **Detail:** changing a status to itself is not a change, so it is refused and never recorded in the history.

## 12. Customers get their own response types

- **Choice:** the public API returns types that contain only what a customer may see, and the database query leaves internal notes out.
- **Alternatives:** return the ticket entity and hide the private fields.
- **Reason:** a field added to the ticket later stays private unless someone adds it here on purpose. A test compares the exact list of fields.

## 13. A customer's reply locks the ticket

- **Choice:** lock the ticket's database row for the moment it takes to save a customer's reply.
- **Alternatives:** use the conflict check from entry 8 and ask the customer to send again.
- **Reason:** a customer should not lose a message because an agent changed the ticket at the same time. The conflict check still protects edits by staff.

## 14. Request limits are counted per network address

- **Choice:** each address can open 10 tickets in 10 minutes, send 10 replies a minute and view 60 times a minute. IPv6 addresses are grouped by their /64 range.
- **Alternatives:** a CAPTCHA, or stricter limits.
- **Reason:** this stops simple flooding with nothing extra for customers to do. Many phones can share one address on a mobile network, so stricter limits would block real customers.
- **Limitation:** the counts are kept in memory, so they restart with the app. Behind a hosting provider's proxy, the app must be told to trust the proxy's address header, or all customers will share one limit.

## 15. ASP.NET Core's request log is turned off

- **Choice:** turn off the log category that records each request's address.
- **Alternatives:** keep it and remove the token from each line.
- **Reason:** the address of a customer's ticket contains their private token. A hosting provider may keep its own request log, which must be checked before deploying.

## 16. Staff log in with a cookie that is checked on every request

- **Choice:** an HTTP-only, same-site cookie that ends after 12 hours without use. Each request reads the user from the database again.
- **Alternatives:** a token kept by the page's scripts, or trusting the cookie until it ends.
- **Reason:** scripts cannot steal the cookie, and disabling an agent or changing a role or password takes effect on the next request. The cost is one small query per request.

## 17. Changes need a CSRF token

- **Choice:** login and `GET /api/auth/me` return a token, which the front end sends in the `X-CSRF-Token` header with every change.
- **Alternatives:** rely only on the same-site cookie.
- **Reason:** the same-site setting already blocks most forged requests, and the token still protects where it doesn't. Login itself needs no token, because it accepts only JSON, which another website cannot send here.

## 18. Every controller needs a login unless marked otherwise

- **Choice:** login is the default, and public endpoints are marked `[AllowAnonymous]`.
- **Alternatives:** mark each staff endpoint as protected.
- **Reason:** forgetting the mark then blocks an endpoint instead of exposing it. A test compares the exact list of public endpoints.

## 19. A refused login never says why

- **Choice:** the same answer for a wrong password, an unknown email, a disabled user and a locked account. Ten wrong passwords lock an account for five minutes.
- **Alternatives:** a specific message for each case.
- **Reason:** specific messages reveal which emails have accounts. The cost is that someone could lock an agent out on purpose for a few minutes.

## 20. Passwords need 12 characters and nothing else

- **Choice:** a minimum length, with no rules about digits or symbols. Temporary passwords are random and must be replaced at the first login.
- **Alternatives:** shorter passwords with required character types.
- **Reason:** length protects better, and such rules lead to predictable passwords.

## 21. Login keys are kept in the database

- **Choice:** store the keys that protect login cookies in PostgreSQL, without extra encryption.
- **Alternatives:** files on the server, or a separate key service.
- **Reason:** staff stay logged in when the app restarts, on any host. The cost is that someone who can read the database or a backup could forge a login, so both must be kept private. Encrypting the keys can be reconsidered when choosing a host.

## 22. Every staff change says which version of the ticket it is based on

- **Choice:** the request carries the version the agent was looking at, and is refused if the ticket has changed since. This includes replies and notes.
- **Alternatives:** check only edits, and always accept replies.
- **Reason:** if a customer writes while an agent is typing, accepting the reply would mark a message as answered that the agent never saw. The front end must keep the agent's text when this happens.

## 23. "Send and wait for customer" is one request

- **Choice:** a reply can also move the ticket to Waiting for customer, passing through In progress when the rules need it. Both steps appear in the history.
- **Alternatives:** two requests, or changing the status after every reply.
- **Reason:** agents don't have to remember a second step, the status rules still hold, and a failure cannot leave only half of it done.

## 24. A ticket leaves the waiting line when nobody owes a reply

- **Choice:** `UnansweredSince` is cleared by a staff reply, and also when staff set Waiting for customer, Resolved or Closed.
- **Alternatives:** clear it only when staff write a reply.
- **Reason:** staff sometimes answer by phone. Otherwise a ticket resolved that way would stay at the top of the list for good.

## 25. Replacing a private link is recorded

- **Choice:** staff can create a new link for an open ticket. The old one stops working at once, and the history shows who did it.
- **Alternatives:** keep both links working, or leave it out of the history.
- **Reason:** a lost link may be in the wrong hands, and an agent should be able to see why a customer's old link stopped working.

## 26. The API sends the statuses a ticket can move to

- **Choice:** ticket details include `nextStatuses`, worked out from the status rules.
- **Alternatives:** repeat the rules in the front end.
- **Reason:** the rules stay in one place, and the screen cannot offer a change that the API would refuse.

## 27. Agents get their own small list of names

- **Choice:** `GET /api/users/assignees` returns only the names of active staff. Everything else under `/api/users` is for admins.
- **Alternatives:** one user list that hides some fields from agents.
- **Reason:** agents need names to assign tickets, but not emails or roles. Separate endpoints cannot leak a field by mistake.

## 28. The last active admin is protected

- **Choice:** the last active admin cannot be disabled or made an agent. The active admins are locked in the database while such a change is saved.
- **Alternatives:** check without a lock.
- **Reason:** without the lock, two admins could disable each other at the same moment and leave nobody in charge.

## 29. A forgotten password is replaced by a temporary one

- **Choice:** an admin can reset any user's password. If the only admin forgets theirs, `--reset-password` does the same from the server.
- **Alternatives:** a "forgot password" page that sends an email.
- **Reason:** this version sends no emails, and a command on the server adds nothing to the website that could be attacked. Whoever can run it can already read the database.

## 30. One table lists who may do what

- **Choice:** a test tries every endpoint as an anonymous visitor, a customer, an agent and an admin, and fails if an endpoint is missing from its table.
- **Alternatives:** permission tests next to each feature.
- **Reason:** a new endpoint cannot be added without deciding who may use it.

## 31. The front end uses few libraries

- **Choice:** React and React Router only. Styles are plain CSS, the interface text is one typed file, and requests use the browser's own `fetch`.
- **Alternatives:** a component library, a translation library and a library for loading data.
- **Reason:** the app has few screens, and I can explain every part of it. A component library would also need extra care for right-to-left text.

## 32. Styles follow the reading direction

- **Choice:** CSS uses "start" and "end" instead of "left" and "right", and is written for phones first.
- **Alternatives:** separate styles for right-to-left.
- **Reason:** the same styles will work when English is added.

## 33. Pages hide what a user may not do, and the API decides

- **Choice:** staff pages send visitors to login and show agents a "no permission" page, but every check is repeated by the API.
- **Alternatives:** rely on the front end.
- **Reason:** code in the browser can be changed by anyone, so there it is only a convenience.

## 34. Errors are explained in our own words

- **Choice:** one function turns each kind of error into a Hebrew sentence. The API's English messages are never shown.
- **Alternatives:** translate the messages in the API.
- **Reason:** the text stays in one language file, and the API doesn't depend on the interface language.

## 35. Customers' addresses are kept from other websites

- **Choice:** pages tell the browser never to send their address to other sites, and ask search engines not to list them.
- **Alternatives:** the browser's default behaviour.
- **Reason:** a customer's address contains their private token.

## 36. The confirmation page gets the private link through the browser's history

- **Choice:** after sending the form, the token is passed to the confirmation page in the history entry, not in the address. The form is removed from the history.
- **Alternatives:** put the token in the confirmation page's address, or keep it in the browser's storage.
- **Reason:** reloading the page still shows the link, "back" cannot send the form twice, and no copy of the token is left in storage.

## 37. The customer's page updates when they come back to it

- **Choice:** the ticket is loaded again whenever its tab becomes visible.
- **Alternatives:** update only when the page is reloaded, or ask the server every few seconds.
- **Reason:** this version sends no messages, and phones keep old tabs open for days. Without this, a customer could look at an old page and think there is no answer.

## 38. Forms are checked in the browser and again by the API

- **Choice:** the browser explains mistakes in Hebrew before sending. The API stays the one that decides.
- **Alternatives:** show only the API's errors.
- **Reason:** customers see what is wrong at once. The limits are written in both places, so a change must be made in both.

## 39. The list's filters live in the page address

- **Choice:** filters, search and page number are part of the address of the ticket list.
- **Alternatives:** keep them in the page's memory.
- **Reason:** "back" returns to the same list, and a filtered list can be saved or sent to a colleague.
- **Note:** a search for a customer's name is then also in the address and the browser's history, so shared computers need care.

## 40. An agent never loses a reply they are writing

- **Choice:** text that wasn't sent is kept in the page's memory for each user and ticket. It survives a conflict, an expired login and going back to the list, but not closing the tab.
- **Alternatives:** keep it in the browser's storage, or don't keep it.
- **Reason:** a refused reply must not cost the agent their work. Text about customers should not stay on a computer after the tab is closed.

## 41. Replies and internal notes look different while writing

- **Choice:** the box turns yellow for a note, says who will see the text, and has its own button. Saved notes have the same colour.
- **Alternatives:** a checkbox.
- **Reason:** sending an internal note to a customer by mistake cannot be undone.

## 42. Actions that cannot be undone ask first

- **Choice:** closing or deleting a ticket, replacing a link, disabling a user and resetting a password open a dialog that says what will happen. "Cancel" is selected first.
- **Alternatives:** ask before every change.
- **Reason:** people stop reading questions that appear too often. Other changes are easy to reverse and are in the history.

## 43. The app is one Docker image

- **Choice:** the image contains the API and the built front end, and runs without administrator rights.
- **Alternatives:** separate images, or installing the parts on a server.
- **Reason:** what is tested is exactly what runs online, and most hosting providers accept it. The image is built in stages, so the build tools are not part of it.

## 44. The browser is told what a page may load

- **Choice:** every answer carries a content security policy that allows scripts, styles and images only from the app itself, and forbids showing the app inside another site.
- **Alternatives:** rely only on React, which already shows user text as plain text.
- **Reason:** it is a second line of defence. If a mistake ever let a customer's text into a page as code, the browser would refuse to run it.

## 45. The one-command setup runs in development mode

- **Choice:** `docker compose up` uses the development environment, with sample data and logins without HTTPS.
- **Alternatives:** production settings, with a certificate for the local computer.
- **Reason:** it is meant for trying the app. In production, login works only over HTTPS and sample data is refused.

## 46. Phone numbers have exactly 10 digits, and emails are in English letters

- **Choice:** a phone number must have 10 digits and start with 0. The form turns `+972` into `0`. An email needs English letters and a domain with a dot. The form checks a field when the customer leaves it, and the API checks everything again.
- **Alternatives:** accept any length and any letters.
- **Reason:** the phone number is how staff tell a customer about an answer, so a missing digit means they cannot be reached.
- **Cost:** landlines such as 03-1234567 have 9 digits and are refused, and so are foreign numbers. Customers must give a mobile number, or a 10-digit number that starts with 07.
