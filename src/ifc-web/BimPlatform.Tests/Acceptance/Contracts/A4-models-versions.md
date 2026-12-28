# A4. Models and versions

Adds to A1–A3: the same JSON style, error format, sign-in, project access and order of checks.
A project has models (for example "Architecture", "Structure"). A model has versions. Each version is one uploaded IFC file. A version is never changed after the upload.

This replaces the file addresses of A3.16. All addresses below `/ifc-files` are gone → 404. In the project answer (A3.9) `modelCount` replaces `ifcFileCount`.

## Addresses and rights
1. All below `/api/v1/projects/{projectId}`:

| Request | manager | checker | engineer | viewer |
|---|---|---|---|---|
| `GET /models`, `GET /models/{modelId}` | yes | yes | yes | yes |
| `POST /models` | yes | no | yes | no |
| `PUT /models/{modelId}`, `DELETE /models/{modelId}` | yes | no | no | no |
| `GET /models/{modelId}/versions`, `GET /models/{modelId}/versions/{versionId}` | yes | yes | yes | yes |
| `GET /models/{modelId}/versions/{versionId}/download` | yes | yes | yes | yes |
| `GET /models/{modelId}/versions/{versionId}/content` and `.../content/elements` | yes | yes | yes | yes |
| `POST /models/{modelId}/versions` | yes | no | yes | no |
| `DELETE /models/{modelId}/versions/{versionId}` | yes | no | no | no |
| `GET /elements/{elementId}` | yes | yes | yes | yes |

2. A model of another project, a version of another model (also of the same project) and an element of another project → 404 with the same body as for an unknown id.

## Models
3. Model: `{id, name, versionCount, latestVersion, createdAt}`. `latestVersion` is the version with the highest number, or null.
4. `POST /models` `{name}` → 201 with the model. The name is stored trimmed, has then 1–200 characters and no NUL character; else 422. It is unique in the project without regard to case: an existing name → 409, also when equal requests come at once. The same name in another project is fine.
5. `PUT` `{name}` → 200 with the model, same rules. A model may keep its own name or change only its case.
6. `GET /models` is ordered by name without regard to case. Where accented letters stand is not fixed.
7. `DELETE /models/{modelId}` → 204; its versions and stored files go with it. Other models are not affected.

## Versions
8. Version: `{id, modelId, number, fileName, sizeInBytes, sha256, note, status, parseErrorMessage, uploadedBy, createdAt}`. `uploadedBy` is `{userId, displayName}`. `sha256` is the lower-case hex hash of the file. `status` has the present values `Uploaded`, `Parsing`, `Parsed`, `Failed`. `note` is the text as it was sent, empty when none was given.
9. `POST .../versions` is `multipart/form-data` with the fields `file` and `note` (optional, at most 1000 characters, no NUL character) → 201 with the version.
10. Numbers start at 1 in each model and grow by 1 with every accepted upload. A number is never used again, also when the highest version was deleted. Uploads at the same moment get different numbers without gaps. A refused upload uses no number.
11. `GET .../versions` is ordered by number, highest first.
12. `DELETE .../versions/{versionId}` → 204. The stored file goes; other versions keep their number, file and content.
13. A download returns exactly the uploaded bytes and the original file name, also for names with spaces, quotes and Unicode. The name in the answer never contains a path: from a name such as `..\..\a.ifc` or `C:\x\a.ifc` only the last part is kept. No upload can write outside the storage folder.

## What is accepted
14. The file name ends with `.ifc` in any case and has at most 500 characters without a NUL character, both after a path in front of it was removed. Else 422 with key `file`.
15. The content must be an IFC file in STEP text form: after an optional UTF-8 byte order mark and white space it starts with `ISO-10303-21;`, the first schema that its header names in `FILE_SCHEMA` starts with `IFC`, and it ends with `END-ISO-10303-21;` followed at most by white space. So an empty file, a text, a zip, another STEP file, and an IFC file that was cut off → 422 with key `file`. The case of these words does not matter.
16. The setting `Storage:MaxUploadBytes` limits the size of the file; without it or with an empty value the limit is 500,000,000 bytes. A larger file → 413. A file of exactly the limit is accepted. A value that is not a positive whole number stops the start with the key name in the message.
17. A file with the same content as the version with the highest number in this model → 409. Of equal uploads at the same moment one is accepted. The same content is fine as an older version (going back) and in another model.

## Storage
18. After a refused, failed or interrupted upload, no version and no file stay behind. When the server was killed during an upload, the rest of that upload is gone after the next start; complete versions stay. Whether a version that was not read yet is read after the start belongs to A5.
19. Deleting a version, a model or a project works at any time: while the file is being read in the background, while it waits for that, and while somebody downloads it. The answer is 204, the stored files disappear within 10 seconds of the end of reading or downloading, and nothing of the deleted version comes back.
20. A download that already runs when the version is deleted may finish or stop, but never delivers a complete answer with wrong bytes.
21. Deleting a model or project while a version is uploaded to it: the upload is either accepted before the deletion and deleted with it, or gets 404. No file stays behind.

## Content
22. `GET .../content` returns what `.../model` returned until now, with `versionId` in place of `ifcFileId`; `.../content/elements` returns what `.../model/elements` returned, with the same query values. A version that is not read yet, or failed → 404.
