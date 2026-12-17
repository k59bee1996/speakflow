export interface CatalogLesson {
  number: number;
  title: string;
}

interface Talk {
  prompt: string;
  context: string;
  steps: { name: string; sample: string; keywords: string[] }[];
}

export interface LessonContent extends CatalogLesson {
  goal: string;
  shadowing: { text: string; note: string }[];
  cards: { key: string; frontEn: string; hintVi: string; back: string }[];
  talk: Talk | number[];
  qa: { questions: string[] };
  journal: string[];
}

export interface LessonPractice {
  lesson: LessonContent;
  completed_parts: number[];
  completed: boolean;
}

export interface LessonProgress {
  completed_numbers: number[];
  total: number;
  next_number: number | null;
}
