# A6. Web pages on the new server

The web application (`src/ifc-web/BimPlatform.Viewer`) works with the server of A1–A5. It is served by the server under `/viewer/`. The static build (local files only) stays.
The tests use a real browser, the real server and a real database. They use only what a user sees: addresses, roles, names and texts. Names below are the English ones.

## General
1. All pages exist in Vietnamese and English. A button named `English` or `Tiếng Việt` switches on every page, also on the sign-in page; the choice survives a reload. Without a choice the browser language decides: Vietnamese for `vi`, else English. `<html lang>` is `vi` or `en`. No page mixes the two languages, apart from names and texts that users entered.
2. Addresses (behind `#`):

| Address | Page |
|---|---|
| `/login` | Sign-in |
| `/projects` | Projects |
| `/projects/{projectId}` | Models of a project |
| `/projects/{projectId}/members` | Members of a project |
| `/projects/{projectId}/models/{modelId}` | Versions of a model |
| `/projects/{projectId}/models/{modelId}/versions/{versionId}` | 3D view of a version |
| `/users` | Accounts, administrators only |
| `/account` | Own password and devices |
| `/local-viewer` | Local file, no sign-in |

   Every address works when it is opened directly, reloaded, or reached with the back button. Any other address leads to `/projects`.
3. Every page has exactly one level-1 heading. On the pages of a project it contains the name of the project, on those of a model or version the name of the model. A page of a project has a link to the projects, a page of a model one to its project, the 3D view one to the versions.
4. While data is on its way, the page shows that it is loading and never an "empty" text. When loading fails, an element with role `alert` says so and a button `Try again` loads again without a reload of the page.
5. Errors are shown in an element with role `alert`, in the chosen language, as a sentence for the user. They never show a status code, JSON or the name of a class. What the user typed stays in the form after an error. A field that the server refuses (422) is named in the message or marked at the field.
6. A button that sends something cannot send it twice while the first request is on its way.
7. Texts from users (names, notes, descriptions, file names, property values) are always shown as text, never as HTML.
8. Deleting anything asks first, in a dialog with role `dialog` or `alertdialog` that names the thing, with the buttons `Delete` and `Cancel`. `Cancel` and Escape change nothing. (For a member and a device the button is `Remove`.)
9. No password, session or token is stored in `localStorage`, `sessionStorage`, the address or the console. The old entries `bim_token` and `bim_userId` are deleted at the start.

## Sign-in
10. Fields `User name` and `Password`, button `Sign in`. Afterwards the page that was asked for opens, else `/projects`. An address outside of the application is never opened.
11. A wrong sign-in gives one message for all cases of A2.13. It also mentions that too many failed tries lock the account for a while.
12. Without a session every page except `/login` and `/local-viewer` leads to `/login`. With a session `/login` leads to `/projects`. The content of a protected page is never visible before the session is checked.
13. When the session ends while a page is open, the next request leads to `/login`; after signing in, the same page opens again. When another account signs in, nothing of the earlier account is visible.
14. The top bar shows the display name of the user, links `Projects`, `My account`, `Accounts` (administrators only), and a button `Sign out`. Signing out ends the session on the server and leads to `/login`; the back button then shows no protected content. When the server cannot be reached, the page does not say that the user is signed out.

## Projects
15. The list shows name, description, number of models and the own role: `Manager`, `Checker`, `Engineer`, `Viewer`. Each project is a link to its models. An empty list says so; for somebody who is no administrator it says that a manager must add them.
16. Only an administrator sees `New project` (fields `Name`, `Description`, button `Create`). After creating it, the new project is in the list.
17. A manager sees `Edit` (same fields, button `Save`) and `Delete` for a project. Others do not see them.

## Models and versions
18. The page of a project lists its models as links, with the number of versions and, for the latest version, its number and status. `New model` (field `Name`, button `Create`) is there for managers and engineers. `Rename` (field `Name`, button `Save`) and `Delete` for managers only. An existing name gives a message that says so.
19. The page of a model lists its versions, highest number first: number, file name, size, note, uploader, time, status. `Upload version` is there for managers and engineers, `Delete` for managers, `Download` for everybody.
20. `Upload version` opens a form with the fields `IFC file` (a file input) and `Note`, and the button `Upload`. During the upload a `progressbar` shows the progress, and `Cancel` stops it; then no version is made. After it the new version is in the list without a reload.
21. The messages for a refused upload differ for: not an IFC file or damaged, too large, same content as the newest version, no connection.
22. Status texts: `Waiting`, `Reading`, `Ready`, `Failed`. They change by themselves within 10 seconds, on the page of the project and of the model, without a reload. When nothing is waiting or being read, the page sends no repeated requests. For `Failed` the text of the server (`parseErrorMessage`) is shown, together with a sentence in the chosen language.
23. `Download` saves the file with its original name and the same bytes.
24. `Open` leads to the 3D view. It is there for every version whose status is `Ready`.

## 3D view
25. It downloads the file of the version and shows it. A `progressbar` or a text with the progress is there until then. When the file cannot be loaded or shown, an `alert` says so, and the list of elements stays usable.
26. The heading area shows model name, version number and the number of elements.
27. A list shows the elements: name, IFC type, storey, tag. Fields `Search`, `Type`, `Storey`, `Tag` filter it; they can be combined. The number of found elements is shown. Below more than 50 results are pages with the buttons `Previous` and `Next`. Typing quickly never ends with the results of an earlier text. An unknown type gives an empty list or a message, not a broken page.
28. A click on an element in the list selects it in the 3D view and shows its properties with units. A click on an element in the 3D view shows the same properties. Rooms are in the list too; selecting one that has no geometry causes no error.
29. A version that is not `Ready` shows its status in place of the list; when it becomes `Ready`, the view opens by itself.

## Members
30. Everybody in the project sees the list: display name, user name, role. A manager also sees `Add member` (fields `User name`, `Role`, button `Add`), a select for the role of each member whose accessible name contains the user name, and `Remove`. A new role is saved when it is chosen; when the server refuses it, the old role is shown again with a message.
31. The messages for an unknown account, somebody who is already a member, and the last manager differ.
32. A manager who removes or demotes themselves is shown at once only what they may still see.

## Accounts and own account
33. `/users` lists user name, display name, administrator, disabled. `New account` has the fields `User name`, `Display name`, `Password`, `Administrator` and the button `Create`. For each account: `Edit` (`Display name`, `Administrator`, `Disabled`, button `Save`) and `Reset password` (`New password`, button `Save`). Existing name and last administrator give messages that say so. Somebody who is no administrator gets the page of rule 34.
34. A page for which the right is missing, or that does not exist, shows a heading that says it was not found and a link to the projects. It does not say whether the thing exists.
35. `/account` changes the own password: `Current password`, `New password`, `Repeat new password`, button `Change password`. Two different new passwords are not sent. After success a message with role `status` says so and that other devices were signed out; the session goes on. Below is the list of devices (add-in tokens) with name, creation and end, each with `Remove`.
36. The rules for passwords and user names are shown at the fields where a new one is chosen.

## Rights
37. For each of the four roles and for an administrator who is no member, exactly the buttons that the server allows (A3.2, A4.1) are visible. When a right is taken away while the page is open, the next refused action gives a message, and the page then shows the buttons of the new role.

## Quality
38. All pages work with the keyboard alone: every action can be reached, the focus is visible, a dialog holds the focus and gives it back when it closes. Every field has a label. The pages have no violation of level `serious` or `critical` in axe (WCAG 2 A and AA), the 3D canvas excepted.
39. At a width of 1280 and of 768 pixels no page scrolls sideways and no text or button covers another.
40. The pages load nothing from another host. The content security policy stays; no page causes a violation of it. No page writes an error to the console in normal use.
41. The server answers `/viewer` and `/` with a redirect to `/viewer/`. `index.html` is not kept in the cache of the browser without asking the server; files under `/viewer/assets/` may be kept.

## Static build
42. `npm run build:static` still gives a page that opens a local file without a server: it sends no request to `/api`, and shows no sign-in, no `Back` to projects and no top bar.

## Checks
43. `npm run lint`, `npm run typecheck`, `npm test`, `npm run build` and `npm run build:static` pass without an error or a warning from ESLint. CI runs the lint and the browser tests.
