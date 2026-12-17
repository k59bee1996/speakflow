# Research

- Reuse the saved profile checks array with a dedicated key namespace. The existing profile is per user and the reset workflow already clears learning checks. Keep other keys intact and avoid a new table for five binary facts and a manual completion flag per lesson.
- Keep the shared catalog and personalized detail contracts from #7. Add a practice entry point that verifies access and returns the same authored lesson content with the learner’s recorded parts.
- Use the existing EF execution strategy around a serializable transaction for validating access and recording a check. Repeated writes use the same key. The completion count is derived from the catalog and persisted checks.
