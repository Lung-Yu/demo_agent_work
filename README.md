# demo_agent_work

> **AI Agentic Demo** — 驗證 GitHub Copilot SDK v0.1.32 + Microsoft.Extensions.AI Agents 規格相容性

此 Repo 由 AI Agent 自動建立（透過 `gh` CLI），用於驗證以下環境全數就緒：

## 驗證項目

| # | 項目 | SDK / 套件 | 結果 |
|---|------|-----------|------|
| 1 | Ollama 本機 LLM | OllamaSharp 5.4.23 | ✅ PASS |
| 2 | GitHub REST API PR 讀取 + 留言 | `System.Net.Http` | ✅ PASS |
| 3 | GitHub Copilot SDK JSON-RPC 完整流程 | `GitHub.Copilot.SDK v0.1.32` | ✅ PASS |
| 4 | MEAI IChatClient 端對端對話 | `Microsoft.Extensions.AI` | ✅ PASS |

## 快速執行

```bash
# 1. 複製 .env.example → .env 並填入真實值
cp .env.example .env

# 2. 執行驗證
dotnet run
```

## 驗證輸出範例

```
▶ [1/4] Ollama 連線與模型可用性
   主機    : http://localhost:11434
   模型清單: llama3.2:latest, llama3.1:8b, qwen2.5-coder:7b
   llama3.2: ✓ 已安裝

▶ [2/4] GitHub REST API — Lung-Yu/gtalent_special_topics PR #3
   PR 標題 : build(deps): bump com.mysql:mysql-connector-j from 8.0.33 to 8.2.0
   狀態    : open
   留言權限: ✓ 有權限

▶ [3/4] GitHub Copilot SDK v0.1.32 — JSON-RPC CLI 通道
   [3a] StartAsync  ✓ 連線狀態: Connected
   [3b] PingAsync   ✓ 回應: pong: verify-all
   [3c] ListModelsAsync ✓ 模型數量: 18
   [3d] SendAndWaitAsync ✓ 模型回應: 我是 GitHub Copilot CLI...

▶ [4/4] MEAI IChatClient (OllamaSharp) — llama3.2 端對端對話
   模型    : llama3.2
   回應    : 我是一種語言模型。

╔══════════════════════════════════════════════════════════╗
║  驗證結果：4/4 項通過                                    ║
║  ✓ 全部通過！所有 SDK 代理人規格相容性確認               ║
╚══════════════════════════════════════════════════════════╝
```

## 前置需求

- [.NET 9 SDK](https://dotnet.microsoft.com/download)
- [Ollama](https://ollama.com/) — `ollama serve` + `ollama pull llama3.2`
- [GitHub CLI](https://cli.github.com/) + `gh auth login`
- GitHub Copilot 訂閱（用於 Copilot SDK 驗證）
- `gh extension install github-copilot-cli`

## 相關專案

此驗證套件來自 [ai-agentic-demo](https://github.com/Lung-Yu/ai-agentic-demo) — Phase 8.VerifyAll
AI Agentic Demo
