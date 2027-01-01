# Changelog

Notable changes of the Octo SDK. Versions come from the release pipeline; entries name the work item.

New entries are fragments in `changelog.d/` (see `AGENTS.md`, "Changelog fragments"); a release collects them into a
section `## r<version> — <date>` above this one. Everything below `## Before r3.5.114` is the history written before
the switch and stays as it was.

## r3.6.3 — 2026-12-30

### Changed

- AB#11827: the CI pipeline pins the template alias of the release pull request step to `tpl-v1.24.0` (was `tpl-v1.22.0`), so a release tag opens a release pull request only with fragments that are on main and not yet deleted by an open release pull request (octo-pipeline-templates #101).

## r3.6.1 — 2026-12-27

### Changed

- AB#9580: the SDK packages target `net11.0` only (before: `net10.0`) and reference the 11.0.x Microsoft.Extensions packages. **Breaking** for consumers: a project that still targets `net10.0` can no longer restore these packages (NU1202) and must move to `net11.0` and the .NET 11 SDK first.

### Fixed

- AB#11813: `scripts/createDocumentation.ps1` documented `Sdk.Common.Web` from `src/Sdk.Common.Web`, a project that is not in this repository (it lives in `octo-communication-sdk`, whose CI documents it), so the log showed "Assembly not found". The call is removed. The script now checks every assembly and every `mmxmldoc2md` exit code, collects the failures and fails the step once at the end; before, only the exit code of the last call counted. Pester tests: `scripts/tests/createDocumentation.Tests.ps1`.

## r3.5.121 — 2026-12-23

### Security

- AB#11700: YamlDotNet is raised to 18.1.2 (GHSA-r5w3-c3gf-w53h). Its loader refuses more than 100 nested nodes, the
  value inside the innermost collection included, so `YamlToJsonConverter` now accepts 99 levels of nested sequences and
  mappings instead of 256 (`YamlToJsonConverterOptions.DefaultMaxDepth` is 99). A deeper document is refused with
  `YamlDocumentLimitExceededException` (`Limit` = `Depth`, `LimitValue` = 99) before it is loaded. A `MaxDepth` above 99
  has the effect of 99 instead of raising the limit; `ArgumentOutOfRangeException` is thrown only for a value that is not
  positive (before: also above 256). `DefaultMaxDepth` is a constant, so rebuild code that reads it.

## r3.5.117 — 2026-12-21

### Changed

- AB#11371: the template alias `pipelineTemplatesChangelog` of the CI pipeline is pinned to `tpl-v1.22.0`, so the release pull request of a release tag names the Platform Ops Sustain Feature of the quarter in force on the release date (was a fixed work item).

## r3.5.114 — 2026-12-18

### Added

- **Agent host workload kind** (AB#11118): `WorkloadTypeDto.AgentHost = 3` (appended) for the new `System.Communication/AgentHostWorkload`, and `IOperatorHub.DeclareSupportedWorkloadTypesAsync(IReadOnlyList<WorkloadTypeDto>)`, with which an operator declares the workload kinds it deploys right after `RegisterOperatorAsync`. The controller sends an agent host only to an operator that declared it; an operator that never calls the method counts as supporting Adapter, Application and AdapterPool only. A controller that pre-dates the method answers with a `HubException`, which the operator logs and ignores. The wire values of `WorkloadTypeDto` are pinned by a contract test. **Breaking** for `IOperatorHub` implementers: every class that implements `IOperatorHub` (the controller's operator hub, test doubles) must add `DeclareSupportedWorkloadTypesAsync(IReadOnlyList<WorkloadTypeDto>)`, otherwise it no longer compiles against this version; `IOperatorHubClient` and `OperatorHubClient` already carry it, so callers of the client need no change.

- AB#11227: `CommonConstants.TenantReaderRole` ("TenantReader"), the well-known read-only tenant role (seeded by
  `System.Identity.Bootstrap`, AB#11224). It is part of the engine's default reader set (AB#10501) and of the
  communication controller's reader roles (AB#11222), which now use this constant instead of their own.

### Changed

- **Changelog fragments** (AB#10895): new entries of this file are written as one file per change in `changelog.d/` instead of lines under `## Unreleased`, so parallel pull requests no longer conflict on `CHANGELOG.md`. The former `## Unreleased` section is now `## Before r3.5.114` with its text unchanged. CI validates the fragments; the release train opens one release pull request per release tag that collects them into `## r<version> — <date>` and deletes them. The rule is in `AGENTS.md`.

## Before r3.5.114

### Added

- AB#10950: a refused tus creation (`UploadModelFileWithTusAsync`, `RestoreRepositoryWithTusAsync`, the archive upload)
  throws `ServiceClientResultException` with the answer's status instead of BirdMessenger's `TusException`.
- AB#10950: `CkOperationWaitOptions.ToleratedReadFailure` / `ReadFailureTolerance` (default none / 10 minutes) let a
  wait for an operation read again through an expected failure, bounded in time, with
  `CkOperationReadFailureToleranceExceededException` when it lasts longer; `CkOperationReadFailures.IsTenantDoesNotExist`
  matches only the 404 `Tenant '<id>' does not exist.` of that tenant (restore of the caller's own tenant).
- AB#10950: `CkModelCompileFailedException` (a `ServiceClientResultException`, status 400): `ImportCkModelAsync` throws it
  for `400 CK_MODEL_COMPILE_FAILED` with the detail, file name and every finding (`Errors`, `Warnings`); the body stays in
  `ResponseContent`, only the exception message changes from the raw body to `CK_MODEL_COMPILE_FAILED: <detail>`.
  `FromMethodError(CkMethodError)` gives the same exception for the error of `ImportCk-1` (parameters `errors`,
  `warnings`, `fileName`, `message`); an older bot service without them gives `null`.
- AB#10950: `CkUpgradeBlockedException.FromMethodError(CkMethodError)` turns a `CK_UPGRADE_BLOCKED` refusal of the bot's
  import methods (error parameters `blockers`, `updateSet`, `message`) into the same exception as the REST 409, so
  clients print the same blocker list. Additive.
- AB#10950 (Feature AB#5706): tests prove the typed clients of the asynchronous import methods of
  `System.Bot/TenantRepository` (System.Bot 3.10.0: `ImportCk-1`, `ImportFromCatalog-1`, `ImportRt-1`): the generator
  emits `ImportCkAsync`, `ImportFromCatalogAsync` (model list as `IReadOnlyList<string>`) and `ImportRtAsync` (strategy
  enum), each returning a `CkOperationHandle<T>` with the declared errors, awaited with `CkOperationsClient`. No library
  change: consumers (octo-cli, octo-mcp-service) generate the clients from their `construction-kits.yaml`.

- AB#10950 (Feature AB#5706): `IBotServicesClient.UploadModelFileWithTusAsync(tenantId, filePath, …)` uploads a CK or RT
  model file (`.zip`, `.json`, `.yaml`) to the tenant's tus endpoint of the bot service and returns the `tusFileId` of
  `ImportCk-1` / `ImportRt-1` (metadata: tenant, file name, content type by extension as the REST multipart import).
  Interface change: the only implementer is `BotServicesClient`.

- AB#10948 (Feature AB#5706): `IBotServicesClient.DeprecatedEndpointUsed` (`BotDeprecatedEndpointEventArgs`: endpoint as
  route template and reason, never a tenant or job id) is raised for every call to the deprecated bot job API
  `system/v1/jobs` (REST wave `BotJobs1`): each `GetImportJobStatus` and each download fallback. Interface change: the
  only implementer is `BotServicesClient`.

- AB#10849 (Feature AB#10091): `IAiServicesClient.SetKnowledgePageStatusAsync(slug, SetKnowledgePageStatusRequestDto)`
  posts `{tenantId}/v1/knowledgePages/{slug}/status` of the AI service (the knowledge curator channel: a person's own
  token with the role `KnowledgeCurator`) and returns `KnowledgePageStatusDto` (slug, status, new version and its name).
  Since System.Ai 4.23.0 a person no longer writes a knowledge page through GraphQL; used by octo-cli
  `SetKnowledgePageStatus`. Interface change: the only implementer is `AiServicesClient` (octo-cli fakes it in tests).

- AB#9631: `IAssetServicesClient.MoveTenantAsync(tenantId, newParentTenantId, dryRun)` posts
  `{tenantId}/v1/tenants/move` in the client's tenant and returns `TenantMoveResultDto` (registry changes, former
  ancestors, moved tenants, affected identity providers and mirrored clients with their effect, and the client mirrors
  a former ancestor still tracks in `TrackedMirrors`). Refusal codes in `TenantMoveProblemCodes`, among them
  `MirroredClientsTracked` (409: the move is refused while a former ancestor tracks client mirrors in the moved
  tenants; unprovision them first). Used by octo-cli `MoveTenant`.

- AB#10676: `IAiServicesClient.RegisterCredentialsAsync(RegisterCredentialsRequestDto)` posts a Claude subscription
  credential in full shape (access and refresh token, both expiries, comma-separated scopes, subscription type, rate-limit
  tier, trusted-device token) to `POST {tenantId}/v1/credentials/register` with the client's bearer token and returns the
  lease snapshot. `RegisterCredentialsRequestDto.ToString()` prints no secret. Used by octo-cli `RegisterAiCredentials`.

- AB#9286: `JobDto.Warnings` (optional `IReadOnlyList<string>`): one English text per warning of a finished job, each naming
  what an administrator still has to do (a restore whose tenant notification failed: run ClearCache for the tenant).
  `HasWarnings` is also true when it has an entry. Additive: an older bot sends no field (`null`) and keeps the text in
  `Reason` only.
- AB#9894 (Feature F5.3): `CommonConstants.WorkloadDeploymentRole` (`WorkloadDeployment`), the narrow built-in role of the
  CD clients. System.Communication 4.26.0 admits it on `DeployableWorkload.SetChartVersion-1` and `Deploy-1` only (in
  addition to `CommunicationManagement`); `System.Identity.Bootstrap` 1.14.0 seeds it for the group `TenantOwners`.
  Additive.
- AB#10288: `ReportOutputFormatDto` (`Pdf`, `PdfA` = PDF/A-2b, `Xlsx`, `Docx`; serialized by name with System.Text.Json
  and Newtonsoft.Json) is the output format of a generated report, requested with the query parameter `outputFormat` of
  the report generation routes. `ReportStoreResultDto.OutputFormat` (nullable) confirms the rendered format; it is null
  in the answer of a report service that does not know the parameter and returned a PDF. `FileSystemRtId` (the id of the
  stored item) can now be read with Newtonsoft.Json too. The JSON of a set id is unchanged; Newtonsoft.Json now writes an
  empty id as an empty string instead of 24 zeros, as System.Text.Json does. Both forms are read as empty. Additive.
- AB#10273: `WorkloadDeploymentStatusDto.InstalledChartVersion` (optional): the chart version helm actually installed,
  which the Communication Operator reports after a successful deploy and the controller stores on the workload
  (`DeployedChartVersion`), so a confirmed agent deploy records what it installed. Additive on the operator hub: an
  older operator never sends it, an older controller ignores it.
- AB#9387: new DTO `PipelineTriggerSelectionDto` in `Communication.Contracts`, the optional body of the controller's
  `POST PipelineTrigger/deploy|undeploy` (System.Communication 4.24.0). The SDK's REST client gets **no** selection
  overload on purpose: a controller before 4.24.0 ignores the body and would act on every trigger of the tenant (fail
  open). A selection goes through the method client `RtPipelineTriggerMethodClient.DeployAllAsync` / `UndeployAllAsync`
  with the parameters `triggerRtIds`, `pipelineRtId`, `dataFlowRtId`, generated from `System.Communication-[4.24,5.0)`;
  an older controller refuses the unknown method parameters instead. The Obsolete texts of `DeployTriggersAsync` /
  `UndeployTriggersAsync` name the import range `System.Communication-[4.24,5.0)` for the selection, and the DTO's doc
  comment warns that a caller sending it in its own HTTP request must check the server version first. The selection
  ships with System.Communication **4.24.0** (AB#5701 Fix): the texts first named 4.22.0, but 4.22.0 (AB#10274) and
  4.23.0 (AB#10273) were released without it, so a 4.22.0 or 4.23.0 controller also ignores the REST body.
- AB#9926 (Feature F5.3): the method client of `System.Identity/Client.SetMirrorRoles-1` (System.Identity 3.9.0), the
  roles a client hands to its mirrors in every child tenant, proven for consumers: the System.Identity test fixture,
  the recorded asset repository schema and the golden moved to 3.9.0, new recorded answers (dry run with the per-tenant
  result record, `MIRROR_ROLE_NOT_ALLOWED`, `METHOD_FORBIDDEN`) in `IdentityWave2MethodClientTests`. No change of the
  shipped SDK surface (the SDK ships no System.Identity clients; consumers generate them from `System.Identity-[3.9,4.0)`).
  Docs: `docs/method-clients.md`, `docs/method-client-migration-guide.md`.
- AB#9059 (stream-data archives, Feature F5.4): method clients for the archive operations, proven against
  `System.StreamData` 1.30.0. The SDK ships no System.StreamData surface; a consumer generates
  `RtRawArchiveMethodClient`, `RtTimeRangeArchiveMethodClient` and `RtRollupArchiveMethodClient` from
  `System.StreamData-[1.30,2.0)` (with `System`): the archive lifecycle, rollup freeze / unfreeze / rewind, the column and
  computed-column methods, the static `CreateArchive`, and `Recompute2Async` / `BackfillFromSource2Async`, which return an
  operation handle that `CkOperationsClient.WaitForOperationAsync` follows to the completed job. Tests:
  `StreamDataMethodClientTests` (signatures, declared errors, documents against a recorded stream-data schema, answers
  recorded from a stream-data tenant). Migration guide section "Stream-data archives" with the operation map. The replaced
  `IStreamDataServicesClient` methods became `[Obsolete]` after octo-cli and octo-mcp-service switched (AB#9060), see
  "Deprecated". Known limitation: the DTO generator
  maps a nullable `Int64` record member to `int?`, so the create records cannot carry bucket widths above
  `Int32.MaxValue` milliseconds yet.
- AB#9059: `CkOperationWaitOptions.Timeout` bounds a wait for an operation: the last delay ends at the timeout, the
  operation is read once more, and when it is still not final the wait throws the new `CkOperationWaitTimeoutException`
  (a `TimeoutException`, with `OperationId`, `Timeout` and `LastOperation`). Like the cancellation token it ends only the
  wait. Additive: the default `null` waits as before.
- `IAssetServicesClient.ValidateBlueprintAsync(tenantId, blueprintFilePath)` (AB#9371): posts a zip of the blueprint
  folder or a `blueprint.yaml` to `POST {tenantId}/v1/blueprints/validate` and returns `BlueprintDraftValidationResponseDto`
  (findings with stable codes 149-167). Needs an asset repository with AB#9371. Additive: one new interface member
  (implemented by `AssetServicesClient` only).
- `IAssetServicesClient.GetCkCatalogModelTypesAsync` (AB#9370): one page of the types, association roles and enums of a
  catalog CK model version, read without importing it (`GET system/v1/ckmodelcatalog/{catalog}/{modelId}/types`, needs
  an asset repository with AB#9370; an older one answers 404 without problem code). DTOs
  `CkCatalogModelTypesResponseDto` and friends in `AssetRepositoryServices.CkModelCatalog`. Additive: one new interface
  member (implemented by `AssetServicesClient` only).
- AB#8690: `IAiServicesClient` reads and sets the monthly LLM spend cap of the central-key LLM gateway:
  `GetAiSpendAsync()` (own tenant, `{tenant}/v1/aiSpend`), `ListAiSpendCapsAsync()`, `GetAiSpendCapAsync(tenantId)`,
  `SetAiSpendCapAsync(tenantId, SetAiSpendCapRequestDto)` and `GetAiSpendCapAuditAsync(tenantId, limit)` under
  `system/v1/aiSpendCaps` (system-tenant token with the role `AiBudgetAdmin`). New DTOs in `AiSpendDtos.cs`. Interface
  change: implementations and fakes of `IAiServicesClient` outside this repository need the five members.
- AB#9572: `IAiServicesClient.ApplyStarterDefaultSpendCapAsync(tenantId)` gives a tenant the cluster's default monthly
  LLM cap on the central key, once (`POST system/v1/aiSpendCaps/{tenantId}/starterDefault`, system-tenant token with the
  role `TenantManagement`). No amount in the request; the answer (`StarterSpendCapResultDto`) says `created`, `exists`
  (left unchanged) or `notConfigured` (nothing written). Interface change on top of AB#8690 (merge order: AB#8695 branch
  first, then AB#8452): implementations and fakes of `IAiServicesClient` outside this repository need the member.
- AB#9577: `IAssetServicesClient.CreateTenantAsync(childTenantId, databaseName, scratch, blueprintId)` creates a child
  tenant with a catalog blueprint applied in one call (`blueprintId` = `<Name>-<version>`). The asset repository applies
  it in the create transaction; an unknown or failing blueprint aborts the create, leaves no tenant behind and throws
  `ServiceClientResultException` with the service's 400 message ("Blueprint application failed: …"). The query
  parameter is sent only when set, so the existing overloads send a byte-identical request. Additive: no implementer of
  the interface outside this repository (consumers mock it). Tests: `CreateTenantWithBlueprintClientTests` (loopback).
- AB#9052 (communication wave 3, Feature F5.3): method clients for the System.Communication operations, proven against
  `System.Communication` 4.19.0. The SDK ships no System.Communication surface; a consumer generates
  `RtAdapterMethodClient`, `RtAdapterPoolMethodClient`, `RtApplicationMethodClient`, `RtPipelineMethodClient`,
  `RtDataFlowMethodClient`, `RtDeploymentSiteMethodClient` and `RtPipelineTriggerMethodClient` (22 CK methods, 30 client
  methods: the four `DeployableWorkload` methods on each concrete workload type) from `System.Communication-[4.19,5.0)`,
  including the methods without an SDK REST wrapper (`DeployUpdate`, `Wake`, `ReconcileServiceAccount`, the pool mirrors
  and the lease). Tests: `CommunicationMethodClientTests` (one client method per CK method, signatures of the
  replacements, declared error constants equal to the model's, every document validated against the recorded schema of
  an asset repository tenant with System.Communication 4.19.0, answers recorded from its method gateway as typed results).
  New fixtures: `ck-system.communication-4.*`, `ck-system-2.yaml`, `assetrepo-system-communication-schema.graphql.gz`,
  `assetrepo-communication-answer-*.json` (`docs/method-clients.md`). Migration guide: "Communication wave 3". Additive:
  the replaced `ICommunicationServicesClient` methods became `[Obsolete]` after octo-cli and octo-mcp-service switched
  (AB#9053), see "Deprecated".
- AB#9044 (identity wave 2, Feature F5.2): method clients for the identity wave 2 operations, proven against
  `System.Identity` 3.8.0. The SDK still ships no System.Identity surface; a consumer generates `RtGroupMethodClient`,
  `RtClientMethodClient`, `RtRoleMethodClient`, `RtApiScopeMethodClient`, `RtApiResourceMethodClient`,
  `RtDataPermissionMethodClient`, `RtDataPolicyMethodClient`, `RtExternalTenantUserMappingMethodClient`,
  `RtEmailDomainGroupRuleMethodClient` and one client per concrete identity provider type from
  `System.Identity-[3.x,4.0)`. Tests: `IdentityWave2MethodClientTests` (one client method per CK method, signatures of the
  replacements, declared error constants equal to the model's, answers recorded from the asset repository's method
  gateway as typed results). The System.Identity fixtures, the recorded schema and the sync-client golden of System.Identity
  (generator of 7c48ed3) are re-recorded with 3.8.0 (`docs/method-clients.md`). Migration guide: "Identity wave 2" (operation
  map from the 57 REST write methods of `IIdentityServicesClient` to the method clients, differences, error mapping).
  The REST methods became `[Obsolete]` after octo-cli and octo-mcp-service switched (see "Deprecated"),
  as in AB#8860.
- AB#8966: blueprint uninstall results and dry run. `BlueprintUninstallResultDto` gains `DryRun`, `DeletedEntities`
  (`BlueprintUninstallDeletedEntityDto`: key, ckTypeId, entityId, wellKnownName, `TenantOwned`) and `TenantOwnedKept`
  (`BlueprintTenantOwnedKeptEntityDto`: the same identity plus `Reason` - `Edited` | `Referenced` | `NotComparable` | `EraseFailed`, a string -
  and `ReferencedBy`); all empty or false from asset repositories without AB#8966. New
  `IAssetServicesClient.PreviewUninstallBlueprintAsync(tenantId, blueprintName, cascade)` calls
  `POST blueprints/{name}/uninstall/preview`, a route of its own: an older asset repository answers 404 and never
  uninstalls. Additive: one new interface member (implemented by `AssetServicesClient` only).
  - **Behaviour change:** `UninstallBlueprintAsync` (and the dry run) return a 409 "blocked by dependents" as a result with
    `Success = false` and `BlockingDependents` instead of throwing `ServiceClientResultException`, so callers can name the
    dependents (octo-cli's `--cascade` hint never ran before).

### Changed

- AB#10948 (Feature AB#5706): `DownloadDumpToFileAsync` and the obsolete `DownloadExportRtResultAsync` download from the
  tenant route `{tenantId}/v1/jobs/download?id=` instead of the deprecated `system/v1/jobs/download`; only a 404 or 405
  there (a bot service older than AB#5070) falls back to the system route and raises `DeprecatedEndpointUsed`. A 403
  never falls back. Docs: `docs/bot-and-stream-data-clients.md`, "Job API and its replacement".

### Removed

- AB#10676: `IAiServicesClient.RedeemTicketAsync` (and its implementation). The one-time credential ticket path is gone
  in the AI service; a credential is registered with `RegisterCredentialsAsync` by a logged-in user. **Breaking** for
  callers of the removed method (only octo-cli's `RedeemAiTicket`, removed in the same Feature).

### Deprecated

- AB#9059 (part 2, after the CLI/MCP switch of AB#9060): the 15 archive operations of `IStreamDataServicesClient` (and
  `StreamDataServicesClient`) that the System.StreamData methods replace are `[Obsolete]` (warning, not error), each
  with a pointer to its method client (`StreamDataMethodObsoleteMessages`): `ActivateArchiveAsync`,
  `DisableArchiveAsync`, `EnableArchiveAsync`, `RetryArchiveActivationAsync`, `DeleteArchiveAsync`,
  `FreezeRollupArchiveAsync`, `UnfreezeRollupArchiveAsync`, `RewindRollupWatermarkAsync`, `RecomputeArchiveAsync`,
  `BackfillRollupFromSourceAsync` (these two name `Recompute2Async` / `BackfillFromSource2Async` plus
  `CkOperationsClient.WaitForOperationAsync`), `AddArchiveColumnAsync`, `AddComputedColumnAsync`,
  `RemoveComputedColumnAsync`, `UpdateComputedColumnFormulaAsync`, `RetryComputedColumnBackfillAsync`. They keep
  calling REST during their REST window. The reads, the rollup repair, the tenant switches and the row writes stay.
  **Consumers with warnings-as-errors get `CS0618`**; no `src` of octo-cli, octo-mcp-service, octo-mesh-adapter or
  octo-bot-services calls them (AB#9060); two octo-cli tests that assert the REST method is not called suppress the
  warning around that assertion (octo-cli, merged before this change). Tests: `StreamDataRestMethodsObsoleteTests`.
- AB#9052 (part 2, after the consumer switches of AB#9053 and AB#9868): the 15 operation methods of `ICommunicationServicesClient` (and
  `CommunicationServicesClient`) that the System.Communication methods replace are `[Obsolete]` (warning, not error),
  each with a pointer to its method client (`CommunicationMethodObsoleteMessages`): `DeployPipelineAsync`,
  `ExecutePipelineAsync`, `SetPipelineDebuggingAsync`, `MovePipelinesToAdapterAsync`, `DeployDataFlowAsync`,
  `UndeployDataFlowAsync`, `UpdateWorkloadChartVersionAsync`, `DeployWorkloadAsync`, `UndeployWorkloadAsync`,
  `DeployDeploymentSiteAsync`, `UndeployDeploymentSiteAsync`, `DeployTriggersAsync`, `UndeployTriggersAsync`,
  `CancelQueuedExecutionAsync`, `RotateServiceAccountSecretAsync`. They keep calling REST during their REST window.
  **Consumers with warnings-as-errors get `CS0618`**; octo-cli and octo-mcp-service call the method clients
  (AB#9053), octo-mesh-adapter suppresses the warning at its one remaining REST call (`DeployPipeline@1`, until
  AB#9563) and its test mocks of that call (AB#9868, merged before this change).
  Tests: `CommunicationRestMethodsObsoleteTests`.
- AB#9044 (identity wave 2, Feature F5.2): 57 REST write methods of `IIdentityServicesClient` (and the
  `IdentityServicesClient` implementations) are `[Obsolete]` (warning, not error), each with a pointer to the method client
  a consumer generates from `System.Identity-[3.x,4.0)`, `x` the version whose REST endpoint is a facade over the method:
  group membership and roles, client roles and overlay URIs (3.3); client and API resource secrets, data permission grants
  and the policy enforcement switch (3.4); client mirrors, admin provisioning and the mapping create, also
  `GrantExternalTenantUser` (3.5); role, group, API scope and API resource create/update/delete (3.7); identity provider,
  e-mail domain group rule, data permission and policy, client create/update/delete and mapping update/delete (3.8).
  Messages in `IdentityServices/IdentityMethodObsoleteMessages`, gated by `IdentityWave2RestMethodsObsoleteTests`, which
  also pins the exact set of obsolete methods (waves 1 and 2). The methods keep calling REST during their REST window; the
  reads stay. **Consumers with warnings-as-errors get `CS0618`**; octo-cli and octo-mcp-service switched before (AB#9045 /
  AB#9046; the last uses removed by octo-cli #97 and octo-mcp-service #99, Tasks AB#9697 / AB#9698, which merge
  before this change). Tests: `IdentityWave2MethodClientTests` (System.Identity 3.8.0 as generator input; signatures, declared
  errors equal to the model's, recorded schema and method-gateway answers). The System.Identity fixtures, the recorded
  schema and the sync-client golden of System.Identity are re-recorded with 3.8.0 (`docs/method-clients.md`). Migration
  guide: "Identity wave 2".
- AB#8860: `IIdentityServicesClient.CreateUser` and `ResetPassword` (and the `IdentityServicesClient` implementations)
  are `[Obsolete]` (warning, not error) with a pointer to `RtUserMethodClient.CreateUserAsync` / `ResetPasswordAsync`
  generated from `System.Identity-[3.2,4.0)`. They keep calling REST (`POST users`, `POST users/ResetPassword`) during
  their REST window. The first-party consumers switched before (octo-cli #83, octo-mcp-service #74, AB#8418); no
  first-party repository calls the two methods any more. External consumers with warnings-as-errors get `CS0618`; the
  method client needs `Methods:Identity:EnablePasswordMethods` on the identity service — where it is off, keep the REST
  call and suppress the warning at that call only (`docs/method-client-migration-guide.md`, "Identity wave 1").

### Fixed

- AB#10711: tests only. The loopback fixture `LoopbackHttpService` of `Sdk.ServiceClient.Tests` is a raw `TcpListener`
  HTTP responder instead of `HttpListener`, so the whole project runs green on Windows too: HTTP.sys refused the encoded
  slash of the tenant id `../system` (`..%2Fsystem`) with 403, and the two `TenantIdWithPathSeparators` tests failed
  there. The fixture records the request target exactly as sent; no assertion changed.
- AB#10670: `IIdentityServicesClient.GetIdentityProvider(rtId)` returns the identity provider with its concrete type
  (`OctoTenantIdentityProviderDto`, `GoogleIdentityProviderDto`, ...). The identity service answers
  `GET identityProviders/{rtId}` with an `IdentityProvidersResult` holding the one provider, which the client read as a
  bare `IdentityProviderDto`: every read came back as the base type with no fields, so octo-cli `UpdateIdentityProvider`
  and `DeleteIdentityProvider` refused every provider type. A result without a provider throws
  `ServiceClientResultException` with `NotFound`, as an unknown id (HTTP 404) already did.
- AB#9667: `YamlToJsonConverter` converts caller-supplied YAML within bounded memory and stack. Before loading, it scans
  the token stream and refuses a document that expands to more than 200,000 nodes once its aliases are resolved (the
  "billion laughs" shape), nests more than 256 levels deep with its aliases expanded (the YAML loader is recursive and
  compares mapping keys by content, so a deeper document or alias chain overflowed the stack and crashed the process
  uncatchably), or uses an alias to an anchor that is not complete yet
  (recursive or forward). The conversion counts its nodes against the same budget, and JSON input of
  `ToJsonNodeAutoDetect` is held to it after parsing. The refusal is the new
  `YamlDocumentLimitExceededException` (a `NotSupportedException`, so existing handlers keep working) with `Limit`,
  `LimitValue` and `ErrorCode` `YAML_DOCUMENT_LIMIT_EXCEEDED`; its message names the limit and never quotes the document.
  New overloads `ToJsonNode(yaml, YamlToJsonConverterOptions)` and `ToJsonNodeAutoDetect(definition,
  YamlToJsonConverterOptions)` take other limits (`MaxNodes`, `MaxDepth` up to 256); the existing overloads apply the
  defaults. Before, a nesting deeper than 256 levels threw a plain `NotSupportedException` during the conversion, after
  the recursive load. Tests: `YamlToJsonConverterLimitsTests`.

- AB#9493: the DTO generator compiles models whose types derive from a type of another model, or carry attributes it does
  not support. A base type of another model is now referenced with the namespace of that model's DTOs
  (`global::{root}.DataTransferObjects.{Model}.v{Major}.Rt{Base}Dto`; before: unqualified, CS0246 - e.g. the 16
  System.Communication types deriving from `System@2/Configuration`); a base of the same model and `System/Entity` stay
  unqualified. A mutation DTO no longer writes `[JsonIgnore]` before an attribute it generates no property for (an
  unsupported value type such as Binary or BinaryLinked, which only becomes a comment, or an Enum or Record attribute
  without its element id, which produces nothing); the attribute had attached to the next property (CS0579 duplicate
  attribute, e.g. `RtEnergyCommunityConfigurationMutationDto`). Generated code changes in exactly two places: the base
  class of every type DTO whose base type belongs to another model than `System/Entity` (now qualified, see the
  behaviour change below), and one line less per such attribute of a mutation DTO (DTO golden of
  `ck-assetrepositoryintegrationtest`: three lines). Models without either keep byte-identical sources.
  - **Behaviour change:** the generated base class of a type DTO deriving from a type of another model (not
    `System/Entity`) changes from `Rt{Base}Dto` to `global::{root}.DataTransferObjects.{Model}.v{Major}.Rt{Base}Dto`. It
    expects the base model's DTOs in the same generated root namespace, i.e. the consumer generates the base model too
    (imports it in `construction-kits.yaml`). A consumer that compiled such a derived type before only through a
    hand-written `using` to DTOs of another root namespace or another assembly now gets CS0234 and must generate the base
    model in the same project.
  - **Not covered:** only type bases are qualified. A record deriving from a record of another model, and an Enum or
    Record attribute whose enum or record belongs to another model, are still generated unqualified
    (`Rt{Base}RecordDto`, `Rt{Name}Enum`) and need a `using` of that model's DTO namespace; System.Communication has
    none.
- AB#8920: a tenant dump download (`IBotServicesClient.DownloadDumpToFileAsync`) or a file download of the files client
  whose connection dies silently no longer waits forever. The response body is read with a read-idle timeout, the new
  `ServiceClientOptions.StreamReadIdleTimeout` (default 2 minutes, zero or negative = none): a read that gets no data for
  that long throws a `TimeoutException` naming the transfer, and the dump download deletes its part file. The timer
  restarts with every read, so a slow but progressing download is never aborted.

- AB#8885: `IBotServicesClient.StartRestoreFromUploadAsync` (AB#8447) gets an overload with `overrideForeignOwnership`
  (AB#8672), shaped like the one of `RestoreRepositoryWithTusAsync`: every parameter required, the query parameter
  `overrideForeignOwnership=True` is sent only when set, the short signature keeps its defaults and restores without the
  override. `RestoreRepositoryWithTusAsync` with the override now passes it on to the start of the job. Repairs the compile
  of `main` after #107 and #109 met. Additive interface member: implementations outside this repository (none known) need it.

### Added

- AB#8778: `BlueprintUpdatePreviewDto` and `BlueprintUpdateResultDto` read `TenantOwnedRefreshed` (unedited tenant-owned
  seed entities the update writes with the changed seed; not in `Safe` mode) and `TenantOwnedUpdateAvailable` (entities it
  keeps although the seed changed, because their content differs from the installed seed or the comparison was not possible). Empty against older services.
- **Upload and start separately (AB#8447, F3.6).** `IBotServicesClient.UploadRestoreFileWithTusAsync` and
  `UploadArchiveDataWithTusAsync` upload a backup or an archive data export with tus (in parts, with resume) and return the tus file
  id without starting anything; `StartRestoreFromUploadAsync` and `StartImportArchiveDataFromUploadAsync` start the REST job from
  such an upload. octo-cli uses them to start `System.Bot/TenantRepository.Restore-1` / `ImportArchiveData-1` with the upload and to
  fall back to the REST job with the same upload. `RestoreRepositoryWithTusAsync` and `StartImportArchiveDataWithTusAsync` are
  unchanged (now composed of the two steps). Additive interface members: implementations outside this repository (none known) need them.

- **Operation handles of asynchronous CK methods (AB#8446, F3.6).** The generated client of a method declared
  `execution.mode: async` returns `CkMethodResult<CkOperationHandle<T>>` (`CkOperationHandle` without a result) and selects
  `operation { operationId acceptedAtUtc retryAfterSeconds expiresAtUtc }` instead of `result`; before, it selected `result`,
  which the asset repository's schema does not have for an asynchronous method (AB#8444), so the call failed. The new
  `CkOperationsClient` reads the operations through `runtime.operations`: `GetOperationAsync`, `ListOperationsAsync`
  (method, state, since, all owners, paging), `WaitForOperationAsync` (typed result on `SUCCEEDED`, declared error as
  `CkMethodResult.Error`, every other code such as `METHOD_OUTCOME_UNKNOWN` thrown as `CkMethodCallException`; waits
  `retryAfterSeconds` between reads, within 1-30 s; progress callback; the cancellation token ends only the wait) and
  `WaitForCompletionAsync` (the final operation as read). `OPERATION_NOT_FOUND` / `OPERATION_QUERY_REFUSED` throw
  `CkOperationQueryException`. Clients of synchronous methods are byte-identical (golden `SyncMethodClientGoldenTests`).
  Needs an asset repository with AB#8444. Docs: `docs/method-clients.md`, "Asynchronous methods".

- **Raw-archive writes and corrections (AB#8590).** `IStreamDataServicesClient.InsertAsync(tenantId, archiveRtId,
  IReadOnlyCollection<RawPointDto>)` posts to `{tenantId}/v1/streamdata/archives/{archiveRtId}/insert` of the asset repository
  and returns `StreamDataWriteResultDto`. `RawPointDto` mirrors `TimeRangePointDto` with `Timestamp` (sent as UTC; an unspecified
  kind is UTC) and reuses `StreamDataOrigin`. A raw row is identified by archive + `RtId` + `Timestamp` (milliseconds); a manual
  point must name every ingested column (null allowed). A refusal (400, 403, 409) throws - a batch with a manual point needs the
  tenant role `StreamDataAdmin` on both `InsertAsync` and `InsertTimeRangeAsync`, otherwise the service answers 403. An empty
  batch returns an empty result without a call; an answer without a readable write result
  throws instead of reporting rows as stored. Needs an asset repository with AB#8590 (an older one answers 404). Existing
  signatures are unchanged.

- **Coded 403 refusals reach the caller (AB#8529).** A tenant-scope call of `AssetServicesClient` that the service refuses
  with `403` and a body `{"message": "...", "code": "..."}` (e.g. the asset repository's `DataModelManagementPolicy`, code
  `DataModelManagementRequired`) now throws `ServiceClientResultException` (status `Forbidden`, `ResponseContent` set, message =
  service message plus code) instead of `TenantTokenExchangeDeniedException` with the provisioning hint, which pointed to the
  wrong remedy. A `403` without a code behaves as before. `ServiceProblem.TryParse` uses `message` as `Detail` when the body
  carries a `code`. New constants `AuthorizationProblemCodes.DataModelManagementRequired` (Communication.Contracts).

- **Sibling-tenant grants for CLI and MCP (AB#8346).** `IIdentityServicesClient.GrantExternalTenantUser` creates an
  external tenant user mapping and returns it as stored (user name from the source tenant, group names).
  `GetCrossTenantGrantPermissions` / `UpdateCrossTenantGrantPermissions` read and replace the tenant's allow-list as a
  source of sibling-tenant grants (`CrossTenantGrantPermissionsDto`, identity AB#8345); the optional `ifMatch` argument
  is sent as `If-Match` and is reserved for AB#8432. `ServiceProblem.TryParse` reads RFC 9457 problem answers (code,
  `retryAfterSeconds`, `unknownGroupIds`, `existingMappingId`) from a `ServiceClientResultException`, whose new
  `ResponseContent` property carries the response body. All additive; existing members are unchanged.

- **Typed CK method clients (AB#8423, F5.5).** `Meshmakers.Octo.Sdk.SourceGeneration` emits `Rt{Type}MethodClient` for
  every concrete CK type with methods: one async method per CK method on top of `ITenantClient.SendMutationAsync`,
  following the asset repository's typed method mutations (AB#5670). Declared method errors come back as
  `CkMethodResult.Error`; other errors throw `CkMethodCallException` (a `QlQueryErrorException`). Runtime support in
  `Meshmakers.Octo.Sdk.ServiceClient` (`AssetRepositoryServices.Tenants.Methods`). Docs: `docs/method-clients.md`,
  migration guide skeleton `docs/method-client-migration-guide.md`.
- `QlQueryErrorException.Errors`: the GraphQL errors of the response with their `extensions` (set by `TenantClient`).
- **User method clients, identity wave 1 (AB#8416, F5.1).** Consumers generate `RtUserMethodClient` from
  `System.Identity-[3.2,4.0)` (`construction-kits.yaml`): `CreateUserAsync`, `ResetPasswordAsync`, `AddRoleAsync`,
  `RemoveRoleAsync`, `SetRolesAsync`, `MergeAsync`, `ChangePasswordAsync`, `SetPasswordAsync`. The SDK ships no
  System.Identity surface of its own; System.Identity 3.2.0 is generator input of the tests only
  (`UserMethodClientTests`: signatures, documents validated against a recorded asset-repository schema with
  System.Identity, declared errors as typed results from recorded answers). Migration guide section "Identity wave 1".

### Deprecated

- `IIdentityServicesClient.AddRoleToUser` and `RemoveRoleFromUser` (and the `IdentityServicesClient` implementations)
  are `[Obsolete]` (warning) with a pointer to `RtUserMethodClient.AddRoleAsync` / `RemoveRoleAsync` generated from
  `System.Identity-[3.2,4.0)` (AB#8416). They keep calling REST during their REST window. Consumers with
  warnings-as-errors get `CS0618` and switch (octo-cli: AB#8417, octo-mcp-service: AB#8440).
- `CreateUser` and `ResetPassword` are obsolete too, see the AB#8860 entry under "Deprecated" above.

### Changed

- `QlMutationResponseConverter` also reads a single object under the per-type mutation field (method fields); lists
  (create/update/delete) are read as before.
- AB#9593: third-party NuGet packages raised to the newest version of the .NET 10 line: NLog 6.2.2,
  NLog.Extensions.Logging 6.3.0, RestSharp 114.1.0, NJsonSchema 11.6.2, System.IdentityModel.Tokens.Jwt 8.23.0 and the
  test tooling (Microsoft.NET.Test.Sdk 18.12.0, xunit.v3.mtp-off 4.0.3, xunit.runner.visualstudio 4.0.1,
  coverlet.collector 10.1.1). The runtime-aligned packages were already on the newest 10.0.x (10.0.15).
  `Microsoft.CodeAnalysis.*` stays on 5.3.0, the Roslyn version of the pinned .NET SDK (see the comments in
  `Sdk.SourceGeneration.csproj` and `Sdk.Common.csproj`).

### Unchanged

- Generated sources of models and types without methods are byte-identical (snapshot gate
  `MethodlessGeneratedCodeGoldenTests`).
