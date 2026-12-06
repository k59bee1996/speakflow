# Content CLI and lesson API contracts

Status: proposed for approval. Source document constraints: [data-model.md](../data-model.md). No lesson/stage text examples are authored here.

## CLI

From repository root:

```text
dotnet run --project backend/src/Speakflow.Api -- validate-content --content-root content/lessons
dotnet run --project backend/src/Speakflow.Api -- seed-content --content-root content/lessons
```

Only an optional `--content-root <path>` is accepted for these commands; reject missing value, duplicates and unknown arguments with usage on stderr. Omitted path resolves `content/lessons` relative to the current working directory; from elsewhere pass an explicit absolute content path and appropriate API project path. Never search parent directories or silently use fixtures. No-args still starts API; existing account commands stay supported.

`validate-content`: early dispatch before host construction/connection config. Exit 0 on nonempty fully valid input; exit 1 on content/IO/usage failure. stdout success includes `Processed N lesson files`; metadata excluded. stderr diagnostics use `LNNN.json: $.cards[2].key: <Vietnamese diagnostic>`; invalid metadata uses stages.json, file/root IO uses `$`. Collect available errors deterministically sorted by file/path, no stack trace or secrets required. No database access, including on invalid input.

`seed-content`: same validation first; only then resolve configured SQL Server. Require no pending migrations; never create/update schema automatically. Exit 0 only after committed/verified-successful batch and print processed, inserted, updated, unchanged lesson counts (sum equals processed; metadata not counted). Exit 1 for invalid input, missing config/schema or DB failure; safe Vietnamese error without connection details. Nontransient write failure rolls back; uncertain commit must be verified before success, otherwise fail describing unknown outcome safely. Commands have terminal diagnostics rather than HTTP ProblemDetails.

## HTTP

Existing secure cookie authentication, fallback policy, HTTPS enforcement and Cache-Control no-store apply; explicitly RequireAuthorization on new group. GET requires no mutation header. Anonymous -> existing 401 application/problem+json Vietnamese detail, no login redirect. Revoked/expired sessions follow existing policy. HTTP and other errors use existing Vietnamese ProblemDetails behavior.

| Request | Success | Errors |
| --- | --- | --- |
| GET /api/v1/lessons | 200 JSON array of exactly `{number,stage,title,kind}`, sorted ascending by number. Shared stored catalog, no progress/lock filtering or fact query/substitution. Empty DB catalog returns []. | 401 anonymous; existing server ProblemDetails |
| GET /api/v1/lessons/{number:int} | 200 full content document preserving camelCase field names and object/array forms, including goal, talkType, frontEn, hintVi. No storage Id/hash/version envelope added. | 404 absent, including 99; 401 anonymous; existing server ProblemDetails |

A non-integer path falls through normal 404. The detail handler does not reject 99 as a bad range; lookup returns missing. Shared catalog rows are never filtered by UserId. Detail facts query always filters current signed-in UserId and allowed keys; detail replaces exact tokens in string values once, leaving missing tokens and keys untouched. Values are JSON-escaped by serialization, not injected into raw JSON. There are no fact-write, stage-write or content-upload endpoints.

Existing /api/cards routes keep snake_case and their prior field set; JsonIgnore added persistence properties. Front, SeedKey and learning behavior remain compatible. These v1 lesson routes do not migrate current /api routes.
