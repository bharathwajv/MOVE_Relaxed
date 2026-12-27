# Niro.AI

Niro.AI is a provider-agnostic AI library for .NET 10. It gives you one set of abstractions for:

- tool-calling **agents** (the model calls your C# methods in a loop),
- single **chat completions**, including structured JSON output,
- **embeddings**,
- **image and video generation**,
- **classifications** (yes/no probability, choice, and score) through Jev.

The same agent code and saved conversation history work with OpenAI, Google Gemini, Anthropic Claude and DeepSeek, and you can switch provider in the middle of a conversation.

The core package, `Niro.AI`, has no LLM SDK dependency (only `Microsoft.Extensions.*` abstractions). Each provider lives in its own package.

---

## Contents

1. [Package layout](#package-layout)
2. [Installation](#installation)
3. [Configuration](#configuration)
4. [DI registration and resolution](#di-registration-and-resolution)
5. [Agents and tools](#agents-and-tools)
6. [Chat completion and structured JSON](#chat-completion-and-structured-json)
7. [Embeddings](#embeddings)
8. [Image and video generation](#image-and-video-generation)
9. [Classifications](#classifications)
10. [Provider notes and caveats](#provider-notes-and-caveats)
11. [Adding a new provider](#adding-a-new-provider)
12. [Testing](#testing)

---

## Package layout

| Package | SDK dependency | Registers | Install when |
|---|---|---|---|
| `Niro.AI` | none | contracts, tool loop, tool schemas, DI helpers, `IAgentOrchestratorFactory`, `IGenerationProviderRegistry` | always (pulled in by every provider package) |
| `Niro.AI.OpenAI` | `OpenAI` 2.14.0 | agent, chat, embeddings, images | you use OpenAI, Azure OpenAI or an OpenAI-compatible server |
| `Niro.AI.Gemini` | `Google.GenAI` 1.22.0 | agent, chat, embeddings, images, video | you use the Gemini Developer API or Gemini Enterprise (Vertex AI) |
| `Niro.AI.Anthropic` | `tryAGI.Anthropic` 3.8.3 | agent, chat | you use Claude |
| `Niro.AI.DeepSeek` | `Ater.DeepSeek.Core` 1.6.1 | agent, chat (streaming) | you use DeepSeek |
| `Niro.AI.Jev` | none (HTTP) | classifications | you use TypeSafe Jev (System One) |

`Niro.AI.Anthropic` depends on **tryAGI's** community SDK (`tryAGI.Anthropic`, C# namespace `Anthropic`). The plain `Anthropic` NuGet id is Anthropic's official SDK, which is a different package with a different API.

All public types live in the `Niro.AI.*` namespaces (`Niro.AI.Agent`, `Niro.AI.Tools`, `Niro.AI.Chat`, `Niro.AI.Embeddings`, `Niro.AI.Generation`, `Niro.AI.Classifications`, `Niro.AI.Attributes`). The `Add*AI` registration methods are in `Microsoft.Extensions.DependencyInjection`.

### Architecture

```mermaid
flowchart TD
    Host[HostApp] --> Factory[IAgentOrchestratorFactory]
    Host --> Registry[IGenerationProviderRegistry]
    Host --> Chat[IChatCompletion keyed]
    Host --> Embed[IEmbedding keyed]
    Factory --> Orchestrator[IAgentOrchestrator keyed]
    Orchestrator --> Base[AgentOrchestratorBase tool loop]
    Base --> Context[ConversationContext neutral JSON]
    Base --> Tools[IToolProvider and ToolInvoker]
    Base --> CallModel[CallModelAsync per provider]
    CallModel --> OpenAIImpl[Niro.AI.OpenAI]
    CallModel --> GeminiImpl[Niro.AI.Gemini]
    CallModel --> AnthropicImpl[Niro.AI.Anthropic]
    CallModel --> DeepSeekImpl[Niro.AI.DeepSeek]
    Registry --> GenProvider[IGenerationProvider keyed]
    GenProvider --> OpenAIImpl
    GenProvider --> GeminiImpl
```

Every provider service is a **keyed singleton** whose key is the provider id from `ProviderIds`:

| Constant | Value | Config section |
|---|---|---|
| `ProviderIds.OpenAI` | `"openai"` | `AI:OpenAI` |
| `ProviderIds.Gemini` | `"gemini"` | `AI:Gemini` |
| `ProviderIds.Anthropic` | `"anthropic"` | `AI:Anthropic` |
| `ProviderIds.DeepSeek` | `"deepseek"` | `AI:DeepSeek` |
| `ProviderIds.Jev` | `"jev"` | `AI:Jev` |

The same id is also the value of `ProviderId` / `Capabilities.ProviderId` and the prefix of provider-owned metadata keys (for example `"gemini:thoughtSignature"`).

---

## Installation

### Option 1: project reference (same repo / solution)

```xml
<ItemGroup>
  <ProjectReference Include="..\Niro.AI\Niro.AI.OpenAI\Niro.AI.OpenAI.csproj" />
  <ProjectReference Include="..\Niro.AI\Niro.AI.Gemini\Niro.AI.Gemini.csproj" />
  <ProjectReference Include="..\Niro.AI\Niro.AI.Anthropic\Niro.AI.Anthropic.csproj" />
  <ProjectReference Include="..\Niro.AI\Niro.AI.DeepSeek\Niro.AI.DeepSeek.csproj" />
  <ProjectReference Include="..\Niro.AI\Niro.AI.Jev\Niro.AI.Jev.csproj" />
</ItemGroup>
```

A provider project already references `Niro.AI`, so you don't need to add the core project separately.

### Option 2: NuGet package from a local feed

Pack the core and the providers you need. `dotnet pack` turns the provider's project reference to `Niro.AI` into a NuGet dependency, so the versions must match.

```bash
cd Niro.AI
dotnet pack Niro.AI/Niro.AI.csproj                   -c Release -o ../artifacts/nuget -p:Version=1.0.0
dotnet pack Niro.AI.OpenAI/Niro.AI.OpenAI.csproj     -c Release -o ../artifacts/nuget -p:Version=1.0.0
dotnet pack Niro.AI.Gemini/Niro.AI.Gemini.csproj     -c Release -o ../artifacts/nuget -p:Version=1.0.0
dotnet pack Niro.AI.Anthropic/Niro.AI.Anthropic.csproj -c Release -o ../artifacts/nuget -p:Version=1.0.0
dotnet pack Niro.AI.DeepSeek/Niro.AI.DeepSeek.csproj -c Release -o ../artifacts/nuget -p:Version=1.0.0
dotnet pack Niro.AI.Jev/Niro.AI.Jev.csproj         -c Release -o ../artifacts/nuget -p:Version=1.0.0
```

Add the folder as a package source in the consuming solution (`nuget.config`):

```xml
<configuration>
  <packageSources>
    <add key="niro-local" value="../artifacts/nuget" />
  </packageSources>
</configuration>
```

Then install:

```bash
dotnet add package Niro.AI.OpenAI --version 1.0.0
dotnet add package Niro.AI.Gemini --version 1.0.0
dotnet add package Niro.AI.Anthropic --version 1.0.0
dotnet add package Niro.AI.DeepSeek --version 1.0.0
dotnet add package Niro.AI.Jev --version 1.0.0
```

### Option 3: private feed

Push the same `.nupkg` files to your feed (Azure Artifacts, GitHub Packages, etc.):

```bash
dotnet nuget push ../artifacts/nuget/*.nupkg --source <feed-url> --api-key <key>
```

This README is packed into the `Niro.AI` package (`PackageReadmeFile`), so it is shown on the package page.

---

## Configuration

Everything binds from the `AI` section. Keys are case-insensitive.

```json
{
  "AI": {
    "DefaultChatProvider": "openai",

    "OpenAI": {
      "ApiKey": "",
      "ChatModel": "gpt-4.1",
      "ImageModel": "gpt-image-1",
      "EmbeddingModel": "text-embedding-3-small",
      "Temperature": 0.7,
      "MaxOutputTokens": 2048,
      "Endpoint": null,
      "Organization": null,
      "Project": null
    },

    "Gemini": {
      "ApiKey": "",
      "ChatModel": "gemini-2.5-flash",
      "EmbeddingModel": "gemini-embedding-001",
      "ImageModel": "imagen-4.0-generate-001",
      "ImageEditModel": "gemini-2.5-flash-image",
      "MaskEditModel": "imagen-3.0-capability-001",
      "VideoModel": "veo-3.0-generate-001",
      "Enterprise": false,
      "Project": null,
      "Location": null
    },

    "Anthropic": {
      "ApiKey": "",
      "ChatModel": "claude-sonnet-4-6",
      "MaxOutputTokens": 4096,
      "BaseUrl": null
    },

    "DeepSeek": {
      "ApiKey": "",
      "ChatModel": "deepseek-flash",
      "MaxOutputTokens": 4096,
      "BaseUrl": null,
      "TimeoutSeconds": null
    },

    "Jev": {
      "ApiKey": "",
      "Model": "jev-latest",
      "BaseUrl": null,
      "TimeoutSeconds": 10
    }
  }
}
```

The model values above are the built-in defaults, so you can leave any of them out.

### Shared keys (`NiroProviderOptions`)

| Key | Used for |
|---|---|
| `ApiKey` | Provider credential. Missing keys throw `InvalidOperationException` naming the section, e.g. `Set 'AI:OpenAI:ApiKey'`, when the first service is resolved. |
| `ChatModel` | Default model for agents and `IChatCompletion`. |
| `ImageModel`, `VideoModel`, `EmbeddingModel` | Defaults for generation and embeddings. |
| `Temperature` | Default temperature (not sent when null). |
| `MaxOutputTokens` | Default output cap (required by Anthropic, so it defaults to 4096 there). |

### `AI:DefaultChatProvider`

Used by `IAgentOrchestratorFactory.Get()` when you don't pass a provider id. If it is not set and exactly one orchestrator is registered, that one is used; otherwise `Get()` throws.

### OpenAI-specific keys

| Key | Meaning |
|---|---|
| `Endpoint` | Base URL. Leave empty for `api.openai.com`. For **Azure OpenAI** (v1 API) use `https://<resource>.openai.azure.com/openai/v1/`. Any OpenAI-compatible server works the same way. |
| `Organization` | Sent as the `OpenAI-Organization` header. |
| `Project` | Sent as the `OpenAI-Project` header. |

With Azure OpenAI, `ChatModel`/`ImageModel`/`EmbeddingModel` are your **deployment names**.

### Gemini-specific keys

| Key | Meaning |
|---|---|
| `Enterprise` | `false` (default) uses the Gemini Developer API and requires `ApiKey`. `true` uses Gemini Enterprise (Vertex AI). |
| `Project`, `Location` | Enterprise only. When `Project` is set, the client uses Google **application default credentials** (`gcloud auth application-default login` locally, a service account in production) and ignores `ApiKey`. When `Project` is empty, enterprise mode uses `ApiKey` as an express-mode key. |
| `ImageEditModel` | Gemini image model used for annotation edits and image-to-image. |
| `MaskEditModel` | Imagen capability model used for mask inpainting (enterprise only). |

Gemini defaults are filled in by `GeminiProviderOptions.ApplyDefaults()`, which `AddGeminiAI` runs as a post-configure step.

### Anthropic-specific keys

| Key | Meaning |
|---|---|
| `BaseUrl` | API root, for example a proxy. The SDK appends `v1/messages`. Leave empty for `https://api.anthropic.com/`. |

### DeepSeek-specific keys

| Key | Meaning |
|---|---|
| `BaseUrl` | API root, for a proxy or a local OpenAI-compatible server. Leave empty for `https://api.deepseek.com/`. When set, `ApiKey` may be empty. |
| `TimeoutSeconds` | HttpClient timeout. Leave empty for the SDK default of 120 seconds. |

### Jev-specific keys

| Key | Meaning |
|---|---|
| `Model` | Default classification model. `jev-latest` is an alias; the result's `Model` is the concrete version the API resolved. |
| `BaseUrl` | API root. The client appends `v1/systemone`. Leave empty for `https://api.typesafe.ai/`. |
| `TimeoutSeconds` | HttpClient timeout. Default 10. |

Jev does not use `ChatModel`, `ImageModel`, `EmbeddingModel`, or `Temperature`.

### Secrets

Never commit API keys to `appsettings.json`. Leave `ApiKey` empty there and supply it from a secret store.

Local development with user-secrets:

```bash
dotnet user-secrets init --project Template.API
dotnet user-secrets set "AI:OpenAI:ApiKey" "sk-..." --project Template.API
dotnet user-secrets set "AI:Gemini:ApiKey" "..." --project Template.API
dotnet user-secrets set "AI:Anthropic:ApiKey" "sk-ant-..." --project Template.API
dotnet user-secrets set "AI:DeepSeek:ApiKey" "sk-..." --project Template.API
dotnet user-secrets set "AI:Jev:ApiKey" "ts_..." --project Template.API
```

Environment variables (containers, CI, App Service) use a double underscore for the section separator:

```bash
export AI__OpenAI__ApiKey="sk-..."
export AI__Gemini__ApiKey="..."
export AI__Anthropic__ApiKey="sk-ant-..."
export AI__DeepSeek__ApiKey="sk-..."
export AI__Jev__ApiKey="ts_..."
export AI__DefaultChatProvider="anthropic"
```

In production prefer a vault (Azure Key Vault, AWS Secrets Manager, GCP Secret Manager) plugged in as a configuration provider. For Gemini Enterprise, prefer a service account over an API key.

---

## DI registration and resolution

```csharp
builder.Services
    .AddOpenAIAI(builder.Configuration)
    .AddGeminiAI(builder.Configuration)
    .AddAnthropicAI(builder.Configuration)
    .AddDeepSeekAI(builder.Configuration)
    .AddJevAI(builder.Configuration);
```

Each `Add*AI` also calls `AddNiroAI`, which is idempotent. `AddNiroAI` registers `NiroAIOptions` (bound from `AI`), `IAgentOrchestratorFactory` and `IGenerationProviderRegistry`.

What each provider registers, keyed under its provider id:

| Method | `IAgentOrchestrator` | `IChatCompletion` | `IEmbedding` | `IGenerationProvider` | SDK client |
|---|---|---|---|---|---|
| `AddOpenAIAI` | yes | yes | yes | yes | keyed `OpenAIClient` |
| `AddGeminiAI` | yes | yes | yes | yes | keyed `Google.GenAI.Client` |
| `AddAnthropicAI` | yes | yes | no | no | keyed `AnthropicClient` |
| `AddDeepSeekAI` | yes | yes (`IStreamingChatCompletion`) | no | no | keyed `DeepSeekClient` |
| `AddJevAI` | no | no | no | no | keyed `JevClient` and `IClassification` |

The SDK client is registered with `TryAddKeyedSingleton`, so you can register your own client under the same key **before** calling `Add*AI` to customise it (custom `HttpClient`, retries, proxies):

```csharp
builder.Services.AddKeyedSingleton(ProviderIds.OpenAI, (sp, _) => new OpenAIClient(/* your options */));
builder.Services.AddOpenAIAI(builder.Configuration);
```

All services are singletons and the SDK clients are created lazily on first resolve.

### Resolving services

Inject a specific provider with `[FromKeyedServices]`:

```csharp
public sealed class Summarizer(
    [FromKeyedServices(ProviderIds.Anthropic)] IChatCompletion chat,
    [FromKeyedServices(ProviderIds.OpenAI)] IEmbedding embeddings) { }
```

Or pick one at runtime through the factory and the registry:

```csharp
public sealed class ChatService(IAgentOrchestratorFactory orchestrators, IGenerationProviderRegistry generators)
{
    public IAgentOrchestrator Default => orchestrators.Get();                  // AI:DefaultChatProvider
    public IAgentOrchestrator For(string id) => orchestrators.Get(id);         // throws if not registered
    public IReadOnlyList<string> Providers => orchestrators.AvailableProviders;

    public IGenerationProvider? VideoProvider =>
        generators.FindSupporting(GenerationOperation.TextToVideo).FirstOrDefault();
}
```

| `IAgentOrchestratorFactory` | |
|---|---|
| `AvailableProviders` | Provider ids with a registered orchestrator, in registration order. |
| `Get(string? providerId = null)` | Orchestrator for the id (case-insensitive), or the default when null/empty. Throws `InvalidOperationException` listing the available ids. |
| `TryGet(string providerId, out IAgentOrchestrator? orchestrator)` | Non-throwing lookup. |

| `IGenerationProviderRegistry` | |
|---|---|
| `Providers` | All registered generation providers. |
| `Get(id)` / `GetRequired(id)` | Lookup by id; `GetRequired` throws when missing. |
| `FindSupporting(operation, predicate?)` | Providers whose capabilities support the operation and match the optional filter. Routing and fallback policy is left to the host. |

---

## Agents and tools

### Defining tools

A tool provider implements `IToolProvider` and marks public instance methods with `[Tool(name, description)]`. The two interface methods are normally one-liners that use the reflection helpers `CreateTools()` and `InvokeToolAsync()`:

```csharp
using System.ComponentModel;
using System.Text.Json.Serialization;
using Niro.AI.Attributes;
using Niro.AI.Tools;

public enum Unit { Celsius, Fahrenheit }

public sealed class WeatherRequest
{
    [Required, Description("City name, e.g. 'Chennai'.")]
    public string City { get; set; } = "";

    [Description("Temperature unit.")]
    public Unit Unit { get; set; } = Unit.Celsius;

    [JsonPropertyName("days_ahead"), Description("0 = today.")]
    public int DaysAhead { get; set; }

    [Ignore]                         // never shown to the model
    public string? TenantId { get; set; }
}

public sealed class WeatherTools(IWeatherApi api) : IToolProvider
{
    public string Name => "weather-tools";   // must be unique app-wide: it is the schema cache key

    [Tool("GetWeather", "Returns the forecast for a city.")]
    public async Task<WeatherDto> GetWeather(WeatherRequest request, CancellationToken ct) =>
        await api.GetAsync(request.City, request.Unit, request.DaysAhead, ct);

    [Tool("GetTime", "Returns the current UTC time.")]
    public string GetTime() => DateTimeOffset.UtcNow.ToString("O");

    public Task<List<Tool>> GetTools(CancellationToken ct = default) => Task.FromResult(this.CreateTools());

    public Task<ToolResponse> ExecuteToolAsync(ToolRequest toolRequest, CancellationToken ct = default) =>
        this.InvokeToolAsync(toolRequest, ct);
}
```

**Tool method rules**

- Public instance method with `[Tool]`.
- Zero or one parameter, which must be a POCO **class** (not `string`, not a struct), plus an optional `CancellationToken`. Anything else makes `CreateTools` throw `InvalidOperationException`.
- Return types: `ToolResponse`, `Task<ToolResponse>`, `ValueTask<ToolResponse>`, `Task`/`ValueTask` (empty success), `string` (sent as-is), or any other value, which is serialized to JSON as a success.

**Schema rules** (`ToolSchemaBuilder`, also used for structured JSON output)

| C# | JSON schema |
|---|---|
| `string`, `char` | `string` |
| `bool` | `boolean` |
| integer types | `integer` |
| `decimal`, `double`, `float` | `number` |
| `DateTime`, `DateTimeOffset` / `DateOnly` / `TimeOnly`, `TimeSpan` / `Guid` / `Uri` | `string` with `format` `date-time` / `date` / `time` / `uuid` / `uri` |
| enum | `string` with `enum` = member names |
| arrays, `IEnumerable<T>` | `array` with `items` |
| dictionaries | `object` (no properties) |
| other classes and structs | nested `object` (recursive types stop at `object`) |

- Property names are camelCase unless `[JsonPropertyName]` is set.
- `[Description]` (`System.ComponentModel`) becomes the property description.
- A property is **required** when it has `Niro.AI.Attributes.RequiredAttribute`, `System.ComponentModel.DataAnnotations.RequiredAttribute` or `[JsonRequired]`. If you import both `Niro.AI.Attributes` and `System.ComponentModel.DataAnnotations`, qualify `[Required]` to avoid an ambiguity error.
- `[Ignore]` (`Niro.AI.Attributes`) or `[JsonIgnore]` removes the property from the schema.
- Nullable value types map to their underlying type.

**Invocation rules** (`ToolInvoker.InvokeToolAsync`)

- Tool names match case-insensitively. An unknown tool returns `ToolResponse(false, "Unknown tool '...'.")`.
- Arguments are deserialized case-insensitively, with enums read from strings and numbers read from strings. Invalid JSON returns a failed `ToolResponse` instead of throwing. Blank arguments are treated as `{}`.
- Exceptions thrown by your tool method propagate out of `InvokeToolAsync`. The agent loop catches them (see below).

You can also implement `GetTools`/`ExecuteToolAsync` by hand (for dynamic tools); the loop only needs the `Tool` schema list and a `ToolResponse`.

Tool schemas are cached process-wide per `IToolProvider.Name` (`ToolSchemaCache`), and each provider caches its SDK conversion under `providerId:Name`. A schema change needs a restart or `ToolSchemaCache.Clear()`.

### Running an agent turn

```csharp
var orchestrator = factory.Get();                           // or factory.Get(ProviderIds.Gemini)
var context = orchestrator.CreateConversationContext(savedHistory);   // null for a new session

IExecutionResult result = await orchestrator.ExecuteAsync(
    context,
    toolProvider: weatherTools,                             // null for no tools
    instructions: "You are a helpful travel assistant.",
    prompt: "Do I need an umbrella in Chennai tomorrow?",
    options: new AgentRunOptions { MaxIterations = 6 },
    ct: cancellationToken);

await store.SaveAsync(sessionId, context.Save(), cancellationToken);
Console.WriteLine(result.Result);
```

`ExecuteAsync(IConversationContext context, IToolProvider? toolProvider, string instructions, string prompt, AgentRunOptions? options = null, CancellationToken ct = default)`:

1. Adds `prompt` as a user message to `context` (the context is mutated in place).
2. Trims history if `MaxHistoryMessages` is set.
3. Calls the model. If it requests tools, stores the assistant tool-call message, runs every tool, stores each result, and calls the model again.
4. Stops when the model answers without tool calls, and stores that answer.

`instructions` are sent on every model call and are **never** stored in the history, so you can change them between turns.

**Loop guarantees** (implemented once in `AgentOrchestratorBase` for every provider)

- At most `MaxIterations` model calls per turn (minimum 1). When the limit is hit, `Result` is `FallbackResult`, `MaxIterationsReached` is `true`, and the fallback text is stored as the assistant reply.
- A tool that throws becomes `ToolResponse(false, "Error: <message>")` and is fed back to the model, which can recover. Caller cancellation (`OperationCanceledException` with a cancelled token) is rethrown.
- A tool call to a `null` tool provider is answered with `"Tool '...' is not available."`.
- Tool calls with no id get a generated `call_<guid>` id; blank arguments become `{}`.
- The assistant tool-call message is always stored before its tool results.
- Each iteration and tool call is logged at Information level with token counts and timings.

If the model call itself throws (network, auth, rate limit), the exception propagates. By then the context already contains the new user message, so don't save it in that case (`AgentBase` doesn't, because the save runs after `ExecuteAsync`).

### `ExecutionResult` and tokens

| Property | Meaning |
|---|---|
| `Result` | Final assistant text (or `FallbackResult`). |
| `ToolCalls` | Names of the tools called, in order (repeats included). |
| `InputTokenCount` | **All** input tokens across iterations, including cached ones. |
| `InputCachedTokenCount` | The cached subset of `InputTokenCount`. |
| `OutputTokenCount` | Output tokens across iterations (for Gemini this includes thinking tokens). |
| `TotalTokens` | `InputTokenCount + OutputTokenCount`. |
| `ProviderId` | Provider that ran the turn. |
| `Iterations` | Model calls made. |
| `MaxIterationsReached` | The loop guard fired. |

Token counts are normalised: Anthropic reports `input_tokens` without cache reads/writes, so the Anthropic provider adds `cache_read_input_tokens` and `cache_creation_input_tokens` to the input count and reports cache reads as cached.

### Conversation history (`ConversationContext`)

All providers share one neutral history type, so the host stores a single JSON shape:

```json
{"version":1,"messages":[
  {"role":"User","content":"Do I need an umbrella?"},
  {"role":"Assistant","toolCalls":[{"id":"call_1","name":"GetWeather","argumentsJson":"{\"city\":\"Chennai\"}"}]},
  {"role":"Tool","content":"{\"rain\":true}","toolCallId":"call_1","toolName":"GetWeather"},
  {"role":"Assistant","content":"Yes, take one."}
]}
```

- `context.Save()` returns this JSON; `orchestrator.CreateConversationContext(json)` (or `ConversationContext.Load(json)`) restores it. `Load` also accepts a bare message array; null or blank gives an empty history; invalid JSON throws `JsonException`.
- Roles are `User`, `Assistant` and `Tool`. There is no system role, because instructions are never persisted.
- `ChatMessage.Metadata` and `ToolCall.Metadata` hold opaque, provider-prefixed data that must round-trip (for example Gemini thought signatures). Other providers ignore keys they don't own.

**Switching provider mid-session.** Because the history is neutral, you can load a history saved after an OpenAI turn and continue it with Gemini or Claude:

```csharp
var history = await store.LoadAsync(sessionId, ct);
var gemini = factory.Get(ProviderIds.Gemini);
var context = gemini.CreateConversationContext(history);
await gemini.ExecuteAsync(context, tools, instructions, "And the day after?", ct: ct);
await store.SaveAsync(sessionId, context.Save(), ct);
```

**Trimming.** Set `AgentRunOptions.MaxHistoryMessages` to trim before the first model call, or call `ConversationContext.TrimTo(max)` yourself. Trimming keeps at most the last `max` messages but always starts at a `User` message, so a tool call is never separated from its results. It may therefore keep fewer than `max`.

You can also build a context directly: `new ConversationContext(messages)`, `AddUser`, `AddAssistant`, `AddAssistantToolCalls`, `AddToolResult`, `Clear`.

### `AgentBase` and `ISessionHistoryStore`

`AgentBase` is a small helper that implements `IAgent.ChatAsync(prompt)` as: load history, run the orchestrator, save history. You provide the session id, instructions and a history store.

```csharp
public sealed class TravelAgent(
    IAgentOrchestratorFactory factory,
    WeatherTools tools,
    ISessionHistoryStore store,
    IUserContext user)
    : AgentBase(factory.Get(), tools, store)
{
    protected override string SessionId => $"travel:{user.Id}";

    protected override Task<string> GetInstructionsAsync(CancellationToken ct) =>
        File.ReadAllTextAsync("Prompts/travel.md", ct);          // loading prompts is the host's job

    protected override AgentRunOptions? GetOptions() => new() { MaxHistoryMessages = 40 };
}
```

Implement `ISessionHistoryStore` over your database or cache (`LoadAsync(sessionId)` returns the saved string or null; `SaveAsync(sessionId, history)` should be atomic per session). Register the agent with a lifetime that matches its dependencies (for example scoped when `SessionId` comes from the current user).

### `AgentRunOptions`

| Property | Default | Meaning |
|---|---|---|
| `Model` | provider `ChatModel` | Model id for this run. |
| `Temperature` | provider `Temperature` | Not sent when null. |
| `MaxOutputTokens` | provider `MaxOutputTokens` | Anthropic falls back to 4096. |
| `MaxIterations` | `10` (`DefaultMaxIterations`) | Loop guard. |
| `MaxHistoryMessages` | null | Trim before the first model call. |
| `FallbackResult` | `"Sorry, I could not complete that request."` | Returned and stored when the loop guard fires. |
| `Extra` | empty, case-insensitive | Provider-specific switches (below). Helpers: `GetExtra(key)`, `TryGetExtra<T>(key, out value)`. |

`Extra` keys read by each provider (values are strings; keys match case-insensitively in every provider):

| Provider | Key | Values | Effect |
|---|---|---|---|
| OpenAI | `reasoningEffort` | `minimal`, `low`, `medium`, `high` | Sets `reasoning_effort` (reasoning models only). |
| OpenAI | `parallelToolCalls` | `true` / `false` | Sets `parallel_tool_calls` (only when tools are sent). |
| OpenAI | `endUserId` | any | Sets the `user` field for abuse monitoring. |
| Gemini | `thinkingBudget` | integer | `ThinkingConfig.ThinkingBudget` (e.g. `0` disables thinking on 2.5 Flash). |
| Gemini | `thinkingLevel` | e.g. `low`, `high` | `ThinkingConfig.ThinkingLevel` (upper-cased before sending). |
| Anthropic | `disableParallelToolUse` | `true` | Sets `tool_choice.disable_parallel_tool_use`. |
| DeepSeek | `thinking` | `enabled`, `disabled` | Sets the thinking switch. Omitted means the API default (enabled). |
| DeepSeek | `reasoningEffort` | `none`, `high`, `max` | Sets `reasoning_effort`. Omitted means the API default (`high`). |

The same keys are read from `ChatCompletionRequest.Extra` for single chat calls.

---

## Chat completion and structured JSON

`IChatCompletion` is one model call with no tools, for classification, extraction and similar tasks.

```csharp
public interface IChatCompletion
{
    string ProviderId { get; }
    Task<ChatCompletionResult> CompleteAsync(ChatCompletionRequest request, CancellationToken ct = default);
}
```

```csharp
var chat = sp.GetRequiredKeyedService<IChatCompletion>(ProviderIds.OpenAI);

// Plain text
ChatCompletionResult reply = await chat.CompleteAsync("Summarise this ticket: ...", instructions: "Be brief.");
Console.WriteLine($"{reply.Text} ({reply.InputTokens} in / {reply.OutputTokens} out)");

// Structured output: schema built from the POCO with the same rules as tool parameters
public sealed class Intent
{
    [Required] public string Category { get; set; } = "";
    [Required, Description("0 to 1")] public double Confidence { get; set; }
}

Intent? intent = await chat.CompleteJsonAsync<Intent>("I want a refund for order 42", "Classify the intent.");
```

`ChatCompletionRequest`:

| Property | Meaning |
|---|---|
| `Prompt` (required) | The user message. |
| `Instructions` | System instructions. |
| `History` | Earlier `ChatMessage`s placed before `Prompt`. |
| `ResponseFormat` | `JsonResponseFormat` to force JSON matching a schema. |
| `Model`, `Temperature`, `MaxOutputTokens` | Overrides of the provider defaults. |
| `Extra` | Same provider keys as `AgentRunOptions.Extra`. |

`JsonResponseFormat(string Name, JsonNode Schema, string? Description = null, bool Strict = true)`:

- `JsonResponseFormat.For<T>(name?, description?, strict?)` builds the schema from a POCO.
- `JsonResponseFormat.FromJson(name, jsonSchema, ...)` takes a raw JSON schema.

`ChatCompletionResult` has `Text`, `ProviderId`, `Model`, `FinishReason`, `InputTokens` (including cached), `CachedInputTokens`, `OutputTokens`, `TotalTokens`, and `Deserialize<T>()`, which tolerates a surrounding Markdown code fence. `CompleteJsonAsync<T>` returns `result.Deserialize<T>()`.

How each provider implements `ResponseFormat`:

| Provider | Mechanism | Strict |
|---|---|---|
| OpenAI | Native `response_format: json_schema`. The name is sanitised to `^[a-zA-Z0-9_-]{1,64}$`. | When `Strict`, the schema is passed through `ToolSchemaJson.ToStrictSchema`: every object gets `additionalProperties: false` and **all** its properties become required. |
| Gemini | Native `ResponseMimeType = application/json` + `ResponseJsonSchema`. `Description` becomes the root schema's `description` (unless the schema already has one); `Name` has no Gemini equivalent. | Gemini has no strict switch (the schema always constrains decoding). When `Strict`, the schema goes through `ToStrictSchema` so the output shape matches OpenAI/Anthropic (all properties required, no additional properties). |
| Anthropic | One forced tool (`tool_choice: tool`) whose input schema is your schema; the tool input is returned as `Text`. Non-object schemas are wrapped in `{"value": ...}` and unwrapped again. If the model stops without calling the tool (e.g. `max_tokens`), `Text` is the plain text reply. | When `Strict`, sets `strict: true` on the tool and uses `ToStrictSchema`. |
| DeepSeek | One forced function (`tool_choice` names that function). Chat Completions `response_format` only supports `json_object`, which does not carry a schema. Non-object schemas are wrapped in `{"value": ...}` and unwrapped again. Streaming with a response format returns the completed JSON as one chunk. | DeepSeek has no strict switch. When `Strict`, the schema goes through `ToStrictSchema`. |

History handling in `CompleteAsync`: no tools are declared, so all providers drop tool results and tool calls from `History` and keep only text (an assistant message with both keeps its text; a tool-call-only assistant message disappears).

---

## Embeddings

```csharp
public interface IEmbedding
{
    string ProviderId { get; }
    Task<float[]> GenerateEmbeddingAsync(string text, EmbeddingOptions? options = null, CancellationToken ct = default);
    Task<List<float[]>> GenerateEmbeddingsAsync(IReadOnlyList<string> texts, EmbeddingOptions? options = null, CancellationToken ct = default);
}
```

```csharp
var embeddings = sp.GetRequiredKeyedService<IEmbedding>(ProviderIds.Gemini);
float[] query = await embeddings.GenerateEmbeddingAsync("refund policy",
    new EmbeddingOptions { TaskType = "RETRIEVAL_QUERY", Dimensions = 768 });
List<float[]> docs = await embeddings.GenerateEmbeddingsAsync(chunks,
    new EmbeddingOptions { TaskType = "RETRIEVAL_DOCUMENT", Dimensions = 768 });
```

| `EmbeddingOptions` | OpenAI | Gemini |
|---|---|---|
| `Model` | default `text-embedding-3-small` | default `gemini-embedding-001` |
| `Dimensions` | honoured by `text-embedding-3-*` | `OutputDimensionality` |
| `TaskType` | ignored | e.g. `RETRIEVAL_QUERY`, `RETRIEVAL_DOCUMENT`, `SEMANTIC_SIMILARITY` |
| batching | chunks of 2048 inputs | chunks of 100 inputs |

Vectors are returned one per input, in input order. Anthropic and DeepSeek have no embeddings API, so no `IEmbedding` is registered for them. Use the same model and dimensions for indexing and querying.

---

## Image and video generation

```csharp
public interface IGenerationProvider
{
    ProviderCapabilities Capabilities { get; }
    Task<GenerationResult> SubmitAsync(GenerationRequest request, CancellationToken ct = default);
    Task<GenerationResult> CheckStatusAsync(string providerJobId, CancellationToken ct = default);
}
```

Providers **do not throw** for provider failures; they return a `Failed` result with a `GenerationError`. Only caller cancellation propagates.

### Capabilities

Capabilities are declared per provider, not per request, and computed once when the provider is constructed from its options (Gemini `Enterprise`, `VideoModel`; OpenAI `ImageModel`). A null or false member means "unsupported"; never assume a default.

```csharp
var provider = registry.GetRequired(ProviderIds.OpenAI);
if (provider.Capabilities.Supports(GenerationOperation.ImageEdit)
    && provider.Capabilities.ImageOptions?.MaskEdit == true) { /* offer inpainting */ }

var withMasks = registry.FindSupporting(GenerationOperation.ImageEdit, c => c.ImageOptions?.MaskEdit == true);
```

`ImageOptions.AspectRatios` lists the ratios a provider produces **exactly** for `TextToImage` with its configured model; any other ratio is still accepted and mapped to the nearest listed one. `EditAspectRatios` is set when `ImageEdit`/`ImageToImage` use a model with different ratios (null means same as `AspectRatios`).

`ProviderCapabilities` contains `ProviderId`, `Modalities` (`Image`, `Video`), `Operations` (`TextToImage`, `ImageEdit`, `ImageToImage`, `TextToVideo`, `ImageToVideo`), `ImageOptions` (`AspectRatios`, `EditAspectRatios`, `QualityTiers`, `TransparentBackground`, `MaxImagesPerCall`, `AnnotationEdit`, `MaskEdit`, `MaskFormat`), `VideoOptions` (`MaxDurationSec`, `AspectRatios`, `Resolutions`, `MaxVideosPerCall`) and `CostModel` (`Unit`: `PerImage`/`PerSecond`/`PerCall`, `MarkupPct`).

### Request

| `GenerationRequest` | Meaning |
|---|---|
| `Operation` (required) | `TextToImage`, `ImageEdit`, `ImageToImage`, `TextToVideo`, `ImageToVideo`. |
| `Prompt` (required) | Instruction. |
| `NegativePrompt` | Native on Imagen/Veo; appended as `Avoid: ...` elsewhere. |
| `AspectRatio` | e.g. `"1:1"`, `"16:9"` (also `16x9`). Mapped to the nearest supported size. |
| `Quality` | Provider tier, see matrix. |
| `ReferenceImage` | Source image for edits and image-to-*. |
| `MaskImage` | Inpainting mask. Setting it turns `ImageEdit` into a mask edit. |
| `MaskFormat` | How the mask marks the edit area. Defaults to `TransparentIsEdit`. |
| `DurationSec` | Video length. |
| `Count` | Number of outputs (null = 1), clamped to `MaxImagesPerCall` / `MaxVideosPerCall`. |
| `Model` | Overrides the configured image/video model. |
| `Metadata` | `ProjectId`, `LayerId`, `UserId` for the host (OpenAI sends `UserId` as the end-user id). |
| `Extra` | Provider-specific keys (case-insensitive), see below. |

`ImageEdit` covers two cases: a **mask edit** (`MaskImage` set; literal inpainting) and an **annotation edit** (no mask; the reference image is a composite with circles/highlights and the prompt describes the change).

### Assets

`AssetRef` has `Bytes` or `Uri`, a required `MimeType`, and an optional `AssetId`. Build inputs with `AssetRef.FromBytes(bytes, "image/png")` or `AssetRef.FromUri(uri, mimeType)`.

Outputs are bytes or a (possibly expiring or `gs://`) URI. **The library does not store anything**: the host must upload outputs to durable storage (for example blob storage) and set its own `AssetId`.

### Result, sync vs async

| `GenerationResult` | Meaning |
|---|---|
| `JobId` | Library correlation id. With a `ProviderJobId` it is `GenerationResult.JobIdFor(ProviderId, ProviderJobId)`, so the submit result and every poll of one async job share it; otherwise (sync results, failures before submission) it is random. Can be set explicitly with `with { JobId = ... }`. |
| `Status` | `Queued`, `Processing`, `Succeeded`, `Failed`. |
| `Outputs` | `IReadOnlyList<AssetRef>` when succeeded. |
| `ProviderId` | Provider id. |
| `ProviderJobId` | Handle to poll async jobs (a Veo operation name). |
| `Error` | `GenerationError(Code, Message, Retryable)` when failed. |
| `ProviderRawResponse` | SDK response for debugging; `[JsonIgnore]`, never expose it to clients. |

Images (OpenAI and Gemini) are **synchronous**: `SubmitAsync` returns `Succeeded` or `Failed`. OpenAI's `CheckStatusAsync` always returns `Failed` with `unsupported_operation`.

Gemini video (Veo) is **asynchronous**: `SubmitAsync` returns `Processing` with `ProviderJobId`; poll `CheckStatusAsync` until it is `Succeeded` or `Failed`. Store `ProviderJobId` in your job table so polling survives restarts. `JobId` is derived from it, so it stays the same across `SubmitAsync` and every `CheckStatusAsync` result (including after a restart).

```csharp
var veo = registry.GetRequired(ProviderIds.Gemini);
var job = await veo.SubmitAsync(new GenerationRequest
{
    Operation = GenerationOperation.TextToVideo,
    Prompt = "A drone shot over a tea estate at sunrise",
    AspectRatio = "16:9",
    DurationSec = 8,
    Extra = new() { ["resolution"] = "1080p", ["generateAudio"] = "true" }
}, ct);

while (job.Status is GenerationStatus.Processing or GenerationStatus.Queued)
{
    await Task.Delay(TimeSpan.FromSeconds(10), ct);
    job = await veo.CheckStatusAsync(job.ProviderJobId!, ct);
}

if (job.Status == GenerationStatus.Succeeded)
    foreach (var video in job.Outputs!) await blobs.UploadAsync(video.Bytes!, video.MimeType, ct);
```

In a web app, run the polling loop in a background worker, not in the request.

### Masks (`MaskFormat`)

The library has no image codec, so it never converts masks. Each provider declares the format it expects in `Capabilities.ImageOptions.MaskFormat`, and a request whose `MaskFormat` differs fails **before** any API call with `invalid_request` (not retryable). The check is `GenerationErrors.MaskFormatMismatch(capabilities, request)`; every provider runs it right after the operation check and before routing. A provider that declares no `MaskFormat` (Gemini Developer API) skips it, so its masked `ImageEdit` still returns `unsupported_operation`.

| Value | Meaning | Provider |
|---|---|---|
| `TransparentIsEdit` (default) | PNG with an alpha channel; fully transparent pixels are edited. | OpenAI |
| `WhiteIsEdit` | Black-and-white image; white pixels are edited, black are kept. | Gemini Enterprise (Imagen) |

Because the default is `TransparentIsEdit`, Gemini mask edits must set `MaskFormat = MaskFormat.WhiteIsEdit` explicitly (after converting the mask).

```csharp
var result = await openAi.SubmitAsync(new GenerationRequest
{
    Operation = GenerationOperation.ImageEdit,
    Prompt = "Replace the sky with a sunset",
    ReferenceImage = AssetRef.FromBytes(photo, "image/png"),
    MaskImage = AssetRef.FromBytes(alphaMask, "image/png"),
    MaskFormat = MaskFormat.TransparentIsEdit
}, ct);
```

### Errors and retries

`GenerationError.Code` is one of the `GenerationErrors` constants:

| Code | Typical cause | Retryable |
|---|---|---|
| `unsupported_operation` | Operation or mode not supported by this provider/config. | no |
| `invalid_request` | HTTP 4xx, missing reference image, mask format mismatch. | no |
| `rate_limited` | HTTP 429 or gRPC `RESOURCE_EXHAUSTED`. | yes |
| `provider_error` | HTTP 5xx, network failure, empty response. | yes (non-transient gRPC errors: no) |
| `timeout` | Timeouts, `TaskCanceledException` without caller cancellation. | yes |
| `content_blocked` | Safety/moderation filter, no image returned. | no |
| `unknown` | Anything else. | no |

Retry only when `Error.Retryable` is true, with backoff. Helpers for provider authors: `FromStatus(statusCode, message, code?)`, `FromException(ex, statusCode?)`, `IsRetryableStatus(status)`, `UnsupportedOperation(providerId, op)`, `MaskFormatMismatch(caps, request)`.

### Provider capability matrix

| | OpenAI | Gemini (Developer API) | Gemini (Enterprise) | Anthropic |
|---|---|---|---|---|
| TextToImage | `gpt-image-1` | Imagen `imagen-4.0-generate-001` | same | no |
| ImageEdit, annotation (no mask) | Images edit API | `gemini-2.5-flash-image` | same | no |
| ImageEdit, mask | yes, `TransparentIsEdit` | no (`unsupported_operation`) | Imagen `imagen-3.0-capability-001`, `WhiteIsEdit` | no |
| ImageToImage | no | `gemini-2.5-flash-image` | same | no |
| TextToVideo / ImageToVideo | no | Veo `veo-3.0-generate-001`, async | same | no |
| Aspect ratios (images, exact) | gpt-image: 1:1, 3:2, 2:3; DALL-E 3: 1:1, 7:4, 4:7; DALL-E 2: 1:1 (others mapped, see caveats) | Imagen: 1:1, 3:4, 4:3, 9:16, 16:9 | same | |
| Edit aspect ratios | same as above | `gemini-2.5-flash-image`: 1:1, 2:3, 3:2, 3:4, 4:3, 4:5, 5:4, 9:16, 16:9, 21:9 (mask edits keep the input ratio) | same | |
| Quality | `low`, `medium`, `high`, `auto` (`standard`/`hd` for DALL-E) | `standard`, `high` (`high`/`2K` = 2K Imagen output) | same | |
| Max images per call | 10 (DALL-E 3: 1) | 4 | 4 | |
| Transparent background | yes (`background` extra) | no | no | |
| Video | | max 8 s, 16:9 / 9:16, 720p / 1080p | same | |
| Max videos per call | | 1 (Veo 3+), 2 (Veo 2) | 4 | |
| Output | bytes | images: bytes; video: downloaded to bytes | bytes or `gs://` URI | |
| Cost unit | `PerImage` | `PerCall` | `PerCall` | |

`GenerationRequest.Extra` keys (case-insensitive):

| Provider | Key | Values |
|---|---|---|
| OpenAI | `background` | `transparent`, `opaque`, `auto` |
| OpenAI | `outputFormat` | `png`, `jpeg`, `webp` |
| OpenAI | `moderation` | `low`, `auto` |
| OpenAI | `inputFidelity` | `high`, `low` (edits only) |
| Gemini | `editMode` | Imagen edit mode for mask edits, e.g. `EDIT_MODE_INPAINT_REMOVAL` (default inpaint insertion) |
| Gemini | `resolution` | Veo `720p` / `1080p` (falls back to `Quality` if it is one of these) |
| Gemini | `generateAudio` | Veo `true` / `false` |

---

## Classifications

```csharp
public interface IClassification
{
    string ProviderId { get; }
    Task<ClassificationResult> ClassifyAsync(ClassificationRequest request, CancellationToken ct = default);
}
```

One request sends several questions about the same state. Each question is answered on its own. Jev (`ProviderIds.Jev`) is the provider; `AddJevAI` registers a keyed `IClassification`.

| Question | Answer | Use it for |
|---|---|---|
| `NoulQuestion` | `NoulAnswer.Probability` (0 to 1) | A yes/no. There is no confidence; the probability is the signal. |
| `ChoiceQuestion` | `ChoiceAnswer.Label`, `Confidence`, `Probabilities` | One label from a set you define (1 to 255, unique). |
| `ScoreQuestion` | `ScoreAnswer.Score`, `Confidence`, `Legend`, `Probabilities` | A position on an ordered rubric (2 to 10 levels, low end first). The score can fall between levels. |

`Yes` / `No` on a noul are optional criteria. A choice option's `Description` may be null. Labels and level text are sent as-is and come back unchanged.

```csharp
var classifier = services.GetRequiredKeyedService<IClassification>(ProviderIds.Jev);
var result = await classifier.ClassifyAsync(ClassificationRequest.ForText(
    "My card was charged twice, please fix this ASAP.",
    new NoulQuestion { Id = "is_urgent", Instructions = "Does this convey urgency?" },
    ChoiceQuestion.FromLabels("department", "Which team should handle this?", "billing", "technical", "sales"),
    new ScoreQuestion
    {
        Id = "frustration",
        Instructions = "How frustrated is the customer?",
        Levels = ["Calm", "Frustrated", "Very angry"]
    }));

double urgency = result.Noul("is_urgent").Probability;
string team = result.Choice("department").Label;
double frustration = result.Score("frustration").Score;
```

`Noul`, `Choice`, and `Score` throw when that id is missing or is a different kind. `TryGet` is the non-throwing lookup. `Model` on the result is the concrete model (`jev-latest` may come back as `jev-1.13.0`). `RequestId` is the `x-typesafe-request-id` header.

Invalid questions (duplicate ids, an empty choice, a rubric outside 2 to 10 levels) throw `ArgumentException` before any HTTP call. Transport and HTTP failures throw `InvalidOperationException`.

The host endpoint is `POST /api/ai/classifications`. It takes `ClassifyRequest` (`state`, `model`, `questions`) and returns `ClassifyResponse`. It is registered only when `AI:Jev:ApiKey` is set.

---

## Provider notes and caveats

### OpenAI

- **Sizes are rounded.** gpt-image models only produce 1024x1024, 1536x1024 and 1024x1536, so `Capabilities.ImageOptions.AspectRatios` lists 1:1, 3:2 and 2:3 (DALL-E 3: 1:1, 7:4, 4:7 from 1792x1024 / 1024x1792; DALL-E 2: 1:1), based on the configured `ImageModel`. Other ratios are still accepted: wider than 1.2 maps to landscape, narrower than 1/1.2 to portrait, the rest to square, so `16:9` returns 3:2. No ratio lets the API choose. A per-request `Model` override uses that model's sizes, but `Capabilities` reflects the configured model.
- **No negative prompt.** `NegativePrompt` is appended to the prompt as `Avoid: ...`.
- **Edits need bytes.** `ImageEdit` requires `ReferenceImage.Bytes` (and `MaskImage.Bytes` when a mask is given). URI-only assets return `invalid_request`; download them first.
- The multipart content type is inferred from `MimeType` (`image/png`, `image/jpeg`, `image/webp`).
- Moderation / content-policy / safety error codes map to `content_blocked`.
- **Experimental SDK APIs.** `reasoningEffort` and the gpt-image options (background, low/medium/high quality, 1536px sizes, output format, moderation, input fidelity) are marked `OPENAI001` (experimental) in the OpenAI 2.x SDK. The warning is suppressed inside the provider, but these members may change in a future SDK version.
- Chat and agents use the Chat Completions API. For Azure, the model id is the deployment name.

### Gemini

- **Mask edits are enterprise only.** On the Developer API, `Capabilities.ImageOptions.MaskEdit` is false, `MaskFormat` is null, and a masked `ImageEdit` returns `unsupported_operation`. With `Enterprise = true` the mask is sent unchanged to Imagen and must be `WhiteIsEdit`.
- **Veo downloads.** On the Developer API, Veo video URIs need the API key to fetch, so the provider downloads them and returns bytes (large videos are held in memory). On Enterprise, results are bytes or `gs://` URIs returned as-is; the host needs GCS access to read them.
- Veo `DurationSec` is clamped to 1 to 8 seconds; video aspect ratios are 16:9 and 9:16. `Count` is clamped to `VideoOptions.MaxVideosPerCall`: 4 on Enterprise, and on the Developer API 2 for `veo-2*` models and 1 otherwise (Veo 3+). The limit follows the request's `Model` when set; `Capabilities` reflects the configured `VideoModel`.
- Annotation edits and image-to-image make one `GenerateContent` call per requested output, in parallel. If no image comes back, the result is `content_blocked` with the finish reason and any text.
- Aspect ratios not in the supported list are mapped to the nearest one (by log ratio). `Capabilities.ImageOptions.AspectRatios` is the Imagen set (TextToImage); `EditAspectRatios` is the larger Gemini image model set used by annotation edits and image-to-image.
- Thought signatures and Gemini-issued function-call ids round-trip through `"gemini:thoughtSignature"` and `"gemini:functionCallId"` metadata. Tool results that are JSON objects are sent as-is; anything else is wrapped as `{"output": ...}`.
- `OutputTokens` includes thinking tokens, because they are billed as output.

### Anthropic

- **Chat only.** Claude has no embeddings, image or video API, so `AddAnthropicAI` registers only `IAgentOrchestrator` and `IChatCompletion`, and the generation registry never lists it.
- `MaxOutputTokens` is required by the Messages API; it defaults to 4096.
- `temperature` is only sent when configured (some newer models reject it; the SDK marks it deprecated). It is widened via `decimal` so `0.7` is not sent as `0.699999988`.
- Consecutive messages with the same role are merged, so parallel tool results become one user message of `tool_result` blocks. Empty text blocks are skipped. Tool-call arguments that aren't a JSON object are sent as `{}`.
- **tryAGI SDK risk.** The package is tryAGI's generated SDK, not Anthropic's official one. Its models track the API closely and add new fields; for example `RequestToolUseBlock` has a `Caller` property that Niro.AI never sets. If an SDK update starts serialising a default value for a field like this, replayed `tool_use` blocks could be rejected by the API. Pin the version and run the gated Anthropic integration test when upgrading.

### DeepSeek

- **Chat only.** `AddDeepSeekAI` registers `IAgentOrchestrator` and `IChatCompletion`. The chat service also implements `IStreamingChatCompletion`. There is no embeddings or image/video generation API, so the generation registry never lists it. The Files API and vision content blocks are not mapped; history stays text plus tool calls.
- Default chat model is `deepseek-flash` (`DeepSeekModels.Flash`). `deepseek-v4-pro` is `DeepSeekModels.Pro`. Set `ChatModel` or `AgentRunOptions.Model` to switch.
- `MaxOutputTokens` defaults to 4096 and is sent as `max_tokens`. Unset `Temperature` is left at the SDK default of `1` (the property is always serialized). A configured temperature is widened via `decimal` so `0.7` is not sent as `0.699999988`.
- Thinking is on unless `Extra["thinking"]` is `disabled`. While thinking is on, an assistant message that requests tools must send `reasoning_content` back on the next call of that turn. The provider stores it under `"deepseek:reasoningContent"` and writes it back when replaying history. `OutputTokens` includes reasoning tokens.
- `prompt_tokens` already includes cache hits. `CachedInputTokens` is `prompt_tokens_details.cached_tokens`, or `prompt_cache_hit_tokens` when that detail is zero.
- The SDK returns `null` and sets `DeepSeekClient.ErrorMsg` on HTTP errors. Niro.AI throws `InvalidOperationException` with that message so the agent loop does not swallow transport or auth failures.
- `BaseUrl` points `HttpClient.BaseAddress` at a proxy or a local server. With a base URL, an empty `ApiKey` skips the `Authorization` header.

### Jev

- **Classifications only.** `AddJevAI` registers `IClassification` and a keyed `JevClient`. There is no agent, chat, embedding, or generation API, so the generation registry never lists it.
- The client posts `POST /v1/systemone` with a bearer token. `questions` is an object keyed by question id, not an array. Default model is `jev-latest`. Default base URL is `https://api.typesafe.ai/`.
- A noul answer has `Probability` and no confidence. Choice and score confidence is the value the API returned.
- Answer kinds this client does not model are skipped. The rest of the response is still returned.
- There is no retry loop. Set `TimeoutSeconds` (default 10) for the HttpClient timeout.

### Common

- `Extra` keys are matched case-insensitively by every provider, whatever comparer the dictionary was created with (`AgentRunOptions`, `ChatCompletionRequest`, `GenerationRequest`, `EmbeddingOptions`). Blank values count as missing and values are trimmed. Provider authors should read them with the `ExtraExtensions.GetExtra(key)` / `TryGetExtra<T>(key, out value)` extension methods.
- The tool schema cache is keyed by `IToolProvider.Name`, so two different tool providers must never share a name.

---

## Adding a new provider

A provider is a package that references `Niro.AI` and implements any of the four contracts. For agents, derive from `AgentOrchestratorBase` and implement only `CallModelAsync`; the loop, tool execution, history and token accounting are shared.

```csharp
public sealed class MistralProviderOptions : NiroProviderOptions
{
    public MistralProviderOptions() => ChatModel = "mistral-large-latest";
}

public sealed class MistralAgentOrchestrator(
    IOptions<MistralProviderOptions> options,
    [FromKeyedServices("mistral")] MistralClient client,
    ILogger<MistralAgentOrchestrator> logger) : AgentOrchestratorBase(logger)
{
    private readonly MistralProviderOptions _options = options.Value;

    public override string ProviderId => "mistral";

    // Fills unset Model / Temperature / MaxOutputTokens from the provider options.
    protected override AgentRunOptions ResolveOptions(AgentRunOptions options) => options.WithDefaults(_options);

    protected override async Task<ModelTurn> CallModelAsync(
        IReadOnlyList<ChatMessage> history, string instructions, ToolSet tools, AgentRunOptions options, CancellationToken ct)
    {
        var sdkTools = GetProviderTools(tools, t => new MistralTool(t.Name, t.Description, t.ParametersToJson()));
        var response = await client.ChatAsync(Map(history, instructions), sdkTools, options.Model!, ct);

        return new ModelTurn
        {
            Text = response.Text,
            ToolCalls = response.ToolCalls.Select(c => new ToolCall(c.Id, c.Name, c.ArgumentsJson)).ToList(),
            InputTokens = response.Usage.PromptTokens,        // all input tokens, cached included
            CachedInputTokens = response.Usage.CachedTokens,
            OutputTokens = response.Usage.CompletionTokens,
            FinishReason = response.FinishReason
        };
    }
}
```

`CallModelAsync` contract:

- `history` is the full neutral history: the new user prompt is the last user message, followed by any tool round-trips of this turn. Don't mutate it.
- Map `instructions` to the SDK's system prompt on every call.
- Map `tools` with `GetProviderTools` so the conversion is cached per `providerId:toolProvider.Name`. `ToolSchemaJson` gives you the schema as a string (`ParametersToJson`), `JsonObject` (`ParametersToJsonNode`) or `JsonElement` (`ParametersToJsonElement`), plus `ToStrictSchema` for strict modes.
- Return **all** requested tool calls, or none for a final answer. An empty `Id` is fine; the base assigns one.
- Tokens: `InputTokens` includes cached tokens; `CachedInputTokens` is the cached subset.
- **Metadata key convention:** anything that must round-trip (signatures, provider call ids) goes into `ModelTurn.Metadata` or `ToolCall.Metadata` with keys prefixed by your provider id (`"mistral:..."`). Read it back from `ChatMessage.Metadata` / `ToolCall.Metadata` when mapping history, and ignore keys you don't own.
- Throw for transport/auth errors; the base does not swallow model-call exceptions.

Register it with the core helpers, following the built-in providers:

```csharp
public static IServiceCollection AddMistralAI(this IServiceCollection services, IConfiguration configuration)
{
    services.AddNiroAI(configuration);
    services.AddNiroProviderOptions<MistralProviderOptions>(configuration, "mistral");   // binds AI:mistral
    services.TryAddKeyedSingleton("mistral", (sp, _) =>
        new MistralClient(sp.GetRequiredService<IOptions<MistralProviderOptions>>().Value.GetRequiredApiKey("mistral")));

    services.AddNiroAgentOrchestrator<MistralAgentOrchestrator>("mistral");
    services.AddNiroChatCompletion<MistralChatCompletion>("mistral");     // optional
    services.AddNiroEmbedding<MistralEmbedding>("mistral");               // optional
    services.AddNiroGenerationProvider<MistralImages>("mistral");         // optional
    return services;
}
```

The `AddNiro*` helpers (and the general `AddNiroKeyed<TService, TImplementation>` / factory overload `AddNiroKeyed<TService>(id, factory)`) register a keyed singleton and a `NiroProviderRegistration` record, which is how `IAgentOrchestratorFactory` and `IGenerationProviderRegistry` discover providers. The first registration for a key wins. Registering a keyed service directly with `AddKeyedSingleton` works for injection but won't appear in the factory or registry.

For generation providers: declare honest `Capabilities`, return `GenerationResult.Failed` instead of throwing, map errors with `GenerationErrors`, and call `GenerationErrors.MaskFormatMismatch` before sending masks.

---

## Testing

Tests live in `Niro.AI/Niro.AI.Tests` (xUnit, Moq).

```bash
# All tests. Live tests are skipped automatically when their key is not set.
dotnet test Niro.AI/Niro.AI.Tests/Niro.AI.Tests.csproj

# Offline tests only
dotnet test Niro.AI/Niro.AI.Tests/Niro.AI.Tests.csproj --filter "Category!=Integration"
```

Offline coverage: the agent loop (`AgentOrchestratorBaseTests` with a scripted orchestrator), `ConversationContext` save/load/trim, tool schema building and invocation, DI and the factory/registry, `GenerationErrors`, `MaskFormat` checks (OpenAI and Gemini reject a mismatched mask without calling the API; Gemini Developer API has no mask edit), and `ProviderRegistrationTests`, which registers every provider with a dummy key and resolves all keyed services.

### Gated live integration tests

`LiveOrchestratorTests` (trait `Category=Integration`) runs a real agent turn per provider with a single `GetTime` tool and checks that the tool was called, tokens were counted and the history round-trips. Each test is skipped unless its environment variable is set:

| Provider | Environment variable |
|---|---|
| OpenAI | `NIRO_AI_OPENAI_KEY` |
| Gemini (Developer API) | `NIRO_AI_GEMINI_KEY` |
| Anthropic | `NIRO_AI_ANTHROPIC_KEY` |
| DeepSeek | `NIRO_AI_DEEPSEEK_KEY` |

```bash
NIRO_AI_OPENAI_KEY=sk-... NIRO_AI_GEMINI_KEY=... NIRO_AI_ANTHROPIC_KEY=sk-ant-... NIRO_AI_DEEPSEEK_KEY=sk-... \
  dotnet test Niro.AI/Niro.AI.Tests/Niro.AI.Tests.csproj --filter "Category=Integration"
```

The live tests use the default chat models and make real, billed API calls.
