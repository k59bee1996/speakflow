# Validation and integration guide

Run from the recorded #32 worktree on `feature/32-approved-lesson-content`. Use existing dependencies only. The exact approved archive and intake manifest/baseline are recorded under ignored `.work/32/`.

1. Verify the archive's SHA-256 against [spec.md](spec.md), its exact 15-entry safe inventory, and every delivered file's raw bytes/size/hash independently against ZIP plus manifest. Check `content/lessons/.gitattributes` has exactly the 15 individual approved filename `-text` rules. Verify Git-filtered blob identity and isolated Windows checkout preserve those bytes, using temporary object/index storage under `.work/32/` without touching the real staging index or shared Git configuration.
2. Inspect all JSON, recording inventory and counts for 14 lessons/two stages, including README/#7 counts, unique card keys, allowed placeholders, stage links and review references. Do not reserialize the files.
3. Validate the actual delivered directory using the existing dependency binary:

```powershell
dotnet H:/My-Projects/speakflow/speakflow-issue-7/backend/src/Speakflow.Api/bin/Release/net10.0/Speakflow.Api.dll validate-content --content-root content/lessons
git diff --check
```

Expected: content command exit 0 for the complete 14-lesson/two-stage set; no whitespace errors. Review untracked native/content files as well, since ordinary `git diff` omits them. Record exact output, exit codes and source state in `.work/32/03-validation.md`.

4. Compare #7's exact branch, HEAD, status and all 257 baseline path hashes to `.work/32/ticket-7-readonly-baseline.json`. All must remain unchanged. Do not run native/build/test commands or write in #7. Backend/frontend builds are not applicable to this content-only diff; no SQL/API execution is claimed.
5. Review the full proposed diff for approved-package identity, scope, secrets, whitespace and every acceptance criterion. Record `.work/32/04-review.md` and an ignored local integration handoff before preparing a draft publication proposal.

After authorized delivery and coordinated #7 integration, the integration owner must run the original acceptance command on the complete integrated repository:

```powershell
dotnet run --project backend/src/Speakflow.Api -- validate-content --content-root content/lessons
```

Then coordinate authorized seeding and authenticated catalog verification of exactly the 14 approved lessons, retaining actual evidence. Those future operations are not authorized by this local guide. The focused draft PR must reference `Closes #32` and explicitly remain unmerged until catalog integration evidence and original acceptance gates are satisfied. Keep #32/#7 open; local DLL success alone does not close either issue.
