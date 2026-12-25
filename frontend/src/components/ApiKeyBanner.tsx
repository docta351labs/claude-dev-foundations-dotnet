import type { ApiKeyStatus } from "../api/client";
import type { Language } from "../i18n/types";
import { UI_TEXT } from "../i18n/ui";

export function BackendError({ lang, error }: { lang: Language; error: string }) {
  const b = UI_TEXT[lang].banner;

  return (
    <div className="banner error" role="alert">
      <strong>{b.backendUnreachable}</strong> {error}. {b.runHintPrefix}{" "}
      <code>dotnet run --project backend/ClaudeCert.Api/ClaudeCert.Api.csproj</code>.
    </div>
  );
}

interface Props {
  lang: Language;
  status: ApiKeyStatus | null;
}

export function ApiKeyBanner({ lang, status }: Props) {
  const b = UI_TEXT[lang].banner;

  if (!status) {
    return <div className="banner">{b.checking}</div>;
  }

  if (status.isConfigured) {
    return (
      <div className="banner">
        <div>
          <strong>{b.configuredTitle}</strong> — {b.sourceLabel} <code>{status.source}</code> |{" "}
          {b.redactedHintLabel} <code>{status.redactedHint}</code>
        </div>
        <div>
          {b.neverLeavesServer} <code>{status.defaultModel}</code>
        </div>
      </div>
    );
  }

  return (
    <div className="banner">
      <div>
        <strong>{b.notConfiguredTitle}</strong> {b.notConfiguredBodyBeforeEnv}{" "}
        <code>ANTHROPIC_API_KEY=sk-ant-...</code> {b.notConfiguredInRoot}{" "}
        <code>
          dotnet user-secrets set "Anthropic:ApiKey" "sk-ant-..." --project
          backend/ClaudeCert.Api/ClaudeCert.Api.csproj
        </code>{" "}
        {b.notConfiguredOrDefine} <code>$env:ANTHROPIC_API_KEY</code>.
      </div>
    </div>
  );
}
