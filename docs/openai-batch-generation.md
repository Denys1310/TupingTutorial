# OpenAI adaptive batch generation

`IBatchExerciseGenerator.GenerateAsync(BatchGenerationRequest, CancellationToken)` generates and validates one complete batch. It does not check eligibility, rebuild profiles, persist results, or expose an endpoint. The future orchestrator owns those responsibilities.

The adapter uses one nonstreaming `POST https://api.openai.com/v1/responses` with `store: false`. No SDK, retry/resilience handler, redirect, fallback, polling or repair request is used. The official .NET Responses example currently marks that surface experimental (`OPENAI001`), so this integration uses the permitted typed `HttpClient` fallback with `System.Text.Json`, without additional packages.

Official references checked for this implementation:

- [Responses create API](https://developers.openai.com/api/reference/resources/responses/methods/create): `instructions`, `input`, `max_output_tokens`, `store`, and `text.format`.
- [Structured Outputs](https://developers.openai.com/api/docs/guides/structured-outputs): `json_schema`, `strict: true`, required properties and `additionalProperties: false`.
- [Official SDK documentation](https://developers.openai.com/api/docs/libraries): .NET Responses example and experimental annotation.
- [GPT-4.1 mini](https://developers.openai.com/api/docs/models/gpt-4.1-mini): confirms Responses and Structured Outputs compatibility, though this model is now marked deprecated. No model is selected by default; configure a compatible model currently available to your API project. This integration does not probe models or make capability-discovery requests.

## Configuration

ASP.NET Core's existing configuration providers supply the `OpenAI` section. The project already has a `UserSecretsId`; no initialization or project-file change is necessary.

| Setting | Default | Validation |
| --- | --- | --- |
| `OpenAI:ApiKey` | None | Required printable token, no whitespace |
| `OpenAI:Model` | None | Required model identifier; must support Responses and Structured Outputs |
| `OpenAI:Endpoint` | `https://api.openai.com/v1/responses` | Full HTTPS endpoint; no credentials, query or fragment |
| `OpenAI:RequestTimeoutSeconds` | `60` | Greater than zero, at most 3600; includes response-body reading |
| `OpenAI:MaximumOutputTokens` | `2048` | Positive, or null to omit `max_output_tokens` |

Configuration is validated when the generator is first resolved, before any HTTP call. Unrelated application features can start without an API key. Error messages name invalid settings without echoing their values.

From the repository root, configure development User Secrets locally (replace the placeholder yourself; never commit the key):

```powershell
dotnet user-secrets set "OpenAI:ApiKey" "<your-api-key>" --project TouchTypingTrainerBackend
dotnet user-secrets set "OpenAI:Model" "<compatible-model-id>" --project TouchTypingTrainerBackend
```

Run the application with `ASPNETCORE_ENVIRONMENT=Development` for automatic User Secrets loading. Equivalent environment variable names are `OpenAI__ApiKey`, `OpenAI__Model`, `OpenAI__Endpoint`, `OpenAI__RequestTimeoutSeconds`, and `OpenAI__MaximumOutputTokens`. These are ASP.NET configuration names; this adapter does not read `OPENAI_API_KEY` separately. Model and nonsecret settings may also be supplied in appsettings; no credentials are checked in.

Only use endpoint overrides for a trusted service that should receive the API credential. The configured endpoint receives the Authorization header. Redirects are disabled.

## Request, prompt and response contract

`BatchGenerationPromptBuilder` serializes only the frozen request, using camelCase property names and string enum names. It has no access to user IDs, telemetry, profile evidence or credentials. The instructions describe the four existing exercise types, their token structure, supplied alphabet/language, UTF-16 counting, required coverage, and configured minimum/maximum/preferred lengths. Custom bounds remain authoritative; 40–80 and 55–60 are the defaults. The model supplies text, not targets or strategy.

The strict schema has:

- Root object: required `contractVersion` and `exercises`; no additional properties.
- Version: string enum `"1"`.
- Exercises: array with exactly four items.
- Each item: required integer `order` (1–4), string `type` (the existing four enum names), and string `text`; no additional properties.

This is a transport-local serialization of `BatchGenerationResponse`, not a second public response model. Global application JSON/enum configuration is unchanged. The parser enforces required fields, exact names, property uniqueness and enum spelling even if a provider returns content inconsistent with the schema. It rejects numeric enums, unknown properties and multiple output text payloads instead of merging or repairing them.

Order/type correspondence, text length/alphabet/structure and coverage remain the existing `IBatchGenerationValidator`'s responsibility. It always receives the original request. Any validation failure rejects the entire batch and exposes all returned diagnostics. JSON Schema string-length bounds are deliberately omitted: UTF-16 length is checked by the existing Backend validator.

## Failure handling

`BatchGenerationException` exposes `Failure`, optional numeric `HttpStatusCode`, and optional `Validation` diagnostics. Failure categories distinguish authentication (401/403), rate limiting (429), timeout, network failure, other provider errors, incomplete output, refusal, missing output, invalid JSON, unexpected structures and batch-validation failure.

Caller cancellation throws `OperationCanceledException` carrying the caller token. Timeout cancels the HTTP operation and raises the distinct timeout failure. Neither path retries. Provider error bodies, refusal explanations, request text and transport exception messages are not included in exceptions. No inner provider/transport exception is retained. The adapter does not log, and its typed client's default HTTP loggers are removed. External diagnostics/proxies remain under the host's control.

Only completed responses containing a single completed assistant message with one output-text payload are accepted. Reasoning items may precede it. Unexpected tool calls or alternate payload shapes are rejected. Failed validation does not prove that model output is natural language; the existing validator intentionally makes no lexical-quality claim.

## Manual verification (explicitly opt in; incurs API usage)

Automated tests use only fake HTTP handlers and do not need secrets or network access. Do not add a public test endpoint or place live checks in the test suite.

For an explicit local check, configure secrets above and use a debugger or a private, disposable console harness referencing the Backend. Reuse an existing valid `BatchGenerationRequest` from `BatchGenerationRequestMapper.Map`; do not send a user identity or raw telemetry. To resolve the production registration in a console harness:

```csharp
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TouchTypingTrainerBackend.Services;
using TouchTypingTrainerBackend.Services.OpenAI;

var configuration = new ConfigurationBuilder()
    .AddUserSecrets<OpenAIBatchOptions>()
    .AddEnvironmentVariables()
    .Build();
var services = new ServiceCollection();
services.AddTransient<IBatchGenerationValidator, BatchGenerationValidator>();
services.AddOpenAIBatchGeneration(configuration);
using var provider = services.BuildServiceProvider();
var generator = provider.GetRequiredService<IBatchExerciseGenerator>();

// request is your existing valid, frozen BatchGenerationRequest.
// Run this line once only when you explicitly intend to make a paid request.
using var cancellation = new CancellationTokenSource();
var batch = await generator.GenerateAsync(request, cancellation.Token);
```

Inspect the returned four exercises and their lengths locally, or inspect `BatchGenerationException.Failure` and `Validation.Errors` on rejection. Do not print configuration, API keys or entire HTTP messages. There are no built-in retries: stop and inspect a failure instead of automatically calling again. A successful call is already deterministically validated, but meaningfulness and language quality still need human evaluation. Remove disposable harness files after use; no harness or endpoint is shipped with this stage.

## Automated verification

```powershell
dotnet test TouchTupingTrainerBackend.Tests/TouchTupingTrainerBackend.Tests.csproj --no-restore --filter FullyQualifiedName~OpenAIBatchExerciseGeneratorTest
dotnet test TouchTypingTrainerBackendApp.sln --no-restore
git diff --check
```

The API may still reject unsupported models or schemas; these failures are surfaced without retry. Timeout/cancellation cannot guarantee that the remote provider stopped processing or billing an already received request. No paid request was used to validate this implementation.
