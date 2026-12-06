# Data model and validation: Lesson content delivery

Proposed for plan approval. Property identifiers below are canonical citations for tasks. Required means present with documented JSON type; narrative strings are proposed non-whitespace without trimming stored content. This text/keywords policy and closed-schema rejection need approval because the README did not specify them fully.

## Source documents

| Entity.field | Definition |
| --- | --- |
| ContentSet.files | Existing readable directory; root stages.json plus at least one exact-case root LNNN.json, NNN 001–084. Recursively enumerate **/*.json and reject all other JSON files, including nested lesson/metadata copies; non-JSON README allowed. Reject malformed JSON, duplicate property names and unknown properties at each documented object shape. No comments/trailing commas; UTF-8 BOM allowed. Diagnostics carry filename and JSON path/index (or `$` for file/root errors). |
| StageDocument.number | Integer value 1–12, unique within stages.json; root metadata is an array. |
| StageDocument.title | Required narrative string; authored, not inferred. |
| StageDocument.goal | Required narrative string; authored, not inferred. |
| LessonDocument.number | Integer value 1–84, unique in set, equal to filename. Integer-equivalent numeric spellings normalize to integer output. |
| LessonDocument.stage | Integer value 1–12 present in StageDocument.number. |
| LessonDocument.title | Required narrative string. |
| LessonDocument.goal | Required narrative string. |
| LessonDocument.kind | Exact lowercase string normal or review. |
| LessonDocument.talkType | Exact lowercase string fluency or accuracy. |
| LessonDocument.shadowing | Array of exactly 5 objects, each with required narrative text and note string. |
| LessonDocument.cards | Array of 5–7 objects. Each key is non-whitespace and unique by ordinal comparison within that lesson; frontEn, back and hintVi are required narrative strings. No card front translation/provenance mapping here. |
| LessonDocument.talk | Object with required narrative prompt/context and exactly 4 steps. Each step has narrative name/sample and proposed nonempty keywords array of narrative strings (no imposed keyword count). Only review lessons may instead use nonempty array of distinct integer lesson numbers, all present in same set and less than own number. |
| LessonDocument.qa | Object with required narrative prompt and questions array of exactly 5 narrative strings. |
| LessonDocument.journal | Array of exactly 2 narrative strings. |
| LessonDocument.tokens | In every lesson string value, double-brace spans must exactly match `{{key}}`, key one of company, role, years, area, previous, project, result, goal (ordinal/case-sensitive). Unknown, empty, whitespace-padded, nested, unclosed or stray double-brace tokens fail. Ordinary single braces are text. Keys are structural and never substituted. Markdown stress `**…**` remains text; no linguistic/stress-count rules invented. |

Closed schema consists only of fields above, with shadowing/card/talk/step/QA child names as specified. Metadata titles/goals are authored literals; lesson token validation/substitution applies to all lesson string values. Cross-file checks run after parsing so missing references cannot be hidden by file order. Validation reads documents into an immutable batch; seed uses that batch without rereading files mid-transaction.

## Persisted shared content

| Entity.field | Definition |
| --- | --- |
| Stage.Number | int primary key 1–12; no identity generation. |
| Stage.Title | Required nvarchar(max), source StageDocument.title. |
| Stage.Goal | Required nvarchar(max), source StageDocument.goal. |
| Lesson.Id | Guid primary key, generated client-side for insertion; stable across updates/retries. |
| Lesson.Number | Required int 1–84 with unique index. |
| Lesson.StageNumber | Required int FK to Stage.Number; NoAction deletion; no user owner. |
| Lesson.Title | Required nvarchar(max), from source title. Goal remains in ContentJson, matching #7 schema. |
| Lesson.Kind | Required nvarchar(6), DB check normal/review. |
| Lesson.TalkType | Required nvarchar(8), DB check fluency/accuracy. |
| Lesson.ContentJson | Required nvarchar(max), canonical full source document retaining original field names/shape; valid JSON, no substituted facts. |
| Lesson.ContentHash | Required fixed char(64), uppercase SHA-256 hex of canonical UTF-8 bytes. |
| Lesson.ContentVersion | Required positive int; new=1, changed hash=previous+1, unchanged hash=no update. |

Stage changes update only differing title/goal; do not advance lesson versions. Stages/Lessons are shared catalog tables, exempt from user-data ownership requirement. No deletion API or omission-based deletion. Check constraints cover ranges/enums/positive version and JSON validity; content structural rules stay in shared validator.

## User-owned facts and existing cards

| Entity.field | Definition |
| --- | --- |
| UserFact.UserId | Required Guid FK to ApplicationUser.Id, cascade on actual account deletion. |
| UserFact.Key | Required nvarchar(32), nonempty; proposed Latin1_General_100_BIN2 collation; composite primary key (UserId, Key), providing user-first uniqueness/index. Only allowed lesson keys participate in substitution; unknown facts ignored. No write API here. |
| UserFact.Value | Required nvarchar(max); empty is a valid explicit value; literal insertion without recursive token interpretation. |
| Card.FrontEn | Nullable nvarchar(max); no default/backfill, JsonIgnore for current API. |
| Card.FrontVi | Nullable nvarchar(max); no default/backfill, JsonIgnore for current API. |
| Card.SourceType | Nullable nvarchar(6); DB check null or lesson/note/manual, JsonIgnore. Leave unset for old and existing creation paths. |
| Card.SourceKey | Nullable nvarchar(450), proposed Latin1_General_100_BIN2; unique (UserId, SourceKey) only where SourceKey IS NOT NULL; JsonIgnore. |
| Card.LessonId | Nullable Guid FK to Lesson.Id, NoAction deletion, JsonIgnore. |

Retain Card.Front, SeedKey, UX_Cards_UserId_SeedKey, query filter, rows and all old wire fields. New persistence fields are not advertised by existing endpoints. #12 later decides creation/mapping/API additions. Proposed learning reset retains facts because it currently resets cards/reviews/notes/profile only; #13 owns fact-write/reset semantics. No reset handler changes here, but regression tests assert the decision.

## State transitions

- Input invalid -> failure, no DB access/writes. Valid input -> immutable normalized batch.
- Absent lesson -> insert version 1. Matching hash -> untouched. Different hash -> replace canonical JSON/catalog fields and increment once.
- Transaction failure before commit -> entire batch rollback. Uncertain commit -> verify desired batch before replay/reporting; never promise rollback if outcome cannot be established.
- Detail read -> fresh JSON copy plus current-user literal facts -> response; no persisted state change. Catalog stays shared without fact substitution.
