"use client";

import Link from "next/link";
import { useEffect, useRef, useState } from "react";
import SessionHeader from "@/components/ui/SessionHeader";
import { api } from "@/lib/backend/client";
import type { LessonContent, LessonPractice, LessonProgress } from "@/lib/backend/lessons";

const PARTS = ["Nghe và nói theo", "Ôn thẻ", "Bài nói chính", "Hỏi đáp", "Nhật ký"];
const focus = "focus-visible:[outline:var(--focus-ring)] focus-visible:[outline-offset:var(--focus-offset)]";
const primary = `flex min-h-cta items-center justify-center rounded-token-card border-0 bg-token-primary px-space-4 text-center font-medium text-token-on-primary no-underline hover:bg-token-primary-hover disabled:opacity-60 ${focus}`;
const secondary = `flex min-h-touch items-center self-start border-0 bg-transparent p-0 text-left text-token-primary underline disabled:opacity-60 ${focus}`;
const card = "rounded-token-card border border-solid border-token-border bg-token-surface p-space-4";
const english = "font-token-display text-token-lead";

function PracticePart({ lesson, part }: { lesson: LessonContent; part: number }) {
  switch (part) {
    case 1:
      return (
        <ol className="m-0 flex flex-col gap-space-3 p-0 pl-space-5">
          {lesson.shadowing.map(({ text, note }, index) => (
            <li key={index} className={card}>
              <p lang="en" className={`m-0 ${english}`}>
                {text.split("**").map((chunk, i) => i % 2 === 0 ? chunk : <strong key={i} className="text-token-primary">{chunk}</strong>)}
              </p>
              <p className="mb-0 mt-space-2 text-token-small text-token-text-muted">{note}</p>
            </li>
          ))}
        </ol>
      );
    case 2:
      return (
        <div className="flex flex-col gap-space-3">
          {lesson.cards.map(({ key, frontEn, hintVi, back }) => (
            <details key={key} className={card}>
              <summary className={`min-h-touch cursor-pointer font-medium ${focus}`}>
                <span lang="en" className={english}>{frontEn}</span>
                <span className="block text-token-small text-token-text-muted">{hintVi}</span>
              </summary>
              <p lang="en" className={`mb-0 mt-space-2 ${english}`}>{back}</p>
            </details>
          ))}
        </div>
      );
    case 3: {
      const talk = lesson.talk;
      if (Array.isArray(talk)) {
        return talk.length > 0
          ? <p className="m-0">Luyện lại bài nói chính của các buổi {talk.join(", ")}.</p>
          : <p className="m-0">Chưa có đề bài cho phần này.</p>;
      }
      return (
        <div className={card}>
          <p lang="en" className={`m-0 ${english}`}>{talk.prompt}</p>
          <p>{talk.context}</p>
          <ol className="m-0 flex flex-col gap-space-3 pl-space-5" lang="en">
            {talk.steps.map(({ name, sample, keywords }, index) => (
              <li key={index}>
                <strong className="font-token-display">{name}</strong>
                <p className="m-0 text-token-text-muted">{keywords.join(" · ")}</p>
                <p className="m-0 font-token-display">{sample}</p>
              </li>
            ))}
          </ol>
        </div>
      );
    }
    case 4:
      return (
        <ol lang="en" className={`m-0 flex flex-col gap-space-3 pl-space-5 ${english}`}>
          {lesson.qa.questions.map((question, index) => <li key={index}>{question}</li>)}
        </ol>
      );
    case 5:
      return (
        <ul className="m-0 flex flex-col gap-space-3 pl-space-5">
          {lesson.journal.map((prompt, index) => <li key={index}>{prompt}</li>)}
        </ul>
      );
    default:
      return null;
  }
}

function nextPart(finished: number[]) {
  const index = PARTS.findIndex((_, index) => !finished.includes(index + 1));
  return index === -1 ? null : index + 1;
}

function Practice({ practice }: { practice: LessonPractice }) {
  const { lesson } = practice;
  const [finished, setFinished] = useState(practice.completed_parts);
  const [part, setPart] = useState(nextPart(practice.completed_parts));
  const [replaying, setReplaying] = useState(false);
  const [completed, setCompleted] = useState(practice.completed);
  const [progress, setProgress] = useState<LessonProgress>();
  const [pending, setPending] = useState(false);
  const [error, setError] = useState<string>();
  const headingRef = useRef<HTMLHeadingElement>(null);

  useEffect(() => {
    headingRef.current?.focus();
  }, [part]);

  async function save(partToRecord: number | null) {
    setPending(true);
    setError(undefined);
    try {
      const result = partToRecord === null
        ? await api.completeLesson(lesson.number)
        : await api.recordLessonPart(lesson.number, partToRecord);
      setProgress(result);
      setCompleted(result.completed_numbers.includes(lesson.number));
      if (partToRecord !== null) {
        const updated = finished.includes(partToRecord) ? finished : [...finished, partToRecord];
        setFinished(updated);
        if (replaying) setPart(partToRecord < PARTS.length ? partToRecord + 1 : null);
        else setPart(nextPart(updated));
      }
    } catch (error) {
      setError(error instanceof Error ? error.message : "Chưa lưu được tiến độ. Bạn hãy thử lại.");
    } finally {
      setPending(false);
    }
  }

  function replay() {
    setReplaying(true);
    setError(undefined);
    setPart(1);
  }

  return (
    <>
      <SessionHeader number={lesson.number} part={part} finished={finished} headingRef={headingRef}
        title={part === null ? "Đã luyện xong" : PARTS[part - 1]} />
      <p lang="en" className="m-0 font-token-display text-token-lead">{lesson.title}</p>
      {completed && <p role="status" className="m-0 font-medium">
        Buổi {lesson.number} đã hoàn thành.{progress && ` Đã hoàn thành ${progress.completed_numbers.length}/${progress.total} buổi.`}
      </p>}
      {part !== null && <PracticePart key={part} lesson={lesson} part={part} />}
      {error && <p role="alert" className="m-0 text-token-danger">{error}</p>}
      <div className="mt-auto flex flex-col gap-space-2 pt-space-4">
        {part === null ? (
          <Link href={progress?.next_number ? `/lessons/${progress.next_number}` : "/"} className={primary}>
            {progress?.next_number ? `Bắt đầu buổi ${progress.next_number}` : "Về Hôm nay"}
          </Link>
        ) : (
          <button type="button" className={primary} disabled={pending} onClick={() => void save(part)}>
            {pending ? "Đang lưu…" : `Hoàn thành phần ${part}`}
          </button>
        )}
        {!completed && <button type="button" className={secondary} disabled={pending} onClick={() => void save(null)}>
          Đánh dấu hoàn thành buổi {lesson.number}
        </button>}
        {completed && (!replaying || part === null) && <button type="button" className={secondary} disabled={pending} onClick={replay}>
          Luyện lại từ phần 1
        </button>}
        {completed && part !== null && progress?.next_number && (
          <Link href={`/lessons/${progress.next_number}`} className={secondary}>Bắt đầu buổi {progress.next_number}</Link>
        )}
      </div>
    </>
  );
}

export default function LessonPracticeView({ number }: { number: number }) {
  const [practice, setPractice] = useState<LessonPractice>();
  const [error, setError] = useState<string>();
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    let active = true;
    void api.practiceLesson(number).then((result) => {
      if (active) setPractice(result);
    }).catch((error: Error) => {
      if (active) setError(error.message);
    });
    return () => { active = false; };
  }, [number, attempt]);

  return (
    <main className="mx-auto box-border flex min-h-dvh w-full flex-col gap-space-4 p-screen text-token-text [overflow-wrap:anywhere] sm:w-2/3 lg:w-1/2">
      {practice ? <Practice practice={practice} /> : (
        <>
          <SessionHeader number={number} part={1} title="Buổi học" />
          {error ? <>
            <p role="alert" className="m-0 text-token-danger">{error}</p>
            <button type="button" className={secondary} onClick={() => {
              setError(undefined);
              setAttempt((current) => current + 1);
            }}>Thử lại</button>
          </> : <p role="status" className="m-0">Đang tải buổi học…</p>}
        </>
      )}
    </main>
  );
}
