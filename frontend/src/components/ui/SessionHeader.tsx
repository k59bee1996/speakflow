import Link from "next/link";
import type { Ref } from "react";

export default function SessionHeader({ number, part, title, finished = [], headingRef }: {
  number: number;
  part: number | null;
  title: string;
  finished?: number[];
  headingRef?: Ref<HTMLHeadingElement>;
}) {
  return (
    <header className="flex flex-col gap-space-3">
      <div className="flex items-center justify-between gap-space-3">
        <p className="m-0 text-token-small">Buổi {number}, phần {part ?? 5} trên 5</p>
        <Link href="/" aria-label="Đóng buổi học, về Hôm nay" className="flex min-h-touch min-w-touch items-center justify-center rounded-token-pill border border-solid border-token-border bg-token-surface text-token-lead text-token-primary no-underline focus-visible:[outline:var(--focus-ring)] focus-visible:[outline-offset:var(--focus-offset)]">×</Link>
      </div>
      <ol className="m-0 grid list-none grid-cols-5 gap-space-2 p-0" aria-label="Tiến độ các phần">
        {[1, 2, 3, 4, 5].map((position) => (
          <li key={position} aria-current={position === part ? "step" : undefined}
            className={`h-(--progress-height) rounded-token-pill ${position === part ? "bg-token-primary" : finished.includes(position) ? "bg-token-success" : "bg-token-border"}`}>
            <span className="sr-only">Phần {position}{finished.includes(position) ? " đã làm" : ""}</span>
          </li>
        ))}
      </ol>
      <h1 ref={headingRef} tabIndex={headingRef ? -1 : undefined} className="m-0 font-token-display text-token-title font-bold">{title}</h1>
    </header>
  );
}
