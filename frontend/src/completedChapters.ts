const STORAGE_KEY = "claudecert-completed-chapters";

export function loadCompletedChapters(): number[] {
  try {
    const saved: unknown = JSON.parse(window.localStorage.getItem(STORAGE_KEY) ?? "[]");
    return Array.isArray(saved) ? saved.filter((n): n is number => typeof n === "number") : [];
  } catch {
    return [];
  }
}

export function saveCompletedChapters(chapters: number[]) {
  try {
    window.localStorage.setItem(STORAGE_KEY, JSON.stringify(chapters));
  } catch {
    // ignore storage errors
  }
}
