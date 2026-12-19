"use client";

import Link from "next/link";
import { useEffect, useState } from "react";
import { api } from "@/lib/backend/client";
import type { CatalogLesson, LessonProgress } from "@/lib/backend/lessons";

type Dashboard = { lessons: CatalogLesson[]; progress: LessonProgress };

export default function TodayView() {
  const [dashboard, setDashboard] = useState<Dashboard>();
  const [error, setError] = useState<string>();
  const [pending, setPending] = useState(false);
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    let active = true;
    void Promise.all([api.lessons(), api.lessonProgress()]).then(([lessons, progress]) => {
      if (active) setDashboard({ lessons: [...lessons].sort((a, b) => a.number - b.number), progress });
    }).catch((error: Error) => {
      if (active) setError(error.message);
    });
    return () => { active = false; };
  }, [attempt]);

  async function complete(number: number) {
    setPending(true);
    setError(undefined);
    try {
      const progress = await api.completeLesson(number);
      setDashboard((current) => current && { ...current, progress });
    } catch (error) {
      setError(error instanceof Error ? error.message : "Chưa lưu được tiến độ. Bạn hãy thử lại.");
    } finally {
      setPending(false);
    }
  }

  const completed = new Set(dashboard?.progress.completed_numbers);
  return (
    <section className="flex flex-col gap-space-4 text-token-text">
      <h1 className="m-0 font-token-display text-token-display font-bold">Hôm nay</h1>
      {error && <p role="alert" className="m-0 text-token-danger">{error}</p>}
      {!dashboard && (error ? (
        <button type="button" className="min-h-touch self-start rounded-token-pill border border-token-border bg-token-surface px-space-4 text-token-primary" onClick={() => {
          setError(undefined);
          setAttempt(attempt + 1);
        }}>Thử lại</button>
      ) : <p role="status" className="m-0">Đang tải buổi học…</p>)}
      {dashboard && <>
        <p role="status" className="m-0 font-medium">Đã hoàn thành {completed.size}/{dashboard.progress.total} buổi</p>
        {dashboard.lessons.length === 0 && <p className="m-0 text-token-text-muted">Chưa có buổi học.</p>}
        {dashboard.lessons.length > 0 && <ol className="m-0 flex list-none flex-col gap-space-3 p-0" aria-label="Danh sách buổi học">
          {dashboard.lessons.map(({ number, title }) => {
            const done = completed.has(number);
            const next = number === dashboard.progress.next_number;
            return <li key={number} className="flex flex-col gap-space-2 rounded-token-card border border-solid border-token-border bg-token-surface p-space-4">
              <h2 className="m-0 text-token-lead font-semibold">Buổi {number} <span lang="en" className="block font-token-display">{title}</span></h2>
              {next ? <>
                <Link href={`/lessons/${number}`} className="flex min-h-cta items-center justify-center rounded-token-card bg-token-primary px-space-4 text-center text-token-on-primary no-underline hover:bg-token-primary-hover focus-visible:[outline:var(--focus-ring)] focus-visible:[outline-offset:var(--focus-offset)]">Bắt đầu buổi {number}</Link>
                <button type="button" onClick={() => void complete(number)} disabled={pending} className="min-h-touch self-start border-0 bg-transparent p-0 text-left text-token-primary underline focus-visible:[outline:var(--focus-ring)] focus-visible:[outline-offset:var(--focus-offset)]">
                  {pending ? "Đang lưu…" : `Đánh dấu hoàn thành buổi ${number}`}
                </button>
              </> : done ? (
                <Link href={`/lessons/${number}`} className="flex min-h-touch items-center self-start text-token-primary focus-visible:[outline:var(--focus-ring)] focus-visible:[outline-offset:var(--focus-offset)]">Mở lại buổi {number}</Link>
              ) : <p className="m-0 text-token-small text-token-text-muted">Đang khóa</p>}
              {done && <p className="m-0 text-token-small text-token-text-muted">Đã hoàn thành</p>}
            </li>;
          })}
        </ol>}
      </>}
    </section>
  );
}
