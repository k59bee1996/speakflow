# Data model

**Profile.Checks** holds a set of progress keys while preserving existing entries. A key identifies a catalog lesson number and either one finished part (1–5) or manual completion. Completing a part adds exactly one key. A lesson is complete when the manual key exists or all five part keys exist. Practice can start on completed lessons and the first unfinished lesson in catalog order. Progress writes are monotonic and reported only after commit.

**Catalog** is the current ordered list of `Lesson.Number` values. Only its members contribute to the count. The catalog may be empty or noncontiguous.
