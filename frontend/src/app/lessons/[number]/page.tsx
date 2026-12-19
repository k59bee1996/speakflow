import { notFound } from "next/navigation";
import LessonPracticeView from "@/components/LessonPracticeView";

export default async function Page({ params }: { params: Promise<{ number: string }> }) {
  const { number } = await params;
  if (!/^[1-9][0-9]*$/.test(number) || !Number.isSafeInteger(Number(number))) notFound();
  return <LessonPracticeView key={number} number={Number(number)} />;
}
