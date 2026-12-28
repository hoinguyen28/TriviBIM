# A3. Project members and rights

Adds to A1 and A2: the same JSON style, error format, `X-CSRF` rule and sign-in. A web session and an add-in token have the same project rights, except where rule 5 says otherwise.
All data of a project has an address under `/api/v1/projects/{projectId}/`.

## Roles
1. A member has exactly one role in a project: `manager`, `checker`, `engineer` or `viewer`. JSON uses these lower-case texts; any other text, also in another case → 422 with key `role`. A value that is no JSON text cannot be read → 400.
2. Rights:

| Request | manager | checker | engineer | viewer |
|---|---|---|---|---|
| Read the project, its members, files, models and elements; download a file | yes | yes | yes | yes |
| Upload a file | yes | no | yes | no |
| Change or delete the project, delete a file | yes | no | no | no |
| Add, change or remove members | yes | no | no | no |

3. A member without the right → 403, and nothing changes.
4. Everybody else → 404, with the same body as for a project id that does not exist (apart from the id itself). This is true for every request under the project, whatever the method and whatever other ids are in the address.
5. An administrator (A2) in a web session has manager rights in every project without being a member. With an add-in token only the membership counts.
6. A change of role, a removal, and a change of the administrator right take effect on the next request, for sessions and tokens.
7. The right is checked before the content of the request: a caller without the right gets 404 or 403 also when fields are missing or wrong (which is 422 for a caller with the right). Only a body that cannot be read, a missing `X-CSRF` header and a missing sign-in are answered earlier, as in A1 and A2. Inside a project the missing header (403) comes before the project check.

## Projects
8. `POST /api/v1/projects` `{name, description}` → 201 with the project. Only an administrator (A2) in a web session may do it and becomes its `manager`, a member like any other. Every other signed-in caller, also an administrator with an add-in token → 403, whatever the body is, and no project is created. The answer to a missing sign-in stays 401. `name` is stored trimmed and has then 1–200 characters, `description` is optional and at most 1000. Neither may contain a NUL character. Wrong → 422.
9. Project: `{id, name, description, role, ifcFileCount, createdAt, updatedAt}` (since A4 `modelCount` in place of `ifcFileCount`). `role` is the caller's role; an administrator in a web session always gets `manager`, also with another role as member. A missing description is an empty text.
10. `GET /api/v1/projects` → 200 with the caller's projects, newest first. An administrator in a web session gets all projects.
11. `GET /api/v1/projects/{projectId}` → 200. `PUT` with `{name, description}` → 204, same field rules. `DELETE` → 204; members, files and models go with it.

## Members
12. `GET /api/v1/projects/{projectId}/members` → 200 `[{userId, username, displayName, role}]` ordered by user name without regard to case.
13. `POST .../members` `{username, role}` → 201 with the same shape as one list item. The name is found without regard to case. Unknown or disabled account → 422 with key `username`. Already a member → 409, and the role stays. Several equal requests at once create one member.
14. `PUT .../members/{userId}` `{role}` → 200 with the item. `DELETE .../members/{userId}` → 204. No member with this id → 404.
15. At least one `manager` always remains among the members: a change that would remove the last one → 409 and nothing changes. An administrator cannot do it either. This also holds when two managers remove or change each other at the same moment. A disabled account that is `manager` counts as one.

## Files, models and elements
16. The addresses are (replaced by A4):
    - `GET, POST /api/v1/projects/{projectId}/ifc-files`
    - `GET, DELETE /api/v1/projects/{projectId}/ifc-files/{fileId}`
    - `GET /api/v1/projects/{projectId}/ifc-files/{fileId}/download`
    - `GET /api/v1/projects/{projectId}/ifc-files/{fileId}/model`
    - `GET /api/v1/projects/{projectId}/ifc-files/{fileId}/model/elements`
    - `GET /api/v1/projects/{projectId}/elements/{elementId}`

    Upload is `multipart/form-data` with the field `file`. The answers keep their present form.
17. The old addresses `/api/v1/ifc-files/...` and `/api/v1/elements/...` do not exist any more → 404.
18. A file or element that belongs to another project → 404 with the same body as for an unknown id, also when the caller is a manager of both projects. Nothing is read, changed or deleted.

## Every endpoint
19. Every endpoint under `/api/v1/projects/{projectId}` follows rules 3–5. An endpoint that is added later and does not say which right it needs must fail closed: the answer is never a success, and the endpoint does not run.
