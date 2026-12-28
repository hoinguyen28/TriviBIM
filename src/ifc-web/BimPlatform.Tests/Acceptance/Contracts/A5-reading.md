# A5. Reading IFC files

Adds to A1–A4: the same addresses, rights, JSON style and errors. No address is new.

## Work that survives
1. Every accepted version is read in the background, without another request. `status` goes from `Uploaded` to `Parsing` and ends as `Parsed` or `Failed`. Versions are read in the order of their uploads, also of different projects.
2. When the server stops or is killed at any moment, every version that is still `Uploaded` or `Parsing` is read after the next start, without a request. This includes versions from before A5. The result is the same as without the interruption: no element, property or content twice, none missing.
3. When the server was killed three times while it read the same version, it does not try a fourth time: the version becomes `Failed`. A normal stop does not count, and neither does a kill while the version waited. Until then other versions may wait, afterwards they are read.
4. A version that is `Parsed` or `Failed` is not read again after a start.
5. A file that cannot be read becomes `Failed` at the first try. The next version is read all the same. This also holds when the stored file of a version is missing although the storage folder is there.
6. When the database or the storage folder is away for a while during the reading, the version does not become `Failed` for that reason. It is read within 60 seconds after both are back.
7. While a version is not `Parsed`, its content addresses answer 404 (A4.22) and `GET /elements/{elementId}` answers 404 for its elements. Nothing of a half-read version is ever visible.
8. Deleting (A4.19) works at any of these moments, also after a start. A deleted version is not read, and nothing of it comes back.

## Error message
9. `parseErrorMessage` is null unless the status is `Failed`. Then it is a sentence for the user. It never contains a path or folder of the server, the name of a class, a stack trace or a text of the database. It says different things for: a file that cannot be read as IFC, a stored file that is missing, and three interrupted tries. The details go to the log of the server.

## Elements
10. Elements are all instances of `IfcElement` and its subtypes, as until now, and also all instances of `IfcSpace` (rooms). `elementCount` and the element list count both. Rooms have `elementType` `Space` and `ifcType` `IFCSPACE`. The filters of the element list work for them too.
11. An instance whose GlobalId does not have 22 characters is left out. When a GlobalId occurs more than once, only the first instance in the file counts.
12. Every element in the list and in the single answer has two new fields:
    - `tag`: the attribute `Tag` of the file, unchanged; null when the file has none. Rooms have none. Several elements may have the same tag.
    - `longName`: the attribute `LongName` of a room (its name in Revit, while `name` is its number); null when the file has none, and for everything that is not a room.
13. The element list takes the query value `tag`: all elements with exactly this tag. It can be combined with the other filters and with paging.
14. `storeyName` is the name of the storey
    - in which the element is contained,
    - of which the room is a part (`IfcRelAggregates`),
    - of the room, when the element is contained in a room,
    - of the whole, when the element is a part of another element (`IfcRelAggregates`), at any depth.

    Without any of these it is null.
15. The list with `globalId`: `totalCount` is the number of elements that were found, 0 or 1. Upper and lower case differ in a GlobalId.

## Properties and units
16. The property sets of elements are read as until now: single values of the sets that are assigned to the element itself. For rooms the same holds.
17. Numbers stay as in the file: the answer has the same number, not converted, with a point as decimal sign, whatever the language of the server is.
18. `unit` is the unit that the number really has:
    - the unit given at the property itself, if there is one,
    - else the unit that the project of the file assigns to this kind of measure (`IfcUnitAssignment`),
    - null for kinds without a unit (counts, ratios, plain numbers, texts, yes/no) and when the file gives none.

    The server never names a unit that the file does not give for that value.
19. Units are written as: `mm`, `cm`, `dm`, `m`, `km` for lengths; the same with `²` for areas and `³` for volumes; `rad`, `°` for angles; `g`, `kg`, `t` for masses (`t` is mega gram); `s` for time; `in`, `ft`, `in²`, `ft²`, `in³`, `ft³` for the usual conversion based units with the names INCH, FOOT, SQUARE INCH, SQUARE FOOT, CUBIC INCH, CUBIC FOOT; `°` for DEGREE. The case of these names does not matter. For other units null is allowed, a wrong unit is not.
20. `dataType` has the present values. A length, area, volume, angle, mass or other measure is `double`.

## Texts
21. Names, descriptions, tags and property texts arrive as in the file, with all Unicode characters of the STEP forms `\X\`, `\X2\`, `\X4\` and `\S\`.
22. No text makes the reading fail. A text that is longer than the server keeps is cut at its end; at least 250 characters stay for names and tags, and 2000 for property values. A NUL character is left out.

## Comparison with Revit
23. For the sample files `house-v1.ifc`, `house-v2.ifc` and `house-v2-ifc4.ifc` the set of (GlobalId, IFC type, Tag) is exactly that of the instances of `IfcElement` and `IfcSpace` in the file text.

## Clarifications
Added after the tests were written, before the code. They settle what the rules above left open.

- Rules 10, 22: a broken encoded form in a text (`\X2\zzzz\X0\`, `\X\zz`) spoils only that text. The version becomes `Parsed`, and no other element is lost. What the broken text becomes is open. The same holds for a pair of surrogates in `\X2\`.
- Rule 12: an empty `Tag` in the file (`''`) is an empty text, not null.
- Rule 14: `IfcRelNests` and the opening relations give no storey. When the parts of a file form a circle, `Parsed` and `Failed` are both allowed, and the server goes on.
- Rule 19: a unit that is not in the list is null or has another name, never one of the list.
- Rule 11: only the length of the GlobalId counts, not its characters.
- Rule 22: 250 characters also hold for descriptions. A cut never leaves half a character, so one UTF-16 unit less is allowed.
- Versions from before A5: a `Parsed` one is not read again, so its `tag` and `longName` are null and it has no rooms. The old message of a `Failed` one shows no internals either, and elements that are left of it answer 404.
- Rule 9: the log names the id of the version.
- A row that the database refuses, although the connection is there, may be tried again or make the version `Failed`. The message shows no text of the database.
