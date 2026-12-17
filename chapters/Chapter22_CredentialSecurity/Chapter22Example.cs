using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Anthropic.Models.Messages;
using ClaudeCert.Core.Abstractions;
using ClaudeCert.Core.Configuration;
using ClaudeCert.Core.Helpers;
using ClaudeCert.Core.Models;

namespace ClaudeCert.Chapters.Chapter22;

public sealed record CopySetExposure(
    int CopyCount,
    string Reach,
    string Lifetime,
    bool CompromisedInGitHistory,
    string RequiredRemediation
);

/// <summary>
/// Capítulo 22: API Key and Credential Handling
/// Demuestra:
/// 1) Conjunto de copias (Copy Set = Count, Reach, Life): si una clave estuvo en Git y se sobrescribe, sigue en el historial -> revocar y rotar.
/// 2) Almacenamiento seguro en esta app: User Secrets / env var (nunca appsettings.json, nunca frontend), sustitución en proxy/bóveda y CLAUDE_CODE_SUBPROCESS_ENV_SCRUB.
/// 3) Claves distintas por entorno/servicio, scopes/caducidad fijos al crear (Admin keys sin scopes seleccionables), Workload Identity Federation.
/// 4) Verificación offline de tokens de sesión firmados (firma HMAC/asimétrica, algoritmo esperado y claim 'aud'; identidad != autorización).
/// </summary>
public sealed class Chapter22Example : IChapterExample
{
    private readonly AnthropicClientFactory _clientFactory;

    public Chapter22Example(AnthropicClientFactory clientFactory)
    {
        _clientFactory = clientFactory;
    }

    public ChapterMetadata Metadata { get; } = new(
        Number: 22,
        FolderName: "Chapter22_CredentialSecurity",
        Title: "API Key and Credential Handling",
        SpanishTitle: "Gestión Segura de Claves API, Copy Set, Scrubbing y Tokens Firmados",
        DomainNumber: 7,
        DomainName: "Security and Safety",
        DomainWeightPercent: 8,
        ExamSkills: ["7.3 API Key and Credential Handling"],
        Summary: "Toda credencial tiene un Copy Set (cuántas copias, dónde llegan y cuánto viven). Un secreto subido a un repo sigue comprometido aunque se borre en el siguiente commit: exige revocación y rotación inmediata. Separa claves por entorno/servicio, limpia el entorno de subprocesos (CLAUDE_CODE_SUBPROCESS_ENV_SCRUB) y verifica tokens de sesión offline validando algoritmo y audiencia (recordando que identidad != autorización).",
        KeyTakeaways: [
            "Copy Set = Count, Reach, Life. Sobrescribir una clave en Git NO la elimina del historial: trátala como comprometida, revoca y sustituye.",
            "Usa variables de entorno para procesos efímeros aislados, almacén gestionado (Key Vault / Secrets Manager / User Secrets en dev) para secretos auditados y sustitución en proxy fuera de la frontera del agente.",
            "Activa CLAUDE_CODE_SUBPROCESS_ENV_SCRUB para que comandos lanzados por el agente no hereden ANTHROPIC_API_KEY ni credenciales cloud.",
            "Las Admin API keys de Console no tienen scopes seleccionables; los scopes y expiración de claves estándar se fijan al crearse.",
            "Verificación offline de token de sesión firmado: valida firma criptográfica, algoritmo esperado (nunca 'none') y claim 'aud'; luego consulta permisos reales (identidad != autorización)."
        ],
        ExamTraps: [
            new(
                "Un desarrollador commitea sk-ant-... por error y en el commit siguiente lo reemplaza por Environment.GetEnvironmentVariable(...).",
                "Revocar inmediatamente la clave expuesta en la consola y generar una nueva: el commit previo permanece en el historial Git.",
                "Creer que borrar el secreto en un commit nuevo remedia la exposición."
            ),
            new(
                "Un token JWT/firmado verifica correctamente la firma del emisor para user_id=42 y la app le da acceso de administrador sin validar audience ni roles.",
                "Validar algoritmo esperado + claim 'aud' + comprobar autorización específica del recurso.",
                "Confundir autenticación/identidad verificada con autorización."
            )
        ],
        DefaultPrompt: "Audita el estado actual de seguridad de la API Key de esta aplicación y verifica un token de sesión firmado offline.",
        SuggestedOptions: new Dictionary<string, string>
        {
            ["expectedAudience"] = "claudecert-api"
        }
    );

    public async Task<ChapterRunResponse> RunAsync(ChapterRunRequest request, CancellationToken ct = default)
    {
        var prompt = string.IsNullOrWhiteSpace(request.Prompt) ? Metadata.DefaultPrompt : request.Prompt.Trim();
        var expectedAudience = request.Options?.GetValueOrDefault("expectedAudience") ?? "claudecert-api";

        var status = _clientFactory.GetSecurityStatus();
        var copySetExample = AnalyzeGitLeakCopySet(committedToGit: true);

        // Demostración real de firma y verificación offline HMAC-SHA256 con validación de alg y aud
        var ephemeralSigningKey = RandomNumberGenerator.GetBytes(32);
        var sampleToken = IssueSignedSessionToken("user-104", expectedAudience, ephemeralSigningKey);
        var tokenValid = VerifySignedSessionTokenOffline(sampleToken, expectedAudience, ephemeralSigningKey, out var verifiedSubject, out var tokenError);

        var steps = new List<ExecutionStep>
        {
            new("1. Auditoría de credencial en backend .NET", status.IsConfigured ? "ok" : "warn",
                status.IsConfigured
                    ? $"Clave configurada desde '{status.Source}' (hint redactado: {status.RedactedHint}). Nunca se expone al frontend."
                    : "Sin clave live configurada; configura User Secrets o ANTHROPIC_API_KEY."),
            new("2. Análisis Copy Set de incidente Git", "warn", copySetExample.RequiredRemediation),
            new("3. Verificación offline de token firmado (alg + sig + aud)", tokenValid ? "ok" : "error",
                tokenValid
                    ? $"Token verificado para '{verifiedSubject}' (aud='{expectedAudience}'); aún requiere chequeo de autorización."
                    : $"Rechazado: {tokenError}")
        };

        if (request.DryRun)
        {
            var output = $"""
                [DRY-RUN Capítulo 22 - Seguridad de Credenciales]
                Origen actual de clave: {status.Source} | Hint redactado: {status.RedactedHint ?? "(ninguno)"}
                Copy Set (Count/Reach/Life): un commit en Git multiplica Count y Reach; borrar en commit posterior NO sirve -> revocar y rotar.
                Aislamiento en subprocesos: CLAUDE_CODE_SUBPROCESS_ENV_SCRUB=1 evita filtrar llaves a Bash/tools.
                Verificación offline token: validado alg=HS256, firma HMAC y aud='{expectedAudience}' para '{verifiedSubject}' (identidad != autorización).
                """;

            return new ChapterRunResponse(
                ChapterNumber: Metadata.Number,
                Title: Metadata.SpanishTitle,
                ExecutedLive: false,
                Output: output,
                Steps: steps,
                Data: new { status, copySetExample, tokenValid, verifiedSubject }
            );
        }

        var client = _clientFactory.CreateClient();
        var model = _clientFactory.Settings.FastModel;
        var timer = AnthropicClientFactory.StartTimer();

        var parameters = new MessageCreateParams
        {
            Model = model,
            MaxTokens = 280,
            System = "Eres ingeniero AppSec. Nunca pidas ni repitas API keys reales; responde en español con recomendaciones de gestión de secretos, Copy Set y tokens.",
            Messages =
            [
                new UserMessageParam(
                    $"{prompt}\n\nEstado observado (redactado): IsConfigured={status.IsConfigured}, Source={status.Source}, Hint={status.RedactedHint}, TokenVerified={tokenValid}.")
            ]
        };

        var (msg, requestId) = await MessageExtractors.CreateWithRequestIdAsync(client, parameters, ct);
        timer.Stop();

        var metrics = MessageExtractors.BuildMetrics(msg, requestId, timer.ElapsedMilliseconds);
        steps.Add(new("4. Consulta AppSec ejecutada usando secreto seguro", "ok", $"Llamada live completada ({metrics.InputTokens} in / {metrics.OutputTokens} out)."));

        return new ChapterRunResponse(
            ChapterNumber: Metadata.Number,
            Title: Metadata.SpanishTitle,
            ExecutedLive: true,
            Output: MessageExtractors.ExtractAllText(msg),
            Steps: steps,
            Metrics: metrics,
            Data: new { status, copySetExample, tokenValid, verifiedSubject }
        );
    }

    public static CopySetExposure AnalyzeGitLeakCopySet(bool committedToGit) => committedToGit
        ? new(
            CopyCount: 100,
            Reach: "Todo clon local, forks, caché CI y logs de pull requests",
            Lifetime: "Indefinido mientras persista el historial Git o no se revoque",
            CompromisedInGitHistory: true,
            RequiredRemediation: "Revocar clave en Anthropic Console inmediatamente y emitir una clave nueva por entorno.")
        : new(
            CopyCount: 1,
            Reach: "Proceso servidor backend únicamente",
            Lifetime: "Rotación planificada",
            CompromisedInGitHistory: false,
            RequiredRemediation: "Sin exposición en historial.");

    public static string IssueSignedSessionToken(string subject, string audience, byte[] hmacKey)
    {
        var headerJson = """{"alg":"HS256","typ":"JWT"}""";
        var payloadJson = JsonSerializer.Serialize(new { sub = subject, aud = audience, exp = DateTimeOffset.UtcNow.AddMinutes(15).ToUnixTimeSeconds() });

        var headerB64 = Base64UrlEncode(Encoding.UTF8.GetBytes(headerJson));
        var payloadB64 = Base64UrlEncode(Encoding.UTF8.GetBytes(payloadJson));
        var signingInput = $"{headerB64}.{payloadB64}";

        using var hmac = new HMACSHA256(hmacKey);
        var sig = hmac.ComputeHash(Encoding.UTF8.GetBytes(signingInput));
        return $"{signingInput}.{Base64UrlEncode(sig)}";
    }

    public static bool VerifySignedSessionTokenOffline(
        string token,
        string expectedAudience,
        byte[] hmacKey,
        out string? subject,
        out string? error)
    {
        subject = null;
        error = null;

        var parts = token.Split('.');
        if (parts.Length != 3)
        {
            error = "Formato de token inválido.";
            return false;
        }

        var headerDoc = JsonDocument.Parse(Base64UrlDecode(parts[0]));
        var alg = headerDoc.RootElement.TryGetProperty("alg", out var algEl) ? algEl.GetString() : null;
        if (!string.Equals(alg, "HS256", StringComparison.Ordinal))
        {
            error = $"Algoritmo rechazado ('{alg ?? "none"}'); se esperaba HS256.";
            return false;
        }

        var signingInput = Encoding.UTF8.GetBytes($"{parts[0]}.{parts[1]}");
        var providedSig = Base64UrlDecode(parts[2]);
        using var hmac = new HMACSHA256(hmacKey);
        var expectedSig = hmac.ComputeHash(signingInput);

        if (!CryptographicOperations.FixedTimeEquals(providedSig, expectedSig))
        {
            error = "Firma inválida.";
            return false;
        }

        var payloadDoc = JsonDocument.Parse(Base64UrlDecode(parts[1]));
        var aud = payloadDoc.RootElement.TryGetProperty("aud", out var audEl) ? audEl.GetString() : null;
        if (!string.Equals(aud, expectedAudience, StringComparison.Ordinal))
        {
            error = $"Audiencia inválida '{aud}'; se esperaba '{expectedAudience}'.";
            return false;
        }

        subject = payloadDoc.RootElement.TryGetProperty("sub", out var subEl) ? subEl.GetString() : null;
        return !string.IsNullOrWhiteSpace(subject);
    }

    private static string Base64UrlEncode(byte[] bytes)
        => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] Base64UrlDecode(string input)
    {
        var padded = input.Replace('-', '+').Replace('_', '/');
        padded = (padded.Length % 4) switch
        {
            2 => padded + "==",
            3 => padded + "=",
            _ => padded
        };
        return Convert.FromBase64String(padded);
    }
}
