import type { ApiKeyStatus } from "../api/client";
import type { Language } from "../i18n/types";
import { UI_TEXT } from "../i18n/ui";

interface Props {
  lang: Language;
  status: ApiKeyStatus | null;
  error: string | null;
}

export function ApiKeyBanner({ lang, status, error }: Props) {
  const b = UI_TEXT[lang].banner;

  if (error) {
    return (
      <div className="banner warn">
        <div>
          <strong>{b.backendUnreachable}</strong> {error}. {b.runHintPrefix}{" "}
          <code>dotnet run --project backend/ClaudeCert.Api/ClaudeCert.Api.csproj</code>.
        </div>
      </div>
    );
  }

  if (!status) {
    return <div className="banner">{b.checking}</div>;
  }

  if (status.isConfigured) {
    return (
      <div className="banner ok">
        <div>
          <strong>{b.configuredTitle}</strong> — {b.sourceLabel}{" "}
          <code>{status.source}</code> | {b.redactedHintLabel} <code>{status.redactedHint}</code>
        </div>
        <div style={{ fontSize: "0.82rem", color: "var(--muted)" }}>
          {b.neverLeavesServer} <code>{status.defaultModel}</code>
        </div>
      </div>
    );
  }

  return (
    <div className="banner warn">
      <div>
        <strong>{b.notConfiguredTitle}</strong> {b.notConfiguredBodyBeforeEnv}{" "}
        <code>ANTHROPIC_API_KEY=sk-ant-...</code> {b.notConfiguredInRoot}{" "}
        <code>dotnet user-secrets set "Anthropic:ApiKey" "sk-ant-..." --project backend/ClaudeCert.Api/ClaudeCert.Api.csproj</code>{" "}
        {b.notConfiguredOrDefine} <code>$env:ANTHROPIC_API_KEY</code>.
      </div>
    </div>
  );
}
