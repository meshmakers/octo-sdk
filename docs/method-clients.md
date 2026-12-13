---
description: "Typed CK method clients: wire contract, error handling, async operations, golden tests and fixture setup."
applies_to: src/Sdk.SourceGeneration/**, tests/Sdk.SourceGeneration.Tests/**, **/Tenants/Methods/**
---

# CK method clients

The source generator `Meshmakers.Octo.Sdk.SourceGeneration` emits a **typed method client** for every concrete CK
type that has methods (CK language 2, own, inherited or from an interface). An SDK consumer calls a CK method through
this client instead of writing GraphQL by hand. The client sends one GraphQL mutation through
`ITenantClient.SendMutationAsync` to the asset repository's typed method field.

Types and models **without** methods generate exactly the same sources as before; there is no option and no opt-in.
An abstract type gets no client (the asset repository has no mutation field for it either). The clients derive from
`CkMethodClientBase` in `Meshmakers.Octo.Sdk.ServiceClient`: a project that does not reference it (DTO-only, or an
older ServiceClient package without the class) gets the DTOs exactly as before and no clients, instead of code that
does not compile.

## What is generated

For a type `Account` of model `MethodClientTest` (file `…Type.AccountMethodClient.g.cs`, namespace
`{RootNamespace}.DataTransferObjects.MethodClientTest.v1`, next to the DTOs):

```csharp
public partial class RtAccountMethodClient : CkMethodClientBase
{
    public RtAccountMethodClient(ITenantClient tenantClient);

    // ResetPassword-1: instance method, String result, declared error PASSWORD_POLICY_VIOLATION
    public const string ResetPasswordMethodId = "MethodClientTest/Account.ResetPassword-1";
    public const string ResetPasswordDocument = "mutation MethodClientTestAccountResetPassword(…) { … }";
    public static class ResetPasswordErrors { public const string PasswordPolicyViolation = "PASSWORD_POLICY_VIOLATION"; }
    public Task<CkMethodResult<string?>> ResetPasswordAsync(string rtId, string newPassword, string? idempotencyKey = null);

    // ResetPassword-2: second version, optional and enum parameters, no result
    public Task<CkMethodResult> ResetPassword2Async(string rtId, string newPassword, bool? notifyUser = null,
        RtAccountStateEnum? state = null, string? idempotencyKey = null);

    // Touch-1: instance method without parameters
    public Task<CkMethodResult> TouchAsync(string rtId, string? idempotencyKey = null);

    // FindByName-1: static method (no rtId), record result
    public Task<CkMethodResult<RtAccountSummaryRecordDto?>> FindByNameAsync(string name, int? maxResults = null,
        string? idempotencyKey = null);
}
```

| CK | Client |
|----|--------|
| method `ResetPassword-2` | `ResetPassword2Async`, `ResetPassword2MethodId`, `ResetPassword2Document`, `ResetPassword2Errors` (C# name = `CkMethodIds.MethodClassName`) |
| instance method | first parameter `string rtId` |
| static method | no `rtId` |
| required parameter | non-nullable parameter, before the optional ones |
| optional parameter | nullable parameter with default `null`; not sent when `null` |
| every method | last parameter `string? idempotencyKey = null` |
| result | `Task<CkMethodResult<T?>>`; a method without result returns `Task<CkMethodResult>` |
| declared errors | constants in `{Method}Errors` (`PASSWORD_POLICY_VIOLATION` → `PasswordPolicyViolation`) |
| asynchronous method (`execution.mode: async`) | `Task<CkMethodResult<CkOperationHandle<T?>>>`, or `Task<CkMethodResult<CkOperationHandle>>` without a result; see [Asynchronous methods](#asynchronous-methods-operation-handles) |

Value types: `String` → `string`, `Int` → `int`, `Int64` → `long`, `Double` → `double`, `Boolean` → `bool`,
`DateTime` / `DateTimeOffset` → the .NET types, `TimeSpan` → `TimeSpan` (sent as whole seconds, the `Seconds` scalar,
`CkMethodTimeSpanSecondsConverter`), `StringArray` / `IntArray` / `Binary` → `IReadOnlyList<…>`, `Enum` → the
generated `Rt{Enum}Enum` (sent in CONSTANT_CASE by the GraphQL client), `Record` / `RecordArray` → the generated
`Rt{Record}RecordMutationDto` (parameter) or `Rt{Record}RecordDto` (result), `Secret` → `string` (parameter) or
`OctoSecretStateDto` (result). Enum and record types are referenced fully qualified in the namespace of their own model,
so an inherited method of another model resolves when that model's DTOs are generated too. A method with a
`BinaryLinked` or `GeospatialPoint` parameter or result is not generated; the client carries a
`// Unsupported by Generator: …` comment instead.

## Wire contract

The document follows the asset repository's typed method mutations (`CkMethodMutationFields`, `CkMethodGraphTypes`):

```graphql
mutation MethodClientTestAccountResetPassword2($rtId: OctoObjectId!, $input: MethodClientTestAccountResetPassword2MethodInput!, $idempotencyKey: String) {
  runtime { methodClientTestAccounts { resetPassword2(rtId: $rtId, input: $input, idempotencyKey: $idempotencyKey) { invocationId } } }
}
```

- **Type field**: GraphQL camelCase name of the concrete type plus `s` (`System.Identity/User` → `systemIdentityUsers`,
  `Named-2` → `…Named2s`).
- **Method field**: `CkMethodIds.MethodClassName` camelCase (`ResetPassword-2` → `resetPassword2`).
- **Input type**: GraphQL name of the **declaring** type + method class name + `MethodInput`; non-null when at least one
  parameter is required; absent without parameters.
- **Result**: `invocationId` and, for a method with a result, `result` (a record result selects its visible attributes,
  recursively; Hidden attributes are not in the schema). An asynchronous method selects
  `operation { operationId acceptedAtUtc retryAfterSeconds expiresAtUtc }` instead of `result`.

The naming rules live in `GraphQlNames` (`src/Sdk.SourceGeneration/MethodClientCodeGenerator.cs`) and are pinned by
test vectors shared with the asset repository (`MethodClientGenerationTests`).

## Results and errors

`CkMethodResult` (`Meshmakers.Octo.Sdk.ServiceClient.AssetRepositoryServices.Tenants.Methods`):

- `IsSuccess`, `InvocationId` (successful calls only, for correlation with the handler log), `Value` (generic variant; the
  `CkOperationHandle` for an asynchronous method).
- `Error` (`CkMethodError`: `Code`, `Message`, `Parameters`, `Details`) and `IsError(code)` for a failure.

Only the error codes the method **declares** in its CK model become a result. Everything else throws:

| Failure | Thrown |
|---------|--------|
| another `extensions.code` (`METHOD_FORBIDDEN`, `METHOD_VALIDATION_FAILED`, `METHOD_TARGET_NOT_FOUND`, `METHOD_TIMEOUT`, `METHOD_HANDLER_FAILED`, …) | `CkMethodCallException` (`Code`, `Error`, `MethodId`); derives from `QlQueryErrorException`, so existing `catch` blocks keep working |
| GraphQL error without code (e.g. a document the schema rejects) | `QlQueryErrorException` as before |
| 401 / transport | `UnauthorizedServiceAccessException` / `ServiceClientException` as before |

`QlQueryErrorException.Errors` (new, additive) carries the GraphQL errors with their `extensions`;
`TenantClient` sets it. `CkMethodErrorReader.Read` reads the method error contract (`extensions.code`,
`extensions.parameters`, `extensions.details`) from it. `QlMutationResponseConverter` reads the single object of a
method field as the one item (create/update/delete still answer a list).

```csharp
var accounts = new RtAccountMethodClient(tenantClient);
try
{
    // Create the key once per operation and reuse it for retries of that operation.
    var result = await accounts.ResetPassword2Async(rtId, newPassword, idempotencyKey: operationKey);
    if (!result.IsSuccess && result.IsError(RtAccountMethodClient.ResetPassword2Errors.PasswordReused))
    {
        // declared error: show it to the user
    }
}
catch (CkMethodCallException e) when (e.Code == "METHOD_FORBIDDEN")
{
    // not allowed
}
```

The tenant client is the typed `TenantClient` of the tenant in its options; it is not routed through the per-tenant
token exchange (see [tenant-tokens-and-authentication.md](tenant-tokens-and-authentication.md)).

## Asynchronous methods: operation handles

A method declared `execution.mode: async` does not return its result in the call. The handler accepts the call, the
platform records an **operation**, and the mutation answers with the operation handle (`operationId`, `acceptedAtUtc`,
`retryAfterSeconds`, `expiresAtUtc`). The generated client returns it as `CkOperationHandle<T>` (the declared result type) inside
the usual `CkMethodResult`:

```csharp
// System.Bot/TenantRepository.Dump-1: static, async, record result, declared errors DUMP_FAILED / DUMP_INTERRUPTED
public Task<CkMethodResult<CkOperationHandle<RtRepositoryDumpResultRecordDto?>>> DumpAsync(
    bool? includeArchiveData = null, string? idempotencyKey = null);
```

`CkOperationsClient` (same namespace, over the same `ITenantClient`) turns the handle into the result through the asset
repository's `runtime.operations` query:

| Member | What it does |
|--------|--------------|
| `GetOperationAsync(operationId)` | Reads one operation: `State` (`Accepted`, `Running`, `Succeeded`, `Failed`; `Unknown` for a state a newer service adds), `Progress` (`Percent`, `StageCode`, `Parameters`), `Result` (JSON), `Error` (`CkMethodError`), timestamps. Readable by the caller who started it and by tenant administrators. |
| `ListOperationsAsync(filter)` | A page of the caller's operations, newest first (`CkOperationListFilter`: `MethodId`, `State`, `Since`, `AllOwners` for tenant administrators, `Skip`, `Take` 1-200, default 50). |
| `WaitForOperationAsync(handle, progress, options, cancellationToken)` | Polls until the operation is final. `SUCCEEDED` → `CkMethodResult<T>` with the typed value; `FAILED` with a code the method declares → `CkMethodResult.Error`; every other code (`METHOD_OUTCOME_UNKNOWN` with `reason` `handler-lost`, `METHOD_HANDLER_FAILED`, …) → `CkMethodCallException`, as for a synchronous call. |
| `WaitForCompletionAsync(handle, …)` | The same poll, returns the final `CkOperation` as read without judging the error (for callers that only know the id). |

```csharp
var repository = new RtTenantRepositoryMethodClient(tenantClient);
var operations = new CkOperationsClient(tenantClient);

var accepted = await repository.DumpAsync(includeArchiveData: false);
if (!accepted.IsSuccess)
{
    // a declared error before the work started (the handler validates synchronously)
}

var handle = accepted.Value!;                           // keep handle.OperationId to read it again later
var result = await operations.WaitForOperationAsync(handle,
    new Progress<CkOperation>(o => Console.WriteLine($"{o.State} {o.Progress?.StageCode} {o.Progress?.Percent}%")),
    cancellationToken: cancellationToken);
if (result.IsSuccess)
{
    Console.WriteLine(result.Value!.DownloadPath);
}
else if (result.IsError(RtTenantRepositoryMethodClient.DumpErrors.DumpFailed))
{
    // declared error of the operation
}
```

Rules:

- **Poll interval.** The wait waits `retryAfterSeconds` of the handle before every read (`CkOperationWaitOptions`:
  `DefaultPollInterval` 2 s when the service suggests none, bounded by `MinPollInterval` 1 s and `MaxPollInterval` 30 s;
  `WaitBeforeFirstRead = false` reads a stored id at once). `BeforeReadAsync` runs before every read, e.g. to refresh the
  tenant client's access token during a long wait (octo-cli does that). `TimeProvider` is for tests.
- **Progress.** The callback gets the operation at the first read and whenever state, percentage, stage code or stage
  parameters change. Stage codes are language-neutral (`UPPER_SNAKE_CASE`); render them in the client's language.
- **Timeout.** `CkOperationWaitOptions.Timeout` (default `null`: no limit) bounds the delays of the wait: the last delay is
  shortened to end at the timeout, the operation is read once more then, and when it is still not final the wait throws
  `CkOperationWaitTimeoutException` (a `TimeoutException`) with `OperationId`, `Timeout` and `LastOperation` (state and
  progress as last read). A read in flight is not cut (the tenant client's HTTP timeout bounds it). Like the cancellation
  token it ends only the wait; a timeout of zero or less is refused (`ArgumentOutOfRangeException`). The clock is
  `TimeProvider`.
- **Tolerated read failures (AB#10950).** `CkOperationWaitOptions.ToleratedReadFailure` (default `null`: none) names a
  read failure the wait expects for a while; such a read is repeated, never counted as a result, and the final state still
  comes only from the operation. Reads may fail that way for at most `ReadFailureTolerance` in a row (default 10 minutes, measured
  from the first failed read; a successful read starts the count again); then the wait throws `CkOperationReadFailureToleranceExceededException` (a
  `TimeoutException`: `OperationId`, `Tolerance`, `LastOperation`, the last failure as inner exception, "its state is
  unknown"). Every other failure ends the wait as before; cancellation is never tolerated. The one predicate the SDK ships is
  `CkOperationReadFailures.IsTenantDoesNotExist(e, tenantId)`: HTTP 404 with the tenant routing's message `Tenant
  '<tenantId>' does not exist.` for exactly that tenant, as the asset repository answers while a restore of the caller's
  own tenant drops and re-attaches it (CLI `Restore`, MCP `restore_tenant`). Covered by `AsyncMethodClientTests`.
- **Cancellation ends only the wait.** Operations have no cancel (decided): the token stops the polling with
  `OperationCanceledException`; the operation keeps running and can be read again with its id.
- **A stored id.** `new CkOperationHandle<T>(operationId, methodId, declaredErrorCodes: …)` (or `new CkOperationHandle(operationId)`)
  recreates a handle, e.g. after a restart. Operations are kept 7 days after completion by default (configurable, 1 hour to 30 days); afterwards, and for an unknown or
  another caller's id, the query answers `OPERATION_NOT_FOUND` (`CkOperationQueryException`, all three look the same).
- **Result JSON.** The operation's `result` is the JSON form of the method result; `CkOperationHandle<T>.ReadResult` reads it
  with web defaults (case-insensitive camelCase, enums as names; a `TimeSpan` result in seconds through the generated
  options). A result the CK model marks sensitive is always `null`.
- **Idempotency key.** A repeated key returns the same `operationId`; only one operation exists.
- **Older runtime.** The clients of asynchronous methods need the operation types of `Meshmakers.Octo.Sdk.ServiceClient`
  (`CkMethodAsyncCallResponse`, `CkOperationHandle`). A consumer whose ServiceClient package has `CkMethodClientBase` but not
  these types gets a `// Unsupported by Generator: … (asynchronous; …)` comment instead of each asynchronous method; its
  synchronous methods are generated as before.
- **Members are separate.** The operations live on `CkOperationsClient`, not on the generated client, so a CK method named
  e.g. `GetOperation` never collides with them.

## Tests

`tests/Sdk.SourceGeneration.Tests`:

- `MethodClientGenerationTests` — clients per type, signatures, documents, inherited methods, declared error
  constants, naming vectors shared with the asset repository, abstract types, generated code compiles without warnings.
- `MethodClientSchemaValidationTests` — every document generated for the asset repository's integration-test model
  validates against the recorded schema of that tenant (GraphQL.NET `DocumentValidator`, core rules); broken documents are
  rejected.
- `MethodClientRuntimeTests` — compiled clients: variables on the wire (enum CONSTANT_CASE, omitted optional
  parameters), declared error as result, undeclared and authorization errors thrown, real `TenantClient` against a
  loopback endpoint, including answers recorded from the asset repository (`assetrepo-answer-*.json`).
- `UserMethodClientTests` — the `RtUserMethodClient` a consumer generates from System.Identity (fixture 3.9.0): signatures of the identity wave 1 operations, declared error constants, generated code compiles without
  warnings, every System.Identity document (all 17 method clients) validates against the recorded schema of a tenant
  with the fixture's System.Identity, and answers recorded from the asset repository's method gateway come back as typed
  results (`CreateUser` result, declared errors of `ResetPassword` and `AddRole`, `METHOD_FORBIDDEN` thrown, `Merge`
  success). System.Identity is generator input of the tests only; the SDK ships no System.Identity surface.
- `IdentityWave2MethodClientTests` — the identity wave 2 clients of System.Identity 3.8.0 (`Group`, `Client`,
  `Role`, `ApiScope`, `ApiResource`, `DataPermission`, `DataPolicy`, `ExternalTenantUserMapping`, `EmailDomainGroupRule`
  and the seven concrete identity provider types; none for the abstract `IdentityProvider`): one client method per CK
  method, the signatures of the replacements of the obsolete REST methods, the `{Method}Errors` constants equal to the
  model's declared errors in order, and answers recorded from the method gateway as typed results (create results,
  declared errors with parameters, record results, enums in CONSTANT_CASE on the wire, `METHOD_FORBIDDEN` thrown).
  Since System.Identity 3.9.0 also `Client.SetMirrorRoles-1` (`RtClientMethodClient.SetMirrorRolesAsync(rtId, roleNames,
  dryRun)`: the roles a client hands to its mirrors in every child tenant): signature, the declared errors
  `MIRROR_ROLE_NOT_ALLOWED`, `CLIENT_NOT_CONFIDENTIAL`, `MIRROR_ROLE_NOT_FOUND`, `CONCURRENT_CHANGE`, and recorded answers
  for a dry run with the per-tenant result record (one tenant with a missing and a refused role; `RtClientMirrorRolesResultRecordDto`, rows
  `RtClientMirrorRoleTenantResultRecordDto` with `added`, `removed`, `alreadyPresent`, `adopted`, `handSet`, `roleMissing`,
  `declined`, `roleRefused`), a deny-listed role (declared error, `roleNames` comma-separated) and a caller without
  `TenantManagement` (`METHOD_FORBIDDEN` thrown).
- `CommunicationMethodClientTests` — the communication wave 3 clients of System.Communication 4.19.0 (`Adapter`,
  `AdapterPool`, `Application`, `Pipeline`, `DataFlow`, `DeploymentSite`, `PipelineTrigger`; none for the abstract
  `DeployableWorkload` and `DeployableEntity`, whose methods are on the concrete workload types): one client method per CK
  method, the signatures of the replacements of the `ICommunicationServicesClient` operations, the `{Method}Errors`
  constants equal to the model's declared errors in order, every document valid against the recorded schema of an asset
  repository tenant with System.Communication 4.19.0 (broken documents rejected), and answers recorded from that method
  gateway as typed results (record results, declared errors with `reason` / `message` parameters, static methods without
  `rtId`, `METHOD_FORBIDDEN` and `METHOD_TARGET_NOT_FOUND` for a workload sent through the client of another concrete type).
- `CrossModelDtoGenerationTests` — DTOs of a model whose types derive from a type of another model compile: the
  base class of another model is qualified (`global::…System.v2.RtConfigurationDto`), same-model bases and `System/Entity`
  stay unqualified; a mutation DTO writes no `[JsonIgnore]` before an unsupported attribute; System.Communication with its
  System dependency compiles without warnings (`GeneratorFixtures.EmitWithDependencies`).
- `AsyncMethodClientTests` — the `RtTenantRepositoryMethodClient` generated from System.Bot 3.7.0: signature
  with `CkOperationHandle<T>`, the document selects `operation` (validated against the recorded schema of a test-2 tenant
  with System.Bot 3.7.0; the former document with `result` is rejected), the recorded accepted answer becomes the handle,
  `WaitForOperationAsync` over recorded `RUNNING` / `SUCCEEDED` answers (typed result, progress reports, `retryAfterSeconds`
  as delay and its bounds), declared error as result, `METHOD_OUTCOME_UNKNOWN` thrown, cancellation sends nothing more,
  `OPERATION_NOT_FOUND`, the list filter on the wire. The operations documents validate against the same schema.
- `StreamDataMethodClientTests` — the stream-data archive clients of System.StreamData 1.30.0 (`RawArchive`,
  `TimeRangeArchive`, `RollupArchive`; none for the abstract `Archive`, whose methods are on every concrete archive type,
  and none for `RecomputeJob`): one client method per CK method (13 + 14 + 21), the signatures of all methods incl. the
  static `CreateArchive` and the asynchronous `Recompute2Async` / `BackfillFromSource2Async` with `CkOperationHandle<T>`,
  the `{Method}Errors` constants equal to the model's declared errors in order, every document valid against the recorded
  schema of a stream-data tenant (broken documents rejected), and answers recorded from that tenant's method gateway as
  typed results (created rtIds, transition records, `STREAMDATA_INVALID_TRANSITION` with `fromStatus` /
  `attemptedTransition`, `STREAMDATA_ACTIVATION_FAILED`, `METHOD_TARGET_NOT_FOUND` thrown, a recompute followed by its
  handle to the completed job or to `STREAMDATA_RECOMPUTE_FAILED` with `jobRtId` / `reason`, a backfill without source
  data that succeeds without a job). `AsyncMethodClientTests` also covers `CkOperationWaitOptions.Timeout`.
- `SyncMethodClientGoldenTests` — snapshot gate: every `*MethodClient.g.cs` of the three synchronous fixture models
  is byte-identical to the output of the generator before async methods existed (`Fixtures/Golden/*.methodclients.golden.txt`).
- `MethodlessGeneratedCodeGoldenTests` — snapshot gate: all non-client sources of three real models are byte-identical
  to the output of the generator before method clients existed (`Fixtures/Golden`).

`tests/Sdk.ServiceClient.Tests/AssetRepositoryServices/Tenants/Methods/CkMethodRuntimeSupportTests` — response converter
and error reader.

### Fixtures and how to record them again

All fixtures are real build output; never edit them by hand.

| Fixture | Source | Recording |
|---------|--------|-----------|
| `ck-methodclienttest.yaml` / `.cache.json` | `Fixtures/MethodClientModel/ConstructionKit` | compile the folder with `Meshmakers.Octo.ConstructionKit.MsBuildTasks` (`OctoCompileCkModel=true`, `OctoPublishCkModel=false`, a project with `<ConstructionKitFolder Include="…/MethodClientModel/ConstructionKit" />`); copy `bin/…/octo-ck-libraries/<project>/out/ck-methodclienttest.yaml` and `obj/…/octo-ck-cache/<project>/out/ck-methodclienttest.cache.json` |
| `ck-assetrepositoryintegrationtest.yaml` / `.cache.json` | octo-asset-repo-services `tests/AssetRepositoryIntegrationTestCkModel/ConstructionKit` | same, pointing the `ConstructionKitFolder` at that folder |
| `assetrepo-integrationtest-schema.graphql.gz` | SDL of the asset repository's integration-test tenant, built by the real schema generation against a local MongoDB | in octo-asset-repo-services (DebugL chain built locally, local infrastructure running): `dotnet test tests/AssetRepositoryServices.IntegrationTests -c DebugL -e OCTO_SCHEMA_EXPORT_PATH=/tmp/schema.graphql --filter "FullyQualifiedName~SchemaExportTests"`, then `gzip -9 -c /tmp/schema.graphql > Fixtures/assetrepo-integrationtest-schema.graphql.gz`. Pass the path with `-e`; an exported shell variable does not reach the test host |
| `assetrepo-answer-*.json` | answers of the asset repository to generated documents of `AccessTestAccount` (declared error, `METHOD_FORBIDDEN`, success), executed with the client's variables on the real schema and method gateway (`MethodGatewayGraphQlTestFixture`, scripted handler) | a throw-away test in the octo-asset-repo-services integration tests (collection `MethodGateway`) that runs the `…Document` constants of the generated `RtAccessTestAccountMethodClient` through `ExecuteGraphQlAsync(document, variablesJson, user)` and writes `SerializeGraphQl(result)`; not committed there |
| `ck-system.identity-3.yaml` / `.cache.json` | System.Identity 3.9.0 compiled from octo-identity-services `src/Persistence.IdentityCkModel/ConstructionKit` (wave 1 used the released 3.2.0 from the CK catalog) | build `Persistence.IdentityCkModel` in DebugL (a feature environment holding octo-identity-services) and copy `bin/DebugL/net10.0/octo-ck-libraries/Persistence.IdentityCkModel/out/ck-system.identity-3.yaml` and `obj/DebugL/net10.0/octo-ck-cache/Persistence.IdentityCkModel/out/ck-system.identity-3.cache.json`; for a released version, the catalog restore (a scratch project with `Meshmakers.Octo.ConstructionKit.MsBuildTasks`, `OctoCompileCkModel=false`, `OctoPublishCkModel=false`, `construction-kits.yaml` importing `System.Identity-[3.x,4.0)`) gives the same files |
| `assetrepo-system-identity-schema.graphql.gz` | SDL of an asset repository tenant with the fixture's System.Identity imported (`IdentityCredentialGuardFixture`: integration-test tenant plus the embedded System.Identity snapshot) | in octo-asset-repo-services: put the `ck-system.identity-3.yaml` above as `testData/ck-models/ck-system.identity-<version>.yaml` and point `SystemIdentitySnapshotCkModel` (`ModelFullName`, file name) at it, then a throw-away test in collection `IdentityCredentialGuard` writes `ISchemaContext.GetOrCreateAsync(tenant).Print()` (as `SchemaExportTests` does); gzip it as above (`gzip -9 -n`). Not committed there |
| `assetrepo-identity-answer-*.json` | answers of the asset repository to generated identity documents on the same fixture, scripted handler. Wave 1 (`RtUserMethodClient`, recorded with 3.2.0): CreateUser success with result, ResetPassword and AddRole declared errors, ResetPassword without `UserManagement` → `METHOD_FORBIDDEN`, Merge success. Wave 2 (3.8.0): `group-*`, `client-*`, `role-*`, `api-scope-*`, `api-resource-*`, `data-permission-*`, `data-policy-*`, `external-mapping-*`, `email-domain-group-rule-*`, `identity-provider-*`; 3.9.0: `client-set-mirror-roles-*` (dry run with result, `MIRROR_ROLE_NOT_ALLOWED`, caller without `TenantManagement`) | the same throw-away test runs the `…Document` constants through `ExecuteGraphQlAsync(document, variablesJson, user)` and writes `SerializeGraphQl(result)`. Instance methods need an existing target (the gateway answers `METHOD_TARGET_NOT_FOUND` otherwise): seed one entity per type through the system tenant repository first (mandatory attributes, a `DataPolicy` with its `PolicyPermission` to a `DataPermission`). Secrets and generated secrets in the answers are dummies of the scripted handler |
| `ck-system.bot-3.yaml` / `.cache.json` | System.Bot 3.7.0 from octo-bot-services `src/SystemBotCkModel/ConstructionKit` (origin/main 8e951fd) | a scratch project with `Meshmakers.Octo.ConstructionKit.MsBuildTasks` and `Meshmakers.Octo.ConstructionKit.Models.System` (`OctoCompileCkModel=true`, `OctoPublishCkModel=false`, `<ConstructionKitFolder Include="…/SystemBotCkModel/ConstructionKit" />`); copy `bin/…/octo-ck-libraries/<project>/out/ck-system.bot-3.yaml` and `obj/…/octo-ck-cache/<project>/out/ck-system.bot-3.cache.json` |
| `ck-system.bot-3-10.yaml` / `.cache.json` | System.Bot 3.10.0 from octo-bot-services `src/SystemBotCkModel/ConstructionKit` (AB#10950: the asynchronous import methods `ImportCk-1`, `ImportFromCatalog-1`, `ImportRt-1`); input of `ImportMethodClientTests` only, no recorded schema | build `SystemBotCkModel` in DebugL (a lane holding octo-bot-services) and copy `bin/DebugL/net10.0/octo-ck-libraries/SystemBotCkModel/out/ck-system.bot-3.yaml` and `obj/DebugL/net10.0/octo-ck-cache/SystemBotCkModel/out/ck-system.bot-3.cache.json` under the names `ck-system.bot-3-10.*` |
| `assetrepo-system-bot-schema.graphql.gz` | SDL of a test-2 scratch tenant with System.Bot 3.7.0 | `octo-cli -c GraphQl -f <introspection query>` against the scratch tenant (standard introspection query of `graphql` 16, `getIntrospectionQuery`), then `printSchema(buildClientSchema(…))` with `graphql` 16 in Node; gzip as above |
| `assetrepo-bot-answer-*.json` | answers of the test-2 asset repository on the same scratch tenant: the dump mutation (`dump-accepted`), `runtime.operations` by id while `RUNNING` and after `SUCCEEDED`, an unknown id (`operation-not-found`) and the list with `methodId` / `state` (`operation-list`) | `octo-cli -c GraphQl` with the generated `DumpDocument` and `CkOperationsClient.GetOperationDocument` / `ListOperationsDocument`; the not-found body is the one `GraphQl` writes to standard error |
| `ck-system.communication-4.yaml` / `.cache.json` | System.Communication 4.19.0 compiled from octo-communication-controller-services `src/SystemCommunicationCkModel/ConstructionKit` (origin/main 194d695); the cache holds System 2.8.0 and System.Bot 3.9.0 | build `SystemCommunicationCkModel` in DebugL (a feature environment holding octo-communication-controller-services at the wanted commit) and copy `bin/DebugL/net10.0/octo-ck-libraries/SystemCommunicationCkModel/out/ck-system.communication-4.yaml` and `obj/DebugL/net10.0/octo-ck-cache/SystemCommunicationCkModel/out/ck-system.communication-4.cache.json` |
| `ck-system-2.yaml` | System 2.8.0 compiled from octo-construction-kit-engine `src/SystemCkModel` (origin/main bef7cff), the dependency whose `Configuration` the communication configuration types derive from | build `SystemCkModel` in DebugL and copy `bin/DebugL/net10.0/octo-ck-libraries/SystemCkModel/out/ck-system-2.yaml`; no cache file (it is emitted against the cache of `ck-system.communication-4`) |
| `assetrepo-system-communication-schema.graphql.gz` | SDL of an asset repository tenant with System.Bot 3.9.0 and System.Communication 4.19.0 imported (integration-test tenant of `MethodGatewayGraphQlTestFixture` plus both models as embedded snapshot models, imported System.Bot first: the import skips a model whose dependency is missing) | in octo-asset-repo-services (DebugL, local infrastructure): a throw-away fixture derived from `MethodGatewayGraphQlTestFixture` that registers the compiled `ck-system.bot-3.yaml` (octo-bot-services) and `ck-system.communication-4.yaml` as `ICkEmbeddedModel`s from `testData/ck-models` and imports both, and a throw-away test that writes `ISchemaContext.GetOrCreateAsync(tenant).Print()`; gzip as above (`gzip -9 -n`). Not committed there |
| `assetrepo-communication-answer-*.json` | answers of the same asset repository to generated communication documents, scripted handler: `adapter-*` (DeployUpdate success, RotateServiceAccountSecret record, SetChartVersion without `CommunicationManagement` → `METHOD_FORBIDDEN`), `adapter-pool-*` (GrantLease record, CancelQueuedExecution `QUEUED_EXECUTION_NOT_FOUND`, Scale `COMMUNICATION_DISABLED`, RefreshMirrors static record), `pipeline-*` (Execute record, Deploy `PIPELINE_DEPLOY_REJECTED` with `reason`, MoveToAdapter and SetDebugging records), `data-flow-deploy-failed`, `application-*` (Deploy warning record, Wake with an adapter pool's `rtId` → `METHOD_TARGET_NOT_FOUND`), `deployment-site-undeploy-failed`, `pipeline-trigger-deploy-all-success` | the same throw-away test seeds one entity per type through the system tenant repository (a `Pipeline` needs `PipelineDefinition`, `PipelineExecutionClass` and the `ParentChild` association to a `DataFlow` and `Executes` to an `Adapter`), runs the `…Document` constants through `ExecuteGraphQlAsync(document, variablesJson, user)` (user with role `CommunicationManagement`, scope `octo_api`) and writes `SerializeGraphQl(result)`. Result records and error parameters are dummies of the scripted handler |
| `ck-system.streamdata-1.yaml` / `.cache.json` | System.StreamData 1.30.0 compiled from octo-construction-kit-engine `src/StreamDataCkModel/ConstructionKit` (origin/main 1fbdf5e3); the cache holds System 2.8.0 | build `StreamDataCkModel` in DebugL and copy `bin/DebugL/net10.0/octo-ck-libraries/StreamDataCkModel/out/ck-system.streamdata.yaml` and `obj/DebugL/net10.0/octo-ck-cache/StreamDataCkModel/out/ck-system.streamdata.cache.json`, renamed with the major (`-1`) |
| `assetrepo-system-streamdata-schema.graphql.gz` | SDL of a scratch tenant with stream data enabled and System.StreamData 1.30.0 on a local lane stack | `octo-cli -c GraphQl -f <introspection query>` against the tenant (`getIntrospectionQuery` of `graphql` 16), then `printSchema(buildClientSchema(…))` in Node; gzip as above |
| `assetrepo-streamdata-answer-*.json` | answers of that tenant's asset repository (real handlers, real CrateDB): `time-range-*` (CreateArchive, Activate, AddColumn, DeleteArchive successes; Disable from `Created` → `STREAMDATA_INVALID_TRANSITION`; RetryActivation of a `Failed` archive → `STREAMDATA_ACTIVATION_FAILED`; Activate of an unknown id → `METHOD_TARGET_NOT_FOUND`), `rollup-*` (CreateArchive, Freeze, the accepted Recompute-2 handle of a rollup that was not activated (`rollup-recompute2-accepted`) and of the activated one (`rollup-recompute2-accepted-activated`, the same run as `operation-recompute-succeeded`), the accepted BackfillFromSource-2 handle), `operation-*` (`runtime.operations` of a recompute that succeeded, of one on a rollup that was not activated, and of a backfill without source data) | `octo-cli -c GraphQl -f <document> -vars @<file>` with the generated `…Document` constants and `CkOperationsClient.GetOperationDocument`; an error body is the one `GraphQl` writes to standard error; the `extensions` timing block of the service is dropped |
| `Golden/*.methodclients.golden.txt` | method clients of the synchronous fixtures before async methods (origin/main 7c48ed3) | re-record only for an intended change of the method client generator: concatenate every `*MethodClient.g.cs` in ordinal hint order as `//// {hint}\n{code}`. When a fixture model changes (for example System.Identity 3.8.0), record its golden with the generator of 7c48ed3 (a detached worktree of that commit with the new fixture files and a throw-away test writing the concatenation), so the gate still compares against the generator before async methods |
| `Golden/*.golden.txt` | generator output before method clients (origin/main a02fdf2) | re-record only for an intended change of the DTO generators: concatenate every non-client source of the fixture in ordinal hint order as `//// {hint}\n{code}` |

Recorded from octo-asset-repo-services 603d54f (2026-11-07). Re-record the schema and the
`ck-assetrepositoryintegrationtest` fixture together when the asset repository changes its method fields.
The System.Identity wave 1 answers were recorded from octo-asset-repo-services 603d54f with
System.Identity 3.2.0 (2026-11-07); the User methods are unchanged up to 3.9.0. The System.Identity fixture, the schema,
the wave 2 answers and the System.Identity golden were recorded from octo-identity-services 85e53896
(System.Identity 3.8.0) and octo-asset-repo-services 3eaa5f4 (2026-11-18); re-record them when a
System.Identity method signature, its errors or the method fields change. They were refreshed for System.Identity 3.9.0
(`Client.SetMirrorRoles-1`) from octo-identity-services 5144dfde and octo-asset-repo-services d1c15d07 (2026-11-28): the
fixture, the schema, the `client-set-mirror-roles-*` answers and the golden. The golden was written by the current
generator; against the previous golden it differs only by the added `SetMirrorRoles` member block and one method description
of the model (`Client.UpdateClient`), every other line is byte-identical, so the gate still holds for the existing clients.
The System.Communication fixture, schema and answers were recorded from octo-communication-controller-services
194d695 (System.Communication 4.19.0), octo-bot-services 1c631c5 (System.Bot 3.9.0) and octo-asset-repo-services 8f3cf5d
(2026-11-19); re-record them when a System.Communication method signature, its errors or the method fields change.
The System.StreamData fixture was compiled from octo-construction-kit-engine 1fbdf5e3 (System.StreamData 1.30.0); its
schema and answers were recorded on a local lane stack with octo-asset-repo-services 08f75d8 (2026-11-28); re-record
them when an Archive method signature, its errors or the method fields change.
The System.Bot schema and answers were recorded on test-2 (a scratch tenant, 2026-11-10); re-record them when the operation handle, `runtime.operations` or
`TenantRepository.Dump-1` change.
