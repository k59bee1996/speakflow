# Research: Lesson content delivery

All decisions are proposals for plan approval; repository evidence is at base `8bc44d4b34702d889518cdb54c7540f208ddb044`. No implementation or execution proof is claimed.

## Command bootstrap

**Decision**: Dispatch content commands before host construction; validate first for both commands, and require configured/migrated DB only for seed.
**Rationale**: Program.cs currently reads a required connection string immediately after CreateBuilder, before account-command dispatch. A later validator branch would still fail offline CI.
**Alternatives considered**: Dummy CI connection strings or launching full server are misleading dependencies; a separate CLI project/dependency is unnecessary.

## Retry-compatible atomic seed

**Decision**: Existing EnableRetryOnFailure remains. Place transaction creation, reads, writes and commit inside CreateExecutionStrategy.ExecuteAsync, using a fresh scoped context each attempt and serializable isolation. Capture stable desired content/baseline summary and client-generated lesson IDs for the invocation. After commit uncertainty, verify complete desired stage values/lesson hashes/expected versions using a fresh context; report original planned counts if committed, otherwise replay from persisted state. Never increment a lesson again if its desired hash is already present. Only print success after commit/verified success; exhausted or unverifiable failures fail with a safe diagnostic.
**Rationale**: Existing CardEndpoints/AccountCommand already wrap explicit transactions in execution strategies. EF rejects unwrapped user transactions with automatic retries. Atomicity protects stages and lessons together; unique natural numbers and hash comparison make replay safe. Commit outcome may be unknown after a dropped connection, so a blanket rollback claim would be false.
**Alternatives considered**: Disabling retries changes current behavior; standalone BeginTransaction is incompatible; per-file commits violate atomicity; adding a seed-run table is unnecessary for this bounded idempotent load. Test retries/uncertain commit, not only ordinary exceptions. Concurrent operators are serialized by isolation/indexes; deadlock retries reload state.
**Primary source**: [EF connection resiliency](https://learn.microsoft.com/en-us/ef/core/miscellaneous/connection-resiliency), checked 2026-12-05; it requires whole-transaction replay and discusses commit uncertainty/verification. Verification details above are this plan's proposed design.

## Deterministic hash

**Decision**: Closed documented schema; reject unknown/duplicate properties. Parse once; recursively sort object properties by ordinal name, preserve array order and decoded text exactly, normalize schema numeric fields to integer JSON, write minified UTF-8 via one fixed System.Text.Json writer policy, and SHA-256 that byte sequence (uppercase 64 hex). Store that same canonical JSON and hash. No Unicode normalization/trimming or placeholder substitution before hashing. Stage metadata is separate.
**Rationale**: Every numeric position in this schema is integral; no general-purpose RFC 8785 implementation/dependency is needed. Escaped-equivalent strings, object order and whitespace normalize; text/array changes remain significant. Rejecting unrecognized fields avoids silently dropping data and ambiguous unsupported numeric domains; this extra strictness explicitly needs approval.
**Alternatives considered**: Raw file bytes make formatting increment versions. DTO serialization alone could erase unknown fields silently. Claiming full RFC 8785 compliance would be unjustified.

## Existing API compatibility and personalization

**Decision**: JsonIgnore all newly added Card persistence properties; no changes to old front, seed key, creation/conversion/grade/reset logic. Return lesson detail as a JSON tree/raw JSON result preserving source keys rather than serializing DTOs through global SnakeCaseLower. Personalize recursively only string values with a single exact-token replacement pass.
**Rationale**: Cards, queue, create and grade responses currently serialize the Card entity. A simple property addition would change their public JSON. Current auth uses fallback policy, secure cookies and Vietnamese ProblemDetails; reuse it and explicitly protect the new route group.
**Alternatives considered**: Rewriting all Card endpoints to new DTOs broadens scope; changing global JSON options breaks current clients; recursive fact expansion risks unexpected substitutions.

## Persistence constraints and tests

**Decision**: Add user-fact composite key and nullable filtered card provenance uniqueness; preserve SeedKey index. Proposed ordinal binary collation for fact/source keys aligns deterministic content keys; test-only SQLite model translates it to BINARY and any char/nvarchar(max) types as needed without weakening production SQL model. Use new SQL Server integration test category for actual migrations/constraints/transaction behavior; require explicitly provisioned disposable connection, fail setup when category selected without it. Portable suite excludes that category; Validate must run it separately with nonzero tests.
**Rationale**: ApiFactory already removes all check constraints/default SQL and maps nvarchar(max)/DateTimeOffset; SQLite EnsureCreated is neither an executed migration nor SQL Server constraint evidence. Existing model tests only inspect model/generated scripts.
**Alternatives considered**: SQLite-only proof is inadequate; new Testcontainers packages or repository abstraction are unnecessary. Actual SQL tests use existing SqlClient transitively and existing MSTest.
**Primary sources**: [EF testing strategy](https://learn.microsoft.com/en-us/ef/core/testing/choosing-a-testing-strategy) and [EF indexes](https://learn.microsoft.com/en-us/ef/core/modeling/indexes), checked 2026-12-05. Provider behavior differs; EF supports explicit filtered indexes. This plan uses only existing EF 10 features, not newer features mentioned in current documentation.

## External delivery

**Decision**: #32 supplies authored L001–L014 and stages metadata/review evidence; no invented title, outline or learning text. Infrastructure fixtures stay in tests. Enable unconditional real-directory CI before integration per the 2026-12-06 continuation. PR #33 integrated the reviewed files. A passing run on the integrated corpus remains required for final acceptance.
**Rationale**: The production directory was empty during initial implementation. An empty-success validator or fixture-based CI would lower #7 acceptance criteria.
**Alternatives considered**: Blocking all bounded backend work is unnecessary; claiming infrastructure-only completion or merge readiness is incorrect. The plan was approved on 2026-12-06. #32 content delivery is complete.
