# Lesson progress API

All routes require authentication.

- `GET /api/v1/lessons` supplies the catalog, whose Number determines order.
- `GET /api/v1/lessons/progress` returns `completed_numbers`, `total`, and nullable `next_number`.
- `GET /api/v1/lessons/{number}/practice` returns `lesson`, `completed_parts` and `completed`.
- `PUT /api/v1/lessons/{number}/parts/{part}` records a part (1–5) and returns the updated progress snapshot.
- `PUT /api/v1/lessons/{number}/completion` records manual completion and returns the updated snapshot.
- Practice and writes return 404 for absent lessons and 409 with Vietnamese ProblemDetails for locked lessons. Invalid part numbers return 400.
