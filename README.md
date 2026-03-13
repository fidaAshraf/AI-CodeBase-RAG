# AI Codebase Assistant

A production-style **Retrieval-Augmented Generation (RAG)** web application that allows developers to upload or connect a GitHub repository and ask natural-language questions about the codebase. Built with **ASP.NET Core (.NET 8)** and **OpenAI-compatible APIs**.

---

## Table of Contents

1. [Architecture](#architecture)
2. [RAG Pipeline](#rag-pipeline)
3. [Project Structure](#project-structure)
4. [Prerequisites](#prerequisites)
5. [Setup & Configuration](#setup--configuration)
6. [Running Locally](#running-locally)
7. [API Reference](#api-reference)
8. [Example Query Flow](#example-query-flow)
9. [Extending the Project](#extending-the-project)

---

## Architecture

The solution follows **Clean Architecture** with four layers:

```
┌─────────────────────────────────────────────────┐
│                    API Layer                    │  ← HTTP Controllers, Middleware, wwwroot UI
├─────────────────────────────────────────────────┤
│              Application Layer                  │  ← Services, DTOs, Orchestration
├─────────────────────────────────────────────────┤
│                Domain Layer                     │  ← Entities, Interfaces (no dependencies)
├─────────────────────────────────────────────────┤
│            Infrastructure Layer                 │  ← EF Core, OpenAI HTTP, Git, Vector Store
└─────────────────────────────────────────────────┘
```

**Dependency rule:** inner layers never depend on outer layers. Infrastructure and API depend on Application, which depends on Domain.

---

## RAG Pipeline

```
User Question
      │
      ▼
┌─────────────────────┐
│  Embed Question     │  text-embedding-3-small → float[1536]
└─────────┬───────────┘
          │
          ▼
┌─────────────────────┐
│  Vector Search      │  Cosine similarity against all stored chunks
│  (InMemoryVectorStore)│  Top-K most relevant chunks returned
└─────────┬───────────┘
          │
          ▼
┌─────────────────────┐
│  Build Context      │  Format chunks as numbered Markdown code blocks
└─────────┬───────────┘
          │
          ▼
┌─────────────────────┐
│  LLM Chat           │  gpt-4o-mini: system prompt + context + question
└─────────┬───────────┘
          │
          ▼
     Answer + Source References
```

### Repository Ingestion Pipeline

```
GitHub URL
    │
    ▼
git clone --depth 1        (via GitService using local git binary)
    │
    ▼
Enumerate files            (filtered by extension, excluding node_modules etc.)
    │
    ▼
Chunk each file            (CodeChunkingService: ~750 token chunks, 5-line overlap)
    │
    ▼
Batch embed chunks         (OpenAI embeddings API, 20 per batch)
    │
    ▼
Persist to SQL Server      (EF Core, embeddings as nvarchar(max) JSON)
    │
    ▼
Rebuild InMemoryVectorStore
    │
    ▼
Delete cloned repo temp dir
```

---

## Project Structure

```
RagSystem/
├── src/
│   ├── Domain/                          Pure domain — no external dependencies
│   │   ├── Entities/
│   │   │   ├── Repository.cs            Aggregate root: repo metadata + status
│   │   │   └── CodeChunk.cs             Code fragment with embedding storage
│   │   ├── Enums/
│   │   │   └── IndexingStatus.cs        Pending | Processing | Completed | Failed
│   │   └── Interfaces/
│   │       ├── IRepositoryRepository.cs
│   │       ├── ICodeChunkRepository.cs
│   │       ├── IEmbeddingService.cs
│   │       ├── IVectorStore.cs
│   │       └── IChatService.cs
│   │
│   ├── Application/                     Business logic, no infrastructure concerns
│   │   ├── DTOs/                        Request/response records
│   │   ├── Options/
│   │   │   └── IngestionOptions.cs      Configures chunking & ingestion
│   │   ├── Services/
│   │   │   ├── ICodeChunkingService.cs
│   │   │   ├── IGitService.cs
│   │   │   ├── IRepositoryIngestionService.cs
│   │   │   ├── IRagQueryService.cs
│   │   │   ├── IDocumentationService.cs
│   │   │   ├── CodeChunkingService.cs   Line-based chunking with overlap
│   │   │   ├── RepositoryIngestionService.cs  Full ingestion orchestration
│   │   │   ├── RagQueryService.cs       Embed → search → LLM → answer
│   │   │   └── DocumentationService.cs  LLM-generated file documentation
│   │   └── DependencyInjection.cs
│   │
│   ├── Infrastructure/                  External-facing implementations
│   │   ├── Data/
│   │   │   ├── AppDbContext.cs          EF Core DbContext
│   │   │   └── Configurations/          Fluent API entity configs
│   │   ├── Repositories/               EF Core CRUD implementations
│   │   ├── Services/
│   │   │   ├── OpenAIEmbeddingService.cs  HttpClient → /v1/embeddings
│   │   │   ├── OpenAIChatService.cs       HttpClient → /v1/chat/completions
│   │   │   ├── InMemoryVectorStore.cs     Cosine similarity vector search
│   │   │   └── GitService.cs             Shells out to local git binary
│   │   ├── Options/
│   │   │   └── OpenAIOptions.cs
│   │   └── DependencyInjection.cs
│   │
│   └── Api/                             ASP.NET Core Web API host
│       ├── Controllers/
│       │   ├── RepoController.cs        POST /api/repo/index, GET /api/repo
│       │   ├── QueryController.cs       POST /api/query
│       │   └── FilesController.cs       GET /api/files/{id}
│       ├── Middleware/
│       │   └── ExceptionHandlingMiddleware.cs
│       ├── wwwroot/
│       │   └── index.html               Single-page UI (vanilla HTML/JS)
│       ├── Program.cs
│       ├── appsettings.json
│       └── appsettings.Development.json
│
├── RagSystem.sln
├── .gitignore
├── .env.example
└── README.md
```

---

## Prerequisites

| Requirement | Notes |
|---|---|
| **.NET 8 SDK** | [download](https://dotnet.microsoft.com/download/dotnet/8) |
| **SQL Server** | LocalDB (included with VS), SQL Express, or full SQL Server |
| **git** | Must be on `PATH` — used by `GitService` to clone repos |
| **OpenAI API key** | Or any OpenAI-compatible service (Azure OpenAI, Ollama, etc.) |

---

## Setup & Configuration

### 1. Clone this repository

```bash
git clone <this-repo-url>
cd RagSystem
```

### 2. Set your OpenAI API key

**Option A — appsettings.Development.json** (recommended for local development):

```json
{
  "OpenAI": {
    "ApiKey": "sk-..."
  }
}
```

**Option B — Environment variable** (recommended for CI/CD and production):

```bash
# Windows PowerShell
$env:OpenAI__ApiKey = "sk-..."

# Linux / macOS
export OpenAI__ApiKey="sk-..."
```

**Option C — .NET User Secrets** (no files on disk):

```bash
cd src/Api
dotnet user-secrets set "OpenAI:ApiKey" "sk-..."
```

### 3. Configure the database (optional)

The default connection uses **SQL Server LocalDB**, which ships with Visual Studio.
To use a different server, update `ConnectionStrings:DefaultConnection` in `appsettings.json` or via environment variable:

```
ConnectionStrings__DefaultConnection=Server=myserver;Database=RagSystemDb;...
```

### 4. Using Azure OpenAI or Ollama

```json
{
  "OpenAI": {
    "BaseUrl": "https://<resource>.openai.azure.com/openai/deployments/<deployment>",
    "ApiKey": "<your-azure-key>",
    "EmbeddingModel": "text-embedding-3-small",
    "ChatModel": "gpt-4o-mini"
  }
}
```

For Ollama (local models):

```json
{
  "OpenAI": {
    "BaseUrl": "http://localhost:11434",
    "ApiKey": "ollama",
    "EmbeddingModel": "nomic-embed-text",
    "ChatModel": "llama3"
  }
}
```

---

## Running Locally

```bash
# From the solution root:
dotnet run --project src/Api

# Or with explicit environment:
ASPNETCORE_ENVIRONMENT=Development dotnet run --project src/Api
```

The application starts on **http://localhost:5000**.

| URL | Description |
|---|---|
| `http://localhost:5000` | Web UI |
| `http://localhost:5000/swagger` | Swagger / OpenAPI explorer |

> **Database:** The schema is created automatically on first startup via `EnsureCreated()`.
> For production, replace this with proper EF Core migrations:
> ```bash
> dotnet ef migrations add InitialCreate --project src/Infrastructure --startup-project src/Api
> dotnet ef database update --project src/Infrastructure --startup-project src/Api
> ```

---

## API Reference

### `POST /api/repo/index`

Index a GitHub repository.

**Request body:**
```json
{
  "repoUrl": "https://github.com/owner/repo",
  "branch": "main"
}
```

**Response `200 OK`:**
```json
{
  "repositoryId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "chunksIndexed": 847,
  "message": "Repository indexed successfully with 847 chunks."
}
```

---

### `GET /api/repo`

List all indexed repositories.

---

### `GET /api/repo/{id}`

Get details of a specific repository.

---

### `DELETE /api/repo/{id}`

Delete a repository and all its indexed data.

---

### `POST /api/query`

Ask a natural-language question about an indexed repository.

**Request body:**
```json
{
  "repositoryId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "question": "Where is authentication implemented?",
  "topK": 5
}
```

**Response `200 OK`:**
```json
{
  "answer": "Authentication is implemented in `src/Auth/JwtMiddleware.cs` ...",
  "sources": [
    {
      "filePath": "src/Auth/JwtMiddleware.cs",
      "contentSnippet": "public class JwtMiddleware ...",
      "language": "csharp",
      "startLine": 12,
      "endLine": 65,
      "relevanceScore": 0.921
    }
  ],
  "repositoryId": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```

---

### `GET /api/files/{repositoryId}`

List all indexed file paths for a repository.

---

### `GET /api/files/{repositoryId}/docs?filePath=src/Auth/JwtMiddleware.cs`

Generate LLM-powered Markdown documentation for a specific file.

---

## Example Query Flow

```
User: "Where is authentication implemented?"

1. Embed question  →  float[1536] vector
2. Cosine search   →  Top 5 chunks from all indexed files
   - src/Auth/JwtMiddleware.cs  L12–65   (0.921 match)
   - src/Auth/TokenService.cs   L5–48    (0.887 match)
   - src/Controllers/AuthController.cs L22–90 (0.841 match)
   ...
3. Build context   →  Markdown code blocks with file+line metadata
4. LLM call        →  gpt-4o-mini with system prompt + context + question
5. Response        →  Explanation referencing file paths and code
```

---

## Extending the Project

| Feature | How |
|---|---|
| **Persistent vector DB** | Swap `InMemoryVectorStore` for [Qdrant](https://qdrant.tech) or PostgreSQL + pgvector |
| **Stream LLM responses** | Use Server-Sent Events (SSE) in `OpenAIChatService` |
| **Re-ranking** | Add a cross-encoder re-ranking step after vector retrieval |
| **Multi-repo search** | Pass `null` for `repositoryId` and search across all repos |
| **Auth / multi-tenant** | Add ASP.NET Core Identity or JWT bearer authentication |
| **Background indexing** | Move `RepositoryIngestionService` to a `BackgroundService` or Azure Service Bus consumer |
| **EF Migrations** | Run `dotnet ef migrations add Initial --project src/Infrastructure --startup-project src/Api` |
