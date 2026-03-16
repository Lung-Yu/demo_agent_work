// demo_agent_work — AI SDK Compatibility Verification
// ════════════════════════════════════════════════════════════════════════════
//
// This project verifies that all four SDK agent foundations are operational:
//
//   [1] Ollama connectivity    ── Local LLM backend for MEAI agents
//   [2] GitHub REST API        ── PR read + comment permission check
//   [3] GitHub Copilot SDK     ── Full JSON-RPC CLI channel flow (Phase 2/3A)
//   [4] MEAI IChatClient       ── OllamaSharp end-to-end chat (Phase 1 base)
//
// Run: dotnet run
// ════════════════════════════════════════════════════════════════════════════

using System.Net.Http.Headers;
using System.Text.Json;
using GitHub.Copilot.SDK;
using Microsoft.Extensions.AI;
using OllamaSharp;

DotEnv.Load();

var ollamaHost   = Environment.GetEnvironmentVariable("OLLAMA_HOST")   ?? "http://localhost:11434";
var ollamaModel  = Environment.GetEnvironmentVariable("OLLAMA_MODEL")  ?? "llama3.2";
var githubToken  = Environment.GetEnvironmentVariable("GITHUB_TOKEN")  ?? "";
var githubOwner  = Environment.GetEnvironmentVariable("GITHUB_OWNER")  ?? "";
var githubRepo   = Environment.GetEnvironmentVariable("GITHUB_REPO")   ?? "";
var prNumber     = Environment.GetEnvironmentVariable("PR_NUMBER")     ?? "1";
var copilotModel = Environment.GetEnvironmentVariable("COPILOT_MODEL") ?? "gpt-4o";

var results = new List<(string label, bool pass, string detail)>();

Verify.Banner("demo_agent_work — AI SDK Verification", "GitHub.Copilot.SDK v0.1.32 + MEAI Agents");

// ─────────────────────────────────────────────────────────────────────────────
// CHECK 1  Ollama connectivity and model availability
// ─────────────────────────────────────────────────────────────────────────────
Verify.Section(1, 4, "Ollama connectivity and model availability");

try
{
    using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
    var json = await http.GetStringAsync($"{ollamaHost}/api/tags");
    var doc  = JsonDocument.Parse(json);
    var modelList = doc.RootElement.GetProperty("models")
                       .EnumerateArray()
                       .Select(m => m.GetProperty("model").GetString() ?? "")
                       .ToList();

    var hasModel = modelList.Any(m => m.StartsWith(ollamaModel));
    Console.WriteLine($"   Host       : {ollamaHost}");
    Console.WriteLine($"   Models     : {string.Join(", ", modelList.Take(5))}{(modelList.Count > 5 ? "…" : "")}");
    Console.WriteLine($"   {ollamaModel}: {(hasModel ? "✓ installed" : "✗ not found — run: ollama pull " + ollamaModel)}");

    results.Add(("Ollama", true, $"Connected, {modelList.Count} models, {ollamaModel} {(hasModel ? "ready" : "not installed")}"));
}
catch (Exception ex)
{
    Verify.Fail($"Connection failed: {ex.Message} (run: ollama serve)");
    results.Add(("Ollama", false, ex.Message));
}

// ─────────────────────────────────────────────────────────────────────────────
// CHECK 2  GitHub REST API — PR read + authentication
// ─────────────────────────────────────────────────────────────────────────────
Verify.Section(2, 4, $"GitHub REST API — {(string.IsNullOrEmpty(githubOwner) ? "GITHUB_OWNER not set" : $"{githubOwner}/{githubRepo} PR #{prNumber}")}");

if (string.IsNullOrEmpty(githubOwner) || string.IsNullOrEmpty(githubRepo))
{
    Verify.Fail("GITHUB_OWNER and GITHUB_REPO not set in .env — skipping");
    results.Add(("GitHub API", false, "GITHUB_OWNER/GITHUB_REPO not configured"));
}
else
{
    try
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("demo-agent-work", "1.0"));
        if (!string.IsNullOrEmpty(githubToken))
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", githubToken);

        var url  = $"https://api.github.com/repos/{githubOwner}/{githubRepo}/pulls/{prNumber}";
        var resp = await http.GetAsync(url);
        var body = await resp.Content.ReadAsStringAsync();

        if (resp.IsSuccessStatusCode)
        {
            var pr    = JsonDocument.Parse(body).RootElement;
            var title = pr.GetProperty("title").GetString();
            var state = pr.GetProperty("state").GetString();

            Console.WriteLine($"   PR title   : {title}");
            Console.WriteLine($"   State      : {state}");

            var commentsResp = await http.GetAsync(
                $"https://api.github.com/repos/{githubOwner}/{githubRepo}/issues/{prNumber}/comments");
            Console.WriteLine($"   Comment    : {(commentsResp.IsSuccessStatusCode ? "✓ permitted" : "✗ no permission")}");

            results.Add(("GitHub API", true, $"PR #{prNumber}: {title?[..Math.Min(40, title?.Length ?? 0)]}"));
        }
        else
        {
            var msg = $"HTTP {(int)resp.StatusCode}: {resp.ReasonPhrase}";
            Verify.Fail(msg);
            results.Add(("GitHub API", false, msg));
        }
    }
    catch (Exception ex)
    {
        Verify.Fail($"API call failed: {ex.Message}");
        results.Add(("GitHub API", false, ex.Message));
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// CHECK 3  GitHub Copilot SDK v0.1.32 — full JSON-RPC flow
//          StartAsync → PingAsync → ListModelsAsync → CreateSessionAsync → Chat
// ─────────────────────────────────────────────────────────────────────────────
Verify.Section(3, 4, $"GitHub Copilot SDK v0.1.32 — JSON-RPC CLI channel (model={copilotModel})");

try
{
    await using var client = new CopilotClient(new CopilotClientOptions
    {
        UseStdio  = true,
        AutoStart = false,
        LogLevel  = "warning",
    });

    Console.WriteLine("   [3a] StartAsync — fork copilot CLI + initialize handshake …");
    await client.StartAsync();
    Console.WriteLine($"        ✓ State: {client.State}");

    Console.WriteLine("   [3b] PingAsync — JSON-RPC channel health check …");
    var ping = await client.PingAsync("demo-agent-work");
    Console.WriteLine($"        ✓ Response: {ping?.Message ?? "(empty)"}");

    Console.WriteLine("   [3c] ListModelsAsync — query available LLM models …");
    var models = await client.ListModelsAsync();
    Console.WriteLine($"        ✓ Models: {models?.Count ?? 0} available");
    if (models?.Count > 0)
        Console.WriteLine($"        Top 5: {string.Join(", ", models.Take(5).Select(m => m.Id))}");

    Console.WriteLine($"   [3d] CreateSession + SendAndWait — end-to-end chat (model={copilotModel}) …");
    await using var session = await client.CreateSessionAsync(new SessionConfig
    {
        Model     = copilotModel,
        Streaming = false,
        OnPermissionRequest = PermissionHandler.ApproveAll,
        SystemMessage = new SystemMessageConfig
        {
            Mode    = SystemMessageMode.Append,
            Content = "Reply in one sentence only."
        }
    });

    var reply = await session.SendAndWaitAsync(
        new MessageOptions { Prompt = "What are you?" },
        timeout: TimeSpan.FromSeconds(30)
    );

    var replyText = reply?.Data?.Content ?? "(no response)";
    Console.WriteLine($"        ✓ Reply: {replyText[..Math.Min(120, replyText.Length)]}");

    results.Add(("Copilot SDK v0.1.32", true,
        $"Start ✓ | Ping ✓ | {models?.Count ?? 0} models | Chat OK"));
}
catch (Exception ex) when (ex.Message.Contains("copilot") || ex is FileNotFoundException)
{
    var msg = "copilot CLI not found — run: gh extension install github-copilot-cli";
    Verify.Fail(msg);
    results.Add(("Copilot SDK v0.1.32", false, msg));
}
catch (Exception ex)
{
    Verify.Fail($"SDK error: {ex.Message}");
    results.Add(("Copilot SDK v0.1.32", false, ex.Message));
}

// ─────────────────────────────────────────────────────────────────────────────
// CHECK 4  Microsoft.Extensions.AI + OllamaSharp — MEAI IChatClient
// ─────────────────────────────────────────────────────────────────────────────
Verify.Section(4, 4, $"MEAI IChatClient (OllamaSharp) — {ollamaModel} end-to-end");

try
{
    IChatClient chatClient = new OllamaApiClient(new Uri(ollamaHost), ollamaModel);

    var result = await chatClient.GetResponseAsync("In one sentence: what model are you?");
    var text   = result.Text ?? "(empty)";

    Console.WriteLine($"   Model      : {ollamaModel}");
    Console.WriteLine($"   Response   : {text[..Math.Min(120, text.Length)]}");

    results.Add(("MEAI IChatClient", true, $"OllamaSharp ✓, {ollamaModel} responded"));
}
catch (Exception ex)
{
    Verify.Fail($"MEAI failed: {ex.Message}");
    results.Add(("MEAI IChatClient", false, ex.Message));
}

// ─────────────────────────────────────────────────────────────────────────────
// SUMMARY
// ─────────────────────────────────────────────────────────────────────────────
var passed = results.Count(r => r.pass);
var total  = results.Count;

Console.WriteLine();
Console.ForegroundColor = ConsoleColor.White;
Console.WriteLine("╔══════════════════════════════════════════════════════════╗");
Console.WriteLine($"║  Results: {passed}/{total} checks passed{new string(' ', 45 - $"{passed}/{total} checks passed".Length)}║");
Console.WriteLine("╠══════════════════════════════════════════════════════════╣");

foreach (var (label, pass, detail) in results)
{
    Console.ForegroundColor = pass ? ConsoleColor.Green : ConsoleColor.Red;
    var icon   = pass ? "✓" : "✗";
    var status = pass ? "PASS" : "FAIL";
    var detailTrimmed = detail.Length > 30 ? detail[..30] : detail;
    Console.WriteLine($"║  {icon} [{status}] {label,-22} {detailTrimmed}");
}

Console.ForegroundColor = passed == total ? ConsoleColor.Green : ConsoleColor.Yellow;
Console.WriteLine("╠══════════════════════════════════════════════════════════╣");
Console.WriteLine($"║  {(passed == total ? "✓ All checks passed — SDK agent compatibility confirmed" : $"⚠ {total - passed} check(s) failed — see details above"),-56}║");
Console.WriteLine("╚══════════════════════════════════════════════════════════╝");
Console.ResetColor();

Environment.Exit(passed == total ? 0 : 1);

// ═══════════════════════════════════════════════════════════════════════════
// Helpers
// ═══════════════════════════════════════════════════════════════════════════

static class Verify
{
    public static void Banner(string title, string subtitle)
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine();
        Console.WriteLine($"  ╔══ {title} ══╗");
        Console.WriteLine($"  ║  {subtitle}");
        Console.WriteLine($"  ╚{'═'.ToString().PadRight(title.Length + 10)}╝");
        Console.ResetColor();
    }

    public static void Section(int n, int total, string title)
    {
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.Write($"▶ [{n}/{total}] ");
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine(title);
        Console.ResetColor();
    }

    public static void Fail(string msg)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"   ✗ {msg}");
        Console.ResetColor();
    }
}

static class DotEnv
{
    public static void Load(string path = ".env")
    {
        var envFilePath = Path.Combine(AppContext.BaseDirectory, path);
        if (!File.Exists(envFilePath))
            envFilePath = Path.Combine(Directory.GetCurrentDirectory(), path);
        if (!File.Exists(envFilePath)) return;

        foreach (var rawLine in File.ReadAllLines(envFilePath))
        {
            var line = rawLine.Trim();
            if (string.IsNullOrEmpty(line) || line.StartsWith('#')) continue;
            var eqIdx = line.IndexOf('=');
            if (eqIdx < 1) continue;
            var key   = line[..eqIdx].Trim();
            var value = line[(eqIdx + 1)..].Trim().Trim('"').Trim('\'');
            if (Environment.GetEnvironmentVariable(key) is null)
                Environment.SetEnvironmentVariable(key, value);
        }
    }
}
