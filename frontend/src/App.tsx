import { useEffect, useState } from "react";
import {
  type ApiKeyStatus,
  type ChapterDetailResponse,
  type ChapterMetadata,
  type DomainSummary,
  fetchChapterDetail,
  fetchChapters,
  fetchHealth
} from "./api/client";
import { ApiKeyBanner } from "./components/ApiKeyBanner";
import { ChapterLab } from "./components/ChapterLab";
import { Sidebar } from "./components/Sidebar";
import { loadCompletedChapters, saveCompletedChapters } from "./completedChapters";
import type { Language } from "./i18n/types";
import { UI_TEXT } from "./i18n/ui";

const LANG_STORAGE_KEY = "claudecert-lang";

function getInitialLanguage(): Language {
  try {
    const saved = window.localStorage.getItem(LANG_STORAGE_KEY);
    if (saved === "es" || saved === "en") return saved;
  } catch {
    // ignore storage errors
  }
  return "es";
}

export default function App() {
  const [lang, setLang] = useState<Language>(getInitialLanguage);
  const [apiKeyStatus, setApiKeyStatus] = useState<ApiKeyStatus | null>(null);
  const [backendError, setBackendError] = useState<string | null>(null);
  const [domains, setDomains] = useState<DomainSummary[]>([]);
  const [chapters, setChapters] = useState<ChapterMetadata[]>([]);
  const [selectedNumber, setSelectedNumber] = useState<number>(1);
  const [detail, setDetail] = useState<ChapterDetailResponse | null>(null);
  const [loadingDetail, setLoadingDetail] = useState(false);
  const [search, setSearch] = useState("");
  const [completed, setCompleted] = useState<number[]>(loadCompletedChapters);

  useEffect(() => saveCompletedChapters(completed), [completed]);

  function setChapterCompleted(chapterNumber: number, done: boolean) {
    setCompleted((prev) => {
      const others = prev.filter((n) => n !== chapterNumber);
      return done ? [...others, chapterNumber] : others;
    });
  }

  useEffect(() => {
    document.documentElement.lang = lang;
    document.title = UI_TEXT[lang].pageTitle;
    try {
      window.localStorage.setItem(LANG_STORAGE_KEY, lang);
    } catch {
      // ignore storage errors
    }
  }, [lang]);

  useEffect(() => {
    Promise.all([fetchHealth(), fetchChapters()])
      .then(([health, list]) => {
        setApiKeyStatus(health.apiKey);
        setDomains(list.domains);
        setChapters(list.chapters);
        setBackendError(null);
      })
      .catch((err) => {
        setBackendError(err instanceof Error ? err.message : String(err));
      });
  }, []);

  useEffect(() => {
    let active = true;
    setLoadingDetail(true);
    fetchChapterDetail(selectedNumber)
      .then((data) => {
        if (active) setDetail(data);
      })
      .catch((err) => {
        if (active) setBackendError(err instanceof Error ? err.message : String(err));
      })
      .finally(() => {
        if (active) setLoadingDetail(false);
      });

    return () => {
      active = false;
    };
  }, [selectedNumber]);

  return (
    <div className="app-shell">
      <Sidebar
        lang={lang}
        onLangChange={setLang}
        domains={domains}
        chapters={chapters}
        selectedNumber={selectedNumber}
        completed={completed}
        search={search}
        onSearchChange={setSearch}
        onSelectChapter={setSelectedNumber}
      />

      <main className="main-area">
        <ApiKeyBanner lang={lang} status={apiKeyStatus} error={backendError} />
        <ChapterLab
          lang={lang}
          detail={detail}
          loading={loadingDetail}
          completed={completed}
          onCompletedChange={setChapterCompleted}
          apiKeyConfigured={Boolean(apiKeyStatus?.isConfigured)}
        />
      </main>
    </div>
  );
}
