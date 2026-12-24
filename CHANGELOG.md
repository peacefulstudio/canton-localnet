# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [0.11.0-1] - 2026-12-19

### Changed

- The vendored Splice moves from 0.10.6 to 0.11.0. The Canton inside moves from 3.7.7 to 3.8.1. The default protocol version (37) does not change: `CANTON_PROTOCOL_VERSION` still overrides it, and the app synchronizer bootstrap now reads that variable too, where it used `ProtocolVersion.latest`.
  - Upstream's `cluster/compose/localnet` tree changes in seven files. Canton now initializes each participant itself, where the confs used to set `generate-topology-transactions-and-keys = false` with `identity.type = manual`: each participant names its identifier with `init.identity.identifier.name`. The `sv-validator-1` participant keeps the identifier `sv-validator-1`, and the `a-validator-1` to `d-validator-1` participants take `participant`, as the Splice apps expect.
  - The `sv-validator-1` and `a-validator-1` sequencers move from the reference driver to the BFT driver, listening on ports 5010 and 5020 inside the `canton` container, and their driver schema is now the sequencer's own schema (`sequencer`, `app-sequencer`). The 0.10.x volumes hold the old identities and schema, so start 0.11.0 on fresh volumes: run `make clean` (or `canton-localnet down --volumes`) before the first `make up`.
  - Upstream's Daml model changes add the dedicated synchronizer registration, raise the minimum Canton Coin package versions and bound the length of identifiers.
  - Upstream lists the Canton 3.8.0 breaking changes as: Ledger API yes, Admin API and console yes, protocol yes ("Synchronizers on protocol version 37 are not affected"), configuration yes. For Canton 3.8.1 it lists: Ledger API yes, Admin API and console no, protocol no, configuration yes. Canton 3.8.1 supports protocol versions 36, 37 and 38. The Ledger API changes upstream states:
    - `SYNC_SERVICE_BECAME_PASSIVE` is no longer reported, and `SUBMISSION_DURING_SHUTDOWN` uses the status code `UNAVAILABLE` instead of `ABORTED`. Upstream: "Clients that retry on `ABORTED` must also retry on `UNAVAILABLE`."
    - "The JSON Ledger API redacts error details in the same way as the gRPC Ledger API."
    - The participant bounds the size of the fields of Ledger API requests, including the size of bytes fields such as the `dar_file` of an upload. A request over a limit is rejected with `FIELD_CARDINALITY_LIMIT_EXCEEDED` or `FIELD_SIZE_LIMIT_EXCEEDED`, and all limits stay bounded by the gRPC maximum inbound message size (`max-inbound-message-size`, default 10 MiB). Upstream lists this under new features, not under its breaking changes.
    - `SubmitAndWait*` and `ExecuteAndWait*` track a command for at most `max-tracking-timeout` (default 5 minutes), even if the request sets a longer gRPC deadline. Upstream: this affects only applications that set a gRPC deadline longer than 5 minutes, and the outcome of such a command is read from the completion stream.
  - Upstream's configuration change in Canton 3.8.1: "The default signing scheme for new keys is EC-P384 with EC-DSA-SHA384, for both the JCE and the KMS crypto provider." It applies to keys a node generates afterwards and leaves existing keys unaffected. The confs in this repository set no signing defaults, so a LocalNet on fresh volumes generates its keys with the new default.
  - Upstream's Canton 3.8.0 also rejects "scope-only" JWTs (a `scope` claim and no audience) by default. This does not affect LocalNet: every `app-auth.conf` sets `target-audience`.

### Fixed

- Fix `DarUploader` freezing a participant's JSON Ledger API when several tests upload a DAR at the same moment. Canton 3.7.7 reads the upload body on the JSON API's shared threads, so 8 overlapping `POST /v2/dars` requests blocked every thread and all failed with `500 LEDGER_API_INTERNAL_ERROR: Timeout on waiting for new data` after about 5 s. `DarUploader` now sends one upload at a time to each JSON API address, shared by every `DarUploader` and fixture in the process. Canton 3.8.1, which this release ships, reads the upload body without that blocking call, so the rule protects fixtures pointed at a participant still on Canton 3.7.7. Uploads to different addresses still run in parallel, and a cancelled upload waiting for its turn lets the others go ahead. Nothing changes in the public API.

## [0.10.6-1] - 2026-12-10

### Changed

- The vendored Splice moves from 0.10.5 to 0.10.6. The Canton inside moves from 3.7.6 to 3.7.7. The Daml SDK (3.5.2), the Splice DARs and the default protocol version (37) do not change. Upstream's `cluster/compose/localnet` tree changes in one line: the `NGINX_VERSION` default in `compose/modules/localnet/compose.env` moves from `1.31.9-alpine-slim` to `1.31.10-alpine-slim`, pinned to upstream's digest, and the `nginx` and `nginx-keycloak` services follow it.
  - Upstream's note on the nginx bump reads "Bump nginx to 1.31.10 to consume recent security fixes in OpenSSL 3.5.10. If you pin `NGINX_VERSION` yourself, update it to 1.31.10 or later." Recreate the `nginx` containers (`canton-localnet down`, then `up`) to pick the image up.
  - Upstream describes Canton 3.7.7 as "a maintenance release that makes ML-DSA-65 signing generally available". The default allowed signing specs of a node (`<node>.crypto.signing.algorithms.allowed` and `<node>.crypto.signing.keys.allowed`) now include ML-DSA-65, and a new synchronizer created without explicit `required-signing-algorithm-specs` and `required-signing-key-specs` takes its required signing specs from these defaults. Upstream: "New synchronizers add ML-DSA-65 by default to the set of supported cryptographic schemes." The confs in this repository set no signing specs, so a LocalNet created on fresh volumes takes the new defaults.
  - The Ledger API accepts `SIGNING_ALGORITHM_SPEC_ML_DSA_65` for external parties and interactive submission, and party JWTs can be signed with `ML-DSA-65` or `ES256K` keys.
  - Upstream lists the Canton 3.7.7 breaking changes as: Ledger API no, Admin API and console no, protocol no, configuration yes (the signing-spec defaults above). Canton 3.7.7 supports protocol versions 36 and 37.

### Fixed

- `make up` and `make down` no longer print `The "TEST_MODE" variable is not set. Defaulting to a blank string.`: the `splice-onboarding` service defaults `TEST_MODE` to blank where it passes the variable through. A caller who sets `TEST_MODE` sees no change, and nothing in this repository reads it. The warning was reported in https://github.com/peacefulstudio/canton-dotnet-sdk/discussions/98#discussioncomment-19771728.

## [0.10.5-1] - 2026-12-05

### Changed

- The vendored Splice moves from 0.10.4 to 0.10.5. The Canton inside moves from 3.7.5 to 3.7.6, a patch release, and that is the whole of the upstream change. The Daml SDK (3.5.2), the Splice DARs and the default protocol version (37) do not change, and upstream's `cluster/compose/localnet` tree is byte-identical between the two tags, so upstream brings no compose, env or conf change: only the image tag (`SPLICE_VERSION`) moves.
  - Canton 3.7.6 fixes a critical bug in contract keys. Upstream describes it as a bug that can make an affected node unavailable, with no data loss or corruption possible, and as affecting any participant node that has a DAR uploaded containing templates with contract keys. A test suite that uploads a DAR with keyed templates to LocalNet is the case it protects; this repository's own stack uploads none.
  - Canton 3.7.6 improves reliability during logical synchronizer upgrades: a participant whose binary is upgraded during the topology freeze of an upgrade now vets its changed admin packages after the upgrade, where the vetting used to fail during the freeze and prevent the connection to the synchronizer.
  - Upstream documents no breaking change to the Ledger API, the Admin API and console, the protocol or the configuration in Canton 3.7.6, which supports protocol versions 36 and 37. Splice 0.10.5 adds no database migration, so a consumer needs no action beyond pulling the new images.

## [0.10.4-1] - 2026-12-02

### Changed

- The vendored Splice moves from 0.10.3 to 0.10.4. The Canton inside moves from 3.7.4 to 3.7.5, a patch release, and the `splice-app` image moves to base image 1.0.20 (from 1.0.19). The Daml SDK (3.5.2) and the Splice DARs do not change, and neither does the default protocol version (37), which no setting in upstream's `cluster/compose/localnet` tree moves. Upstream's `cluster/compose/localnet` tree is byte-identical between the two tags, so upstream brings no compose, env or conf change: only the image tag (`SPLICE_VERSION`) moves.
  - The Scan app moves its update history to tables partitioned by record time. On its first start, a database migration renames the existing update history tables to `*_legacy` without copying data and creates the new tables, Scan reads from both, and a Scan that has run this migration cannot go back to an earlier Splice version on the same volumes. A fresh LocalNet is unaffected.
  - Scan's internal `/v0/transfer-command-counter/{party}` and `/v0/transfer-command/status` endpoints and its deprecated `/v0/amulet-config-for-round` endpoint are removed, as are the validator's `/v0/scan-proxy/transfer-command-counter/{party}` and `/v0/scan-proxy/transfer-command/status`. A client that reads the open mining rounds uses the `transferConfigUsd` and `amuletPrice` fields of `/v0/open-and-issuing-mining-rounds` instead. Nothing in this repository calls any of them.
  - ACS snapshots are always stored in per-snapshot tables: the Scan setting `per-acs-snapshot-tables-enabled` is deprecated, `true` has no effect and `false` is rejected at startup. No conf in this repository sets it.

### Fixed

- `canton-localnet auth token` exits non-zero when writing the token to stdout fails, instead of exiting 0 with an empty or partial token.
- The `--config` help text says discovery of `canton-localnet.yaml` starts at `--repo-root` when it is given, as it has since 0.10.1-1, and at the working directory otherwise. No behaviour change.
- `UserRightsLease.DisposeAsync` throws `JsonLedgerApiException` when the revoke fails before the participant's response is read (a dropped connection, a response cut short, or an `HttpClient.Timeout`), with status `0` and the transport exception as its `InnerException`. It used to let the `HttpRequestException`, `IOException` or `TaskCanceledException` escape, so the documented `catch (JsonLedgerApiException) { await lease.DisposeAsync(); }` retry never ran, the right stayed granted on a shared user, and the transport error replaced the test body's own exception. The retry now re-issues the revoke and, if the first one had committed, confirms with the participant that the right is gone. The first attempt is still a single request. `RevokeRightsAsync` is unchanged.

## [0.10.3-1] - 2026-11-25

### Added

- `make lint` fails on a tracked line that opens with a git conflict marker (`make lint-conflict-markers`), then shellchecks `scripts/*.sh` and `.github/scripts/*.sh` (`make lint-shell`).
- `canton-localnet wait-ready --since <RFC 3339 time>` bounds the restart check to the boot being waited on. A node container whose last restart (`State.StartedAt`) is before that instant no longer fails `wait-ready`: it passes with a warning naming the restart and when it happened, and `docker events` is read from that instant. A restart at or after it still fails, as before, with `during boot` in the error. `up` bounds its own classification to the moment it started. `restartguard.Check` and `restartguard.Classify` take a `restartguard.Window` (`Since`, `Until`) instead of a single end time, and `restartguard.RestartedBeforeBoot` is a new classification.

### Changed

- The vendored Splice moves from 0.10.2 to 0.10.3. The Canton inside moves from 3.7.3 to 3.7.4, a patch release. The Daml SDK (3.5.2) and the Splice DARs do not change, and neither does the default protocol version (37), which no setting in upstream's `cluster/compose/localnet` tree moves.
  - The Postgres image moves from `18.6-trixie` to `18.7-trixie` and the nginx image of the `nginx` and `nginx-keycloak` services from `1.30.6-alpine-slim` to `1.31.9-alpine-slim`, each pinned to upstream's digest in `compose/modules/localnet/compose.env`. Postgres 18.7 is a minor release of the same major, so the data directory is read as is, and the Hetzner box's volume state key (`postgres=18`) does not change; recreate the `postgres` container (`canton-localnet down`, then `up`) to pick the image up.
  - The `canton`, `splice` and `console` containers (and `multi-sync-startup`) start their JVM with `-XX:-UseBASE64Intrinsics` added to `_JAVA_OPTIONS` in `compose/modules/localnet/resource-constraints.yaml`, as upstream does. Heap and memory limits are the 5-validator values and do not change.
  - The SV app config (`compose/modules/localnet/conf/splice/sv-validator-1/app.conf`) gains `onboarding-snapshots.directory = "/tmp/onboarding-snapshots"`, a setting Splice 0.10.3 requires of an SV app. A joining SV now downloads its sponsor's onboarding state to that directory as files instead of holding it in memory, which only matters when an SV joins an existing network, so nothing changes for the single-SV LocalNet. The SV app's `/v0/onboard/sv/party-migration/prepare`, `/v0/onboard/sv/sequencer/prepare` and `/v0/onboard/sv/download/{id}` endpoints are new.
  - Splice 0.10.3 adds optional ACS snapshot pruning to the Scan app (off by default), a `ledger_api_json` value for the `daml_value_encoding` parameter of Scan's update and event history endpoints (`compact_json` stays the default), and an optional `daml_value_encoding` field on the requests of `/v2/state/acs` and `/v2/holdings/state`. A client that reads the scan API is unaffected.
  - The upstream `TODO(DACH-NY/...)` comment above the `ledger-api` cache tuning of `conf/canton/app.conf` is gone upstream as well; this repository had already deleted it.
- `canton-localnet wait-ready` and `up` no longer advise `canton-localnet down --volumes` when a node container restarted, which wiped the ledger state. The error now points to `docker inspect` and `docker logs` for the container and to `canton-localnet down` followed by `canton-localnet up`, which recreates the containers, clears `RestartCount` and keeps the volumes. Without `--since`, `wait-ready` no longer claims the restart happened `during boot`: `RestartCount` counts every restart since the container was created, so the error says `since it was created`. A stack that has been up for days and restarted once still fails `wait-ready` without `--since`, as the standing ruling keeps every unexplained restart failing.
- The documented minimum Docker server is 28 (README, quickstart), up from 27: Docker 28.0.0 fixed ports published to `127.0.0.1` being reachable from other hosts on the same network segment, so on Docker 27 the Keycloak `admin`/`admin` login, the Postgres superuser and the participant admin API are open to that segment. `make up` now runs `compose/scripts/check-docker-version.sh` first, under `UP_TIMEOUT` when it is set, and `canton-localnet up` reads `docker version` before it starts compose: on a server below 28.0.0, or one whose version cannot be read or parsed, each prints a warning and still starts the stack. `make up STRICT=true` fails instead of warning.
- The Hetzner box's volume state key records the Postgres major only (`postgres=18`), taken from `POSTGRES_VERSION` up to its first `.`, `-` or `@`. A Postgres patch bump or digest refresh no longer wipes the box's ledger; a major bump still does. A key recorded before this change, with the full tag, is read by its major, so the first boot after it keeps the volumes.
- Provisioning on the Hetzner box runs `make up` with `UP_TIMEOUT=15m`, so a start that hangs is killed and provisioning fails instead of waiting forever, and the Docker apt key download retries 5 times.
- **BREAKING (artifact names):** the action's diagnostics artifacts are named `canton-localnet-diagnostics-<job>-<job-index>-<run-attempt>` and `canton-localnet-teardown-diagnostics-<job>-<job-index>-<run-attempt>`, where `<job-index>` is `strategy.job-index` (`0` outside a matrix) and `<run-attempt>` is `github.run_attempt`. The legs of a matrix job and the re-run of a job no longer collide on one name, which made every upload after the first fail with a 409. Anything that downloads an artifact by the old name `canton-localnet-diagnostics-<job>` or `canton-localnet-teardown-diagnostics-<job>` must append `-<job-index>-<run-attempt>` (for a job outside a matrix, `-0-<attempt>`), or download by the `canton-localnet-*diagnostics-*` pattern. The run summary names the new artifact.
- **BREAKING (Terraform version):** the `terraform/hetzner` and `terraform/github-oidc` modules require Terraform `>= 1.14`, up from `>= 1.11`, and `CONTRIBUTING.md` says so: `terraform test` on 1.11 to 1.13 exits 1 at cleanup of the `prevent_destroy` volume and primary IP, and CI runs 1.14.9. On Terraform 1.11 to 1.13, `terraform init` now refuses the modules, so upgrade Terraform to 1.14 or later.
- `LocalnetFixture` is described as an `IAsyncDisposable` test fixture, not an xUnit fixture, in its doc comment, the package description and `csharp/README.md`: its constructor is private, so create it per test with `await using var fixture = LocalnetFixture.FromEnvironment();` or wrap it in your own `IAsyncLifetime` class fixture. The `xunit` tag is dropped from the `Peaceful.Canton.Localnet.Testing` NuGet package tags. No behaviour change.

### Security

- `action/redact-secrets.sh`, which scrubs the action's diagnostics, `make logs-recent` and the host diagnostics, now also redacts the credential of any `Authorization` header (`Basic`, `Token`), a Bearer token in any letter case, PEM private key blocks on one line or across lines, the whole password of a `scheme://user:password@host` URI when the password contains `@`, assignments to `password`, `passwd`, `pwd`, `secret`, `token`, `credential`, `api_key`/`apiKey`/`api-key` and `private_key`/`private-key` in any letter case (the Npgsql `Password=` form included), the same names given as a `--flag value`, and the value of every environment variable whose name ends in `KEY` or contains `CREDENTIAL`.
- The action's `cli: release` binds the build provenance check to the release tag: `gh attestation verify` now also passes `--source-ref refs/tags/<tag>`, so an older attested binary uploaded under the new asset name with a matching `checksums.txt` is refused. `RELEASE.md`'s recovery recipe dispatches `release.yml` on the tag rather than on `dev`, as the auto-tag already does, so a recovered release still verifies.

### Fixed

- `SECURITY.md` names the supported line, the latest published `v<splice>-<N>` release only, and no longer points at a `prod` branch or an `unreleased` table: `dev` is the only branch.
- The C# vetting check behind `DarUploader` (`JsonLedgerAdminClient.IsPackageVettedAsync`) counts a package as vetted only while the clock is inside its validity window: at or after `validFromInclusive` and strictly before `validUntilExclusive`. A missing, `null` or empty bound is open on that side. A bound on a matching entry that is not an RFC 3339 timestamp throws `JsonLedgerApiException` naming the field. `JsonLedgerAdminClient` keeps its `(HttpClient, OAuth2TokenProvider, ILogger?)` constructor and gains a `(HttpClient, OAuth2TokenProvider, ILogger?, TimeProvider)` overload for driving the clock in tests; the default is `TimeProvider.System`.
- `canton-localnet up --timeout` no longer fails with `did not finish within …: %!w(<nil>)` when `docker compose up -d` succeeds just as the timeout expires. The timeout error is returned only when the bring-up itself failed.
- `canton-localnet env --pqs` quotes a PQS password that starts with a quote or has leading or trailing whitespace in `_PQS_CONNECTION_STRING`, as it already did for `;`, `=` and `"`. A Npgsql parser trimmed such a password or rejected the string, while `_PQS_URL` carried it intact.
- On Windows, `canton-localnet up` stops a cancelled or timed-out `docker compose` at once instead of 15 s later. It sent SIGTERM, which Go's `os.Process.Signal` does not support on Windows, so the stop failed and docker ran until the hard kill; it now kills the process there and still sends SIGTERM elsewhere.
- `canton-localnet wait-ready` runs its restart check under its own 60 s budget instead of the remainder of `--timeout`. When readiness arrived just before the timeout, the spent deadline killed the check's `docker ps` or `docker inspect` and wait-ready passed without checking restarts, or killed `docker events` and failed it as degraded. A docker call cut short by the check's budget is now an error naming the call (`restart guard: docker ps: context deadline exceeded`), in `wait-ready` and in `up`'s classification, which appends it to compose's error. A docker that is not installed or cannot list the project still passes the check. `restartguard.Classify` returns an error beside the finding.
- The action's `cli: release` reports a runner without the GitHub CLI as such (`cli: release needs the GitHub CLI (gh) on PATH ...`), before any download, instead of as a binary not built by the release workflow, and bounds `gh attestation verify` at 120 seconds, reporting a timeout as an attestation it could not verify. `docs/public/github-action.md` lists `gh` as a requirement of `cli: release`.
- `POSTGRES_HOST_PORT=5433 make up PQS=true` no longer fails with `invalid hostPort: 127.0.0.1`. The variable is now a bare host port: the `postgres` service publishes `${HOST_BIND_IP:-127.0.0.1}:<port>:5432`, so a set value no longer drops the container port. **Breaking for the old workaround:** `POSTGRES_HOST_PORT=5433:5432`, the only form that worked before, now fails in compose with `invalid IP address`, so change it to `POSTGRES_HOST_PORT=5433`, and set `HOST_BIND_IP` for a bind address. `canton-localnet env --pqs` accepts only that bare port too, and rejects any other shape with an error instead of reading a segment out of it.
- The .NET `DarUploader` throws `DarNotVettedException` with no conflicting package ids, as the Go `DarUploader` returns `*DarNotVettedError`, when a `400 KNOWN_PACKAGE_VERSION` body has a non-string `cause` or a root that is not a JSON object. It threw `InvalidOperationException` before.
- The Go `DarUploader.Upload` rejects a zero-length DAR file with the new `ErrEmptyDar`, wrapped with the path, before any request, as the .NET `DarUploader` throws `ArgumentException`. It posted the empty body and retried a `503` up to six times before.
- The .NET `PartyAllocator` skips a `partyDetails` entry with no `party` when it looks a party up by hint after an inconclusive attempt and a `400` "Party already exists", as the Go `PartyAllocator` does. It threw `NullReferenceException` before.
- The .NET `JsonLedgerAdminClient`, `PartyAllocator` and `UserBuilder.CreateAsync` throw `JsonLedgerApiException`, carrying the status, the raw body and the `JsonException` as `InnerException`, when a `2xx` response body is empty or not valid JSON. The `JsonException` escaped unwrapped before; the Go fixture already wrapped it.
- `DarUploader` and `PartyAllocator`, in Go and .NET, retry the `GET /v2/state/connected-synchronizers` discovery that precedes an upload or allocation, and `DarUploader` retries the vetting read-back after `KNOWN_PACKAGE_VERSION`, under the same retry policy as the upload: a `503`, a `504`, a `409 REQUEST_ALREADY_IN_FLIGHT` or a request timeout is retried with backoff. `PartyAllocator` also retries a discovery that lists no synchronizer at all, then fails as before when the `global` alias is still missing; a listing without `global` is not retried, and `DarUploader` still uploads once without `synchronizerId` when none is connected. Each of these reads failed on the first answer before. In .NET a read that times out on every attempt throws `TimeoutException`.
- The teardown composite's diagnostics upload no longer fails a job whose `down --volumes` succeeded when the upload itself fails, for example on a name clash.
- The action's per-slot `wait-ready` calls pass `--repo-root` and `--config`, as its other `wait-ready` calls already did, so a custom `config` resolves party hints from the selected config instead of the consumer's working directory.
- The .NET fixture bounds every response body it reads at 16 MiB, success bodies included, and throws when a body is larger, as the Go fixture returns `response exceeds 16777216 bytes`. Every request now sends with `HttpCompletionOption.ResponseHeadersRead`, so `HttpClient` no longer buffers the whole body (up to its 2 GB default) before the bound applies, whatever `HttpClient` a caller passes; the body read still finishes within `HttpClient.Timeout` or throws `TaskCanceledException`, which `PartyAllocator` retries as a timeout. A larger body throws `JsonLedgerApiException` (`OAuth2TokenException` from the token endpoint) whose message names the request, the status and the `16777216-byte bound`, with an empty `ResponseBody`; such a `503` is not retried. A non-success body was cut at 16 MiB and a success body was read whole before, so for example the user-rights read-back on a lease's dispose retry silently treated a truncated body as unreadable. `DarUploader` now also reads, within the bound, the body of a successful upload. The token endpoint's malformed success body throws `OAuth2TokenException` with the `JsonException` as `InnerException` instead of the bare `JsonException`.
- The Go `DarUploader` counts a package as vetted, after a `400 KNOWN_PACKAGE_VERSION`, only when the current time lies inside the entry's validity window: at or after `validFromInclusive` and strictly before `validUntilExclusive`, where a missing, `null` or empty bound is open. An expired or not yet started vetting no longer makes the upload succeed. A bound that is not an RFC 3339 timestamp, on an entry for the participant and package being checked, fails the upload with an error naming the field.
- `ValidatorFixture.CreateUser` in Go returns an error once the owning `Fixture` has been torn down. A view kept across `Teardown` created users that no later `Teardown` could delete; call `Fixture.Validator` after the next `Setup` for a fresh view. A failed `Teardown` leaves the views usable, as it leaves the fixture set up.
- The Go sample in the "Go fixture pattern" section of `docs/public/integration-testing.md` calls `Setup` before `Endpoints`, so it skips with nothing up instead of panicking with `fixture: Setup must be called before Endpoints`. A compiled test in `go/fixture` fails when the guide's sample and the compiled one differ.
- The Go samples in `docs/public/integration-testing.md`, `go/fixture/README.md` and the `Fixture` doc comment report a `Teardown` error with `t.Errorf` instead of dropping it, so a user left behind on the participant shows in the test output.
- The C# section of `docs/public/integration-testing.md` says `LocalnetFixture` is not an xUnit class fixture on its own and shows the `IAsyncLifetime` class fixture that wraps it, beside the per-test `await using` shape.

## [0.10.2-1] - 2026-11-17

### Changed

- The vendored Splice moves from 0.10.1 to 0.10.2. The Canton inside moves from 3.7.2 to 3.7.3, a patch release. The Daml SDK (3.5.2), the Splice DARs and the default protocol version (37) do not change.
  - Splice 0.10.2 carries the CIP-104 v1.1 (traffic-based app rewards, TBAR) amendment in the SV and Scan apps. Scan's `/v0/events` responses gain `asset_activity_records` and `submitting_app_provider` on each event, `OpenMiningRoundSummary` gains four optional fields (`optIssuancePerFeaturedAppRewardCoupon`, `optUnclaimedAppRewards`, `optIssuancePerFeaturedAssetRewardCoupon`, `optTotalFeaturedAssetRewardCoupons`), and `POST /v0/reward-coupons-v2-disclosures` returns the created event blobs of active `RewardCouponV2` contracts. A client that reads the scan API ignores the new fields or ingests them.
  - Splice 0.10.2 removes the remaining CometBFT support from the SV app: the `/v0/admin/domain/cometbft/*` endpoints, the `splice_sv_cometbft_*` metrics and the SV UI's CometBFT debug tab are gone, and so is the unused `comet-bft-config` block of the SV app config, which is the only change in upstream's `cluster/compose/localnet` tree. `compose/modules/localnet/conf/splice/sv-validator-1/app.conf` drops the same block. Nothing here set the `SPLICE_APP_SV_COMETBFT_*` variables it read, so no override needs a change.
  - The validator and scan databases gain two Flyway migrations (V082 and V083, which makes the ACS stores track a single synchronizer). They apply on start, and a stack started on 0.10.1 volumes came up ready with no container restart. On such a volume the scan app's reward computation logs an `ERROR` for each round opened before the upgrade (`its OpenMiningRound is not in the rewards reference store`), repeating roughly every 30 seconds while the stack runs. LocalNet works regardless; recreate the volumes to start without those lines. The Hetzner LocalNet VM still wipes its volumes on any `SPLICE_VERSION` change.

## [0.10.1-2] - 2026-11-14

### Changed

- `canton-localnet wait-ready` and the GitHub Action's boot accept a `splice` restart that heals itself, with a warning. On a starved host, splice's first `IdentityInitializationService/GetId` call to `canton` can pass its 60 s deadline, splice logs `Initialization failed, so exiting`, exits, and `restart: always` brings it back. The restart guard now fails the boot only when the restart is not that one: it passes, printing `warning: ...` (a `::warning::` annotation when `GITHUB_ACTIONS=true`), when `splice` is the only restarted node container, `docker events` records no OOM kill for it, the log splits at the JVM start banner (`Starting '/app/splice-node/bin/splice-node'`) into one run per start, and every run that ended in a restart contains `Initialization failed, so exiting` while no run contains `java.lang.OutOfMemoryError` (one JVM crash logs the line once per validator backend, so the lines are not counted), and the stack is ready. Any other restart still fails, and the error now carries the reason: the exit code of the last `die` event (`RestartCount`, exit code and OOM flag reset on restart, so `docker inspect` cannot supply them), whether an `oom` event was recorded, and the last `Caused by` line of the container's full log. Docker replays only its last ~256 events, so a restart with no `die` event left reports `OOM kill and exit code not recorded (Docker event buffer expired)` rather than claiming no OOM kill; `toleratesUnrecordedOOM` in `restartguard` decides whether such a splice restart still counts as self-healed (it does today). When `docker events` is unavailable the exit code and OOM kill are reported as unknown. `restartguard.Check` gains a boot-end time parameter and returns a warning beside the error, and `restartguard.Classify` returns the classification (`NoRestart`, `SelfHealedSpliceInit`, `Degraded`) with the reason.
- `LOCALNET_WARM_UP_TIMEOUT` in `integration-tests.yaml` goes from 10m to 15m, so the warm `up` can absorb a splice initialization failure and the compose re-run below, and the job's `timeout-minutes` from 55 to 65 so the worst case of the bring-up step (38 minutes) followed by the warm-restart cycle still fits. `scripts/localnet-lane-diagnostics.test.sh` pins both.

- The .NET fixture package now depends on `Microsoft.Extensions.Logging` directly, and its `Microsoft.Extensions.DependencyInjection`, `Microsoft.Extensions.Logging` and `Microsoft.Extensions.Logging.Abstractions` references move to 10.0.15 on net10.0, the version of its `Microsoft.Extensions.Http` reference, so the net10.0 asset ships one consistent 10.0.x set. A consumer that pins these packages at 10.0.x restores without a downgrade error.
- `Peaceful.Canton.Localnet.Testing` ships `lib/net10.0` and `lib/net11.0`. A `net10.0` project still restores and builds with the .NET 10 SDK alone and a `net11.0` project resolves the new asset, with the `Microsoft.Extensions.*` dependencies on the 10.0.x line for `net10.0` and the 11.0.x line for `net11.0`. Both targets compile with C# 14. The repository builds on the .NET 11 SDK (`csharp/global.json` pins `11.0.100`) and `csharp/README.md` gains a "Supported .NET versions" section.
- The `alpine` image of the Splice onboarding container moves to a newer digest of its `3.24` tag.

### Fixed

- `canton-localnet up` no longer fails, or hangs until `--timeout`, when compose abandons the boot over a splice restart. Docker marks a container `unhealthy` from its exit until its restart, so compose's 500 ms `service_healthy` poll could catch that gap and print `dependency failed to start: container splice is unhealthy`; Compose 5.1.3 (the ubuntu-26.04 image) then did not exit. `up` now watches compose's stderr for that error, stops compose (SIGTERM, then SIGKILL after 15 s, since a plugin child can hold the output pipes open) and classifies the restart as above. For a self-healed `splice` initialization restart it warns and runs `docker compose up -d` once more within the remaining `--timeout`, which brings up the services compose abandoned. Any other restart fails with the finding in front of compose's error, and a compose that exits non-zero with no restart returns its own error. The docker calls that classify run on a fresh 60 s context, so an expired `--timeout` still gets its explanation.

## [0.10.1-1] - 2026-11-10

### Added

- `canton-localnet env --pqs` and the GitHub Action's `pqs: true` also export `CANTON_LOCALNET_<SLOT>_PQS_URL`, the slot's PQS Postgres connection as a libpq URI (`postgresql://user:password@host:port/database`, user and password percent-encoded). Non-.NET clients (`psql`, the Rust SDK) can use it where they cannot parse the Npgsql keyword-form `_PQS_CONNECTION_STRING`. The action masks it like the password and the connection string, and the `--summary-file` run report omits it. The action's `redact-secrets.sh` log filter now also redacts the password of a `scheme://user:password@host` URI and a camelCase `"clientSecret"` JSON value.

- Both fixtures resolve the slot's gRPC Ledger API address. The .NET `LocalnetEndpoints` gains `GrpcLedgerApi` (a `Uri`, inserted after `JsonLedgerApi` in the positional constructor), and the Go `Endpoints` gains `GRPCLedgerAPIURL`. It defaults to `http://localhost:` plus the slot's port prefix and `901` (`11901` for a-validator-1), and `CANTON_LOCALNET_<SLOT>_GRPC_URL`, the variable `canton-localnet env` already exports, overrides it per slot. The Go fixture also composes it from `CANTON_LOCALNET_HOST` and `CANTON_LOCALNET_<SLOT>_GRPC_PORT`, as it does for the JSON Ledger API. A consumer that selects `CANTON_LOCALNET_PROFILE=c-validator-1` now gets slot c's gRPC port without a separate variable. The shared case table `testdata/endpoint-discovery/cases.json` pins the new address in both languages.

- `make up UP_TIMEOUT=<duration>` bounds `docker compose up -d` with `timeout`, and sends SIGKILL `UP_KILL_AFTER` (default `30s`) later if compose ignores the SIGTERM. Without `UP_TIMEOUT`, `make up` runs as before. The `integration-tests` make lane uses it in place of `timeout 15m make up`, which only sent SIGTERM: a compose that never exited held `make up` past the 15 minutes, so the retry never ran.

### Removed

- `DarUploader.UploadAndVerifyAsync(string, string, CancellationToken)` and `UploadAndVerifyAsync(byte[], string, string, CancellationToken)`, `LocalnetFixture.UploadAndVerifyDarAsync` and `ValidatorFixture.UploadAndVerifyDarAsync` from the .NET fixture, and `JsonLedgerAdminClient.PackageExistsAsync`. `UploadAsync` now does the verification they offered, so a caller that passed an expected main package id calls `UploadAsync` and drops it.
- The `displayName` parameter of party allocation. Canton's JSON API `AllocatePartyRequest` has no `displayName` field, so the participant ignored what the fixtures sent. In the .NET fixture, `PartyAllocator.AllocateAsync(string, string?, CancellationToken)` becomes `AllocateAsync(string, CancellationToken)`, `AllocateOnSynchronizerAsync(string, string?, string, CancellationToken)` becomes `AllocateOnSynchronizerAsync(string, string, CancellationToken)`, `AllocateWithHintAsync(string, string, CancellationToken)` becomes `AllocateWithHintAsync(string, CancellationToken)`, and `AllocateWithHintOnSynchronizerAsync(string, string, string?, CancellationToken)` becomes `AllocateWithHintOnSynchronizerAsync(string, string?, CancellationToken)`. `LocalnetFixture` and `ValidatorFixture` drop it from `AllocatePartyAsync(string, string?, CancellationToken)` (now `AllocatePartyAsync(string, CancellationToken)`) and `AllocatePartyOnSynchronizerAsync(string, string?, string, CancellationToken)` (now `AllocatePartyOnSynchronizerAsync(string, string, CancellationToken)`). The empty display name is no longer rejected and the hint is no longer its default. In the Go fixture, `PartyAllocator.Allocate(ctx, prefix, displayName)`, `Fixture.AllocateParty(ctx, prefix, displayName)` and `ValidatorFixture.AllocateParty(ctx, prefix, displayName)` become `Allocate(ctx, prefix)` and `AllocateParty(ctx, prefix)`. Callers that passed a display name drop the argument.
- The `repo_token` variable of the Hetzner module, and the token and `Authorization` header path in its cloud-init. The shared box now clones and fetches the public `peacefulstudio/canton-localnet` without a credential, re-points the on-volume checkout's `origin` at `repo_url` on every provision, and fetches tags so a release tag checks out. The module has no consumer outside this repository.

### Changed

- The vendored Splice moves from 0.10.0 to 0.10.1. The Canton inside moves from 3.7.1 to 3.7.2, a patch release, and the Splice images move to base image 1.0.19. Splice 0.10.1 also fixes the validator's `synchronizer-topology.num-parties` metric, which now counts parties hosted on no participant, and lets wallet sweeps use token standard transfers (`use-token-standard-transfer = true`). Upstream's `cluster/compose/localnet` tree is byte-identical between the two tags, so upstream brings no compose, env or conf change: only the image tag (`SPLICE_VERSION`) moves. The Daml SDK (3.5.2), the Splice DARs and the default protocol version (37) do not change, so the bump does not require recreating volumes. The Hetzner LocalNet VM still wipes its volumes on any `SPLICE_VERSION` change.
- The root `README.md` is now a short landing page: pitch, Quick Start, a "Use it in GitHub Actions" section and a table of topic pages. The long sections moved verbatim to `docs/public/`: `quickstart.md` (ports, optional layers, remote tunnel, multi-synchronizer profile), `scripting.md`, `funding-amulet.md`, `pruning-rights.md` and `onboarding-clients.md`; the README's configuration section was already covered by `canton-localnet-yaml-schema.md`. `docs/public/github-action.md` opens with a quickstart, what the action runs, runner requirements and the exported variable contract. The README and quickstart snippets pin the action by its release tag (`@v<version>`), so they are right as soon as a release publishes; a "Pinning" section shows how to pin the tag's commit SHA instead, for supply-chain hardening.
- The README and `SECURITY.md` say that the demo credentials are public (the Keycloak `admin` / `admin`, the Postgres superuser, the OAuth2 client secrets), the `HOST_BIND_IP=0.0.0.0` suggestion in the README and `compose/.env.defaults` says to publish only behind a firewall, and the `csharp/README.md` table now states that the .NET fixture falls back to the public demo client id and secret for a/b/c/d, as `EndpointDiscovery` does. `RELEASE.md`, `terraform/github-oidc/README.md`, the restart-survival step name in `integration-tests.yaml` and the vendored `app.conf` no longer point at private repositories, workflows or issues.
- Every image the stack runs is now pinned by tag and digest, except the Splice images, which stay on `IMAGE_TAG`. `sgaunet/jwt-cli` in the onboarding and console images moves from `latest` to `1.2.2`, `swaggerapi/swagger-ui` from no tag to `v5.34.1`, and `alpine`, `busybox`, Keycloak, PQS (`scribe`) and the eight observability images gain the `@sha256:` index digest of the tag they already used. The Keycloak, `SCRIBE_VERSION` and observability version defaults in `compose.env` now read `<version>@sha256:<digest>`; an override must be a tag or `<tag>@sha256:<digest>` of the same image repository.
- `DarUploader` in both fixtures posts to `/v2/dars` instead of the deprecated `/v2/packages`. A `KNOWN_PACKAGE_VERSION` answer is success only when the DAR's main package, read from its manifest, is vetted on that synchronizer, checked with `POST /v2/package-vetting/list` for this participant. Otherwise the upload throws `DarNotVettedException` (.NET) or returns `*DarNotVettedError` (Go), naming the main package id and the ids Canton's error names. The .NET `DarUploader` constructor takes an optional `JsonLedgerAdminClient`.
- The Go fixture's `PartyAllocator` gains `AllocateOnSynchronizer(ctx, prefix, synchronizerID)`, and `JsonLedgerAdminClient` gains `GetGlobalSynchronizerId(ctx)` and the `GlobalSynchronizerAlias` constant. Party allocation retries with a bounded policy of 6 attempts, a 1s base delay and a 16s cap.
- The Hetzner module's `repo_ref` has no default and must be set. The scheduled workflow resolves the newest published `peacefulstudio/canton-localnet` release and passes it, fails the run when none resolves instead of falling back to `dev`, and takes an optional `repo_ref` dispatch input to pin or roll back. The shared box therefore runs published releases, no longer internal `dev` before promote.
- The action's `cli: release` mode now verifies the downloaded binary's build provenance with `gh attestation verify`, pinned to the `release.yml` workflow of `peacefulstudio/canton-localnet`, in addition to the `checksums.txt` check, and bounds each download to 120 seconds. The release workflow attests every CLI binary it uploads, so the mode works from the first release cut after this change; a release without an attestation fails closed. The action's CLI resolve step now receives `github.token` as `GH_TOKEN` for the check.
- `make up PQS=true` starts PQS on slots `a`, `b` and `c`, the same slots `canton-localnet up --pqs` starts, and skips a slot whose `<SLOT>_VALIDATOR_1_PROFILE` is `off`. It used to start slot `a` alone, so a stack booted through Make and one booted through the CLI ran different pipelines. `PQS_SLOTS=a` restores slot `a` alone, and `PQS_SLOTS` still selects exactly the slots it lists.
- `make wait-ready`, and `compose/scripts/wait-ready.sh`, poll the JSON Ledger API of every enabled slot (sv, then a, b, c and d unless `<SLOT>_VALIDATOR_1_PROFILE` is `off`), as the boot action does, instead of slot a's port alone. A slot that never answers fails the run and is named. `READY_URL` still probes that one URL. It does not wait for a PQS watermark; `canton-localnet wait-ready --pqs` does.
- The Hetzner box formats its persistent volume only when `blkid -p` reports no `TYPE` and the first MiB is all zero, through the new `scripts/format-blank-volume.sh`. Before, any `blkid` failure, such as a transient probe error on a reattached ledger volume, ran `mkfs.ext4 -F` on it. Now every other outcome aborts provisioning without formatting.
- The Hetzner box applies the pending OS updates and enables `unattended-upgrades` on first boot. It installs Docker once, from Docker's apt repository, after checking the signing key's fingerprint against Docker's published one, at the versions in the new `docker_versions` variable, and holds those packages. The install line used to appear twice, unpinned and unverified. Cloud-init also writes an sshd drop-in that keeps login key-only for root, caps authentication attempts and disables X11 forwarding; SSH stays open to the same developers and networks as before.
- Provisioning on the Hetzner box runs `make wait-ready` after LocalNet comes up and marks the box provisioned only once every enabled slot answers.
- The `github_repo` variable of `terraform/github-oidc` has no default and must be `owner/repo`. It used to default to the public twin, so an apply with defaults re-pointed the IAM trust policy at a repository whose workflows do not run the scheduled lane and locked that lane out of its Terraform state. Pass the repository that runs `hetzner-localnet-schedule` on every apply.
- The Go fixture module no longer requires `github.com/lib/pq`: its `go.mod` has no dependencies, so a consumer's module graph stops inheriting a Postgres driver. The PQS reader-role integration test moved to the nested module `tests/pqs-reader-role`, which `compose-integration` runs with `go test -tags integration` in its own step and Dependabot tracks as its own directory.
- The LocalNet Grafana gives anonymous visitors the `Viewer` role instead of `Admin`, so a browser that reaches the published Grafana port can no longer edit dashboards, data sources or users. Viewers keep Explore (`viewers_can_edit = true`), which grants no dashboard, data source or user write.
- `compose/scripts/vendor.sh` validates every `links.csv` row before it clones or removes anything. It refuses a commit that is not a full 40-character lowercase hex SHA, a source or destination path that is empty, absolute or has a `.` or `..` segment, and a `compose/splice.sha` that differs from the commit of the Splice row. `vendor.sh --check` runs only that validation.

### Fixed

- When the boot action fails, its step log now names every container that was unhealthy, still `health: starting`, restarting or exited non-zero, and prints the last 50 log lines of each (at most ten containers, redacted with `action/redact-secrets.sh`). A Splice node stuck in initialization on a starved runner used to surface only as the `up` or `wait-ready` timeout, and the node's name was in the diagnostics artifact alone. The action's inputs and outputs are unchanged.
- A validator whose `<SLOT>_VALIDATOR_1_PROFILE` is `off` no longer publishes host ports. Its participant ledger, admin and JSON Ledger API ports, its Splice validator admin port and its web UI port used to stay bound with nothing behind them, so a request to `13975` with slot c off got no HTTP response. Each slot's host ports now live in `compose/modules/localnet/ports-<slot>-validator-1.yaml`, and `make up` and `canton-localnet up` load that file only for an enabled slot. With every slot on, the stack publishes the same ports as before. A consumer that runs `docker compose` on `compose/modules/localnet/compose.yaml` itself, without the Makefile or the CLI, adds `-f` for the port file of each slot it runs to keep those host ports.
- `canton-localnet env`, `auth` and `info` follow the `PARTICIPANT_JSON_API_PORT_SUFFIX`, `PARTICIPANT_LEDGER_API_PORT_SUFFIX`, `PARTICIPANT_ADMIN_API_PORT_SUFFIX` and `VALIDATOR_ADMIN_API_PORT_SUFFIX` overrides, the way compose does: a set environment variable wins, then the `compose/modules/localnet/env/common.env` default, then the built-in `975`, `901`, `902` and `903`. They used to advertise the default ports, so on a stack started with an overridden suffix `env` exported a `_JSON_PORT`, `_GRPC_PORT` and URLs nothing listened on, and `--jwt` failed its participant lookup. `CANTON_LOCALNET_<SLOT>_JSON_PORT` and `_JSON_API_URL` still take precedence.
- The `canton-localnet wait-ready` timeout message keeps the last real error. When the final probe was cut by the overall deadline, its "context deadline exceeded" used to replace the connection error the earlier probes had seen, so the message named the deadline instead of the cause. The earlier error is now kept, and the deadline error is reported only when no probe observed anything else.
- The `canton-localnet wait-ready` PQS watermark timeout message keeps the last real probe problem the same way. A probe cut by the overall deadline no longer replaces `function latest_offset() does not exist` or `latest_offset() is NULL` with "context deadline exceeded" in the `(last: ...)` part of the message.
- Uploading a DAR whose name and version Canton already vetted under a different package id used to report success (`AlreadyKnown` in .NET, `nil` in Go) while the new package stayed unvetted, so tests ran against the stale package. It now fails at the upload.
- The Go fixture's `DarUploader` uploads on a multi-synchronizer stack. It used to omit `synchronizerId`, which the participant rejects when it is connected to more than one synchronizer. It now uploads once per connected synchronizer, as the .NET fixture does, and retries a transient `503`.
- The .NET and Go fixtures delete the ledger users they created. `LocalnetFixture`, `ValidatorFixture` and the Go `Fixture` and `ValidatorFixture` record every user created through `CreateUserAsync` / `CreateUser` and delete them on `DisposeAsync` / `Teardown`, after the rights leases, with one `DELETE /v2/users/{id}` each and no `GET`. Before, each run left its users behind on any participant that outlived it. The first attempt fails on any non-success response; a retry of a failed dispose or `Teardown` treats the participant's `404` `USER_NOT_FOUND` as success. `UserBuilder.CreateAsync` and `UserBuilder.Create` called directly stay non-owning. A `DisposeAsync` or `Teardown` that now fails because a delete failed leaves the fixture usable, so calling it again retries the users still outstanding.
- `canton-localnet wait-ready`, and with it the boot action, now fails once the stack is ready when a node container restarted during boot, naming the container and its restart count. `restart: always` on `canton` and `splice` used to bring a crashed node back silently, so the boot reported success on a degraded stack. A node container is any container of the `localnet` compose project (or of `COMPOSE_PROJECT_NAME`) whose restart policy is `always` or `unless-stopped`; containers with no restart policy and the bounded `on-failure` PQS pipelines are ignored. Without a reachable local Docker daemon, `wait-ready` behaves as before. The boot action's failure diagnostics and `host-diagnostics.sh capture` now record each container's `RestartCount` next to its state, exit code and OOM-kill flag in `container-health.txt`.
- The Go fixture's `PartyAllocator` allocates on a multi-synchronizer stack. It used to omit `synchronizerId`, which the participant rejects when it is connected to more than one synchronizer. It now resolves the connected synchronizer with alias `global` and always sends its id, as the .NET fixture does. It also retries a transient `503` or `504`, a `409` `REQUEST_ALREADY_IN_FLIGHT` and a request timeout with bounded exponential backoff, and when an earlier attempt did not complete, treats a `400` "Party already exists" as success by looking the party up by its hint.
- `canton-localnet up` and `down` look for `canton-localnet.yaml` from `--repo-root` when it is given, instead of from the working directory, so `--repo-root` no longer falls back to the obs-on and PQS-on defaults when the working directory is elsewhere. `auth`, `info`, `env`, `rights` and `wait-ready` resolve the file the same way. `--obs` and `--pqs` now also take `=false`, which switches the module off over a `canton-localnet.yaml` that enables it; before they could only force it on.
- `canton-localnet wait-ready --synchronizers` mints a fresh token on every poll. It used to mint one token before the loop, so a wait that outlived the token's 300 s lifetime saw only `401`. A failure to mint the first token still ends the wait at once; a later one is logged and retried.
- The boot action's `multi-sync: true` wait checks the connected synchronizers of `a-validator-1`, `b-validator-1` and `d-validator-1`, the three participants the `app-synchronizer` console script joins, each against its own readiness port. It used to check only `a-validator-1`.
- The `canton-localnet rights` error for an unresolved validator user id names `CANTON_LOCALNET_<SLOT>_VALIDATOR_USER_ID`, the variable the resolver reads first, instead of the `_USER_ID` fallback. The integration-testing guide no longer calls it C#-only: the CLI reads it too, and `_USER_ID` is documented as its fallback.
- `canton-localnet tunnel` rejects a `--host` or `--user` that starts with `-` and passes `--` before the ssh destination, so neither can be read as an ssh option such as `-oProxyCommand=...`.
- The diagnostics artifacts redact secrets from the container logs they upload. `make logs-recent` and the log dumps in the boot action's failure diagnostics, `host-diagnostics.sh capture` and the teardown diagnostics pass through `action/redact-secrets.sh`, which replaces Bearer tokens, JWTs, `secret`/`password`/`token` assignments, and the value of every environment variable whose name ends in `SECRET`, `PASSWORD`, `PASSWD` or `TOKEN` with `***`.
- The .NET `DarUploader` retries the transient statuses `PartyAllocator` and the Go fixture already retry: a `503` or `504` and a `409` `REQUEST_ALREADY_IN_FLIGHT`, where it retried only a `503`. The Go `DarUploader` retries the same set. Each language now has one transient-status predicate, shared by the uploader and the party allocator.
- The .NET `PartyAllocator` and `DarUploader` acquire the bearer token on every attempt, as the Go fixture does, so a retry after the token expired mid-backoff no longer sends the expired one. The party lookup after an inconclusive attempt also uses a fresh token.
- The .NET `OAuth2TokenProvider` rejects a token response whose `expires_in` is missing, zero or negative with an `OAuth2TokenException`, as the Go `OAuth2TokenProvider` already did. It used to cache such a token for five minutes.
- The .NET fixture reads a non-success response body with a 16 MiB cap and puts at most 512 characters of it, then `...[truncated]`, into an exception message; `ResponseBody` keeps the capped body. The Go `OAuth2TokenProvider` bounds the `error` and `error_description` it quotes the same way, and the `canton-localnet` token path now names the token endpoint's response body, bounded to 512 bytes, in its error.
- The Go `DarUploader`, `PartyAllocator`, `UserBuilder`, `JsonLedgerAdminClient` and `OAuth2TokenProvider` default to an HTTP client with a 30 second timeout instead of `http.DefaultClient`, which has none. A client passed with the existing options is used as given.
- The Go `Fixture` is safe to use from several goroutines. `Setup`, `Teardown`, the accessors (`Endpoints`, `Tokens`, `Admin`, `DarUploader`, `PartyAllocator`, `UserBuilder`) and `Validator` shared the `ready` flag and the client fields without a lock, so a parallel test that called `Setup` or read an accessor while another goroutine set up or tore down the fixture raced under `go test -race`.
- The .NET `LocalnetFixture` and `ValidatorFixture` `GetConnectedSynchronizersAsync` and `GetAppSynchronizerIdAsync`, and `JsonLedgerAdminClient.GetAppSynchronizerIdAsync`, take an optional nullable `party`, as `JsonLedgerAdminClient.GetConnectedSynchronizersAsync` already did. They used to require a non-null `party`, so the participant-wide list the admin client offers was unreachable through the fixture pass-throughs.
- The onboarding and Keycloak console bootstrap scripts no longer hang on an unresponsive endpoint, leak a secret through its characters, or carry on after a failed token request. Every curl has a `--max-time` (30 seconds, 300 for a DAR upload; `CURL_MAX_TIME_SECONDS` and `CURL_UPLOAD_MAX_TIME_SECONDS` override them). Client secrets and passwords go through `--data-urlencode`, so a secret holding `&`, `=` or a space reaches Keycloak intact. Token and party lookups are assigned and exported on separate lines, so a failed request stops the script instead of exporting an empty value.
- The Postgres entrypoint creates the PQS reader role with `psql` variables (`:'password'`, `:"role"`) instead of interpolating the role name and password into SQL text, so a password holding a quote no longer breaks or alters the statement.

## [0.10.0-1] - 2026-11-03

The vendored Splice moves to 0.10.0 and the Canton inside to 3.7.1.

### Added

- Each release now carries a curated body. The release PR writes `release-notes/v<version>.md`, and the release workflow publishes that file as the GitHub release body instead of the `CHANGELOG.md` section, which stays the exhaustive log. `RELEASE.md` gives the structure, and `release-notes/v0.9.4-1.md` holds the published 0.9.4-1 body as the first example. A version without a non-empty notes file is refused by `resolve-release.sh`, by the finalize step and by the promote tag check, and the manual recovery command reads the file with `--notes-file release-notes/v<version>.md`.
- `canton-localnet tunnel --host <host>` opens the `ssh -L` forward to a remote LocalNet as a top-level command: the same eight ports (`10975`, `11975`, `12975`, `13975`, `14975`, `11901`, `7575`, `8082`), `--user` defaulting to `root`, and no repository checkout or terraform needed. It replaces `canton-localnet vm tunnel`.
- `canton-localnet wait-ready` stops early when the `splice` container is crash-looping on a known fatal startup line, instead of running to its timeout. While waiting, it watches the container's `RestartCount`; once it is above 0 it scans the container's logs, starting with `does not match configured hint` (a postgres volume bootstrapped with a different party hint than the configured one). The error names the recorded and configured hints when the log line carries them, the slot whose configured party hint the log line reports (left out when no slot uses that hint), and the remediation (`./canton-localnet down --volumes` or `make clean`). Without a reachable local docker `splice` container (for example against a VM through a tunnel), `wait-ready` behaves as before.

### Changed

- The `canton` and `splice` container health checks now also probe `c-validator-1` when the slot is on: the participant's `/health/ready` on port `13900` and the validator app's `/api/validator/readyz` on port `13903`. Both probed only B, A, SV and D, so a dead `c-validator-1` participant or validator app never made its container unhealthy.
- The vendored Splice moves from 0.9.4 to 0.10.0. The Canton inside moves from 3.6.4 to 3.7.1, and PQS (scribe) from 3.6.0 to 3.7.0, the first scribe built for Canton 3.7. Upstream's `cluster/compose/localnet` tree changes in five ways, all merged into the five-slot topology. Splice 0.10.0 reads a validator's participant admin endpoint from `participant-client.admin-api.client-config` instead of `participant-client.admin-api`, and requires an explicit `participant-client.admin-api.auth-config`, which every slot sets to `type = "none"`, in the vendored confs and in the Keycloak overlay. The Canton health check probes each participant's HTTP `/health/ready` endpoint with `wget` instead of its gRPC health port with `grpc-health-probe`. Postgres moves from the floating `postgres:18` tag to `18.6-trixie`, pinned by digest. nginx moves from `nginx:1.30.0` to `nginx/nginx-unprivileged:1.30.6-alpine-slim`, pinned by digest and running as a non-root user, and the Keycloak proxy `nginx-keycloak` moves with it because it shares `NGINX_VERSION`. Upstream now binds published ports to `HOST_BIND_IP`, which this repo already did. Ports, slots, env-var names and auth are unchanged. An `NGINX_VERSION` override must now name a tag of `nginx/nginx-unprivileged`. The Splice DARs move one patch version each (for example `splice-amulet` 0.1.24 to 0.1.25, `splice-wallet` 0.1.25 to 0.1.26); the token-standard API packages do not change. The default protocol version moves from 36 to 37, so an existing stack must recreate its volumes (`canton-localnet down --volumes`, see `docs/public/MIGRATION.md`). The Hetzner LocalNet VM wipes its volumes on the `SPLICE_VERSION` change as before.
- `CANTON_PROTOCOL_VERSION` now sets the found-dso `initial-protocol-version` in the `sv-validator-1` conf. Splice 0.10.0 dropped `protocol-version` from `local-synchronizer-nodes.current`, and its config reader ignores unknown keys, so the variable silently had no effect on a fresh stack. It still applies to fresh volumes only.
- `--host` is now required by the tunnel command and the remote user defaults to `root` (it was `ubuntu`). The host is no longer read from `terraform output`, so the old `--host`-less form is gone.
- The Go fixture (`go/fixture`) discovers endpoints the way the C# fixture does (ADR-0003). `EndpointDiscovery.For` reads the per-slot `CANTON_LOCALNET_<SLOT>_JSON_API_URL`, `_TOKEN_URL`, `_AUDIENCE` and `_SCOPE` first. It then falls back to the existing `CANTON_LOCALNET_HOST` plus `_JSON_PORT` and `CANTON_LOCALNET_KEYCLOAK_HOST` plus `_KEYCLOAK_PORT` composition and the global `CANTON_LOCALNET_AUDIENCE` and `_SCOPE`, then to the defaults. Two defaults change: the Keycloak host is `localhost` instead of `keycloak.localhost`, and the scope is `openid` instead of empty. `For(RoleSvValidator1)` now has no defaults and returns an error naming `CANTON_LOCALNET_SV_VALIDATOR_1_TOKEN_URL`, `_CLIENT_ID` and `_CLIENT_SECRET` unless all three are set; it used to build a `sv-validator-1` realm URL that the stack does not ship, and to default the client id to `sv-validator`. Set `CANTON_LOCALNET_KEYCLOAK_HOST=keycloak.localhost` to keep the old Keycloak host.

### Removed

- `canton-localnet vm provision` and `canton-localnet vm destroy`, and with them the `vm` command group: `canton-localnet vm ...` now fails as an unknown command. Use `canton-localnet tunnel` for the tunnel; the Hetzner VM is brought up and down with `make hetzner-up` and `make hetzner-down` or the scheduled workflow.
- The AWS terraform stack at the root of `terraform/` (the EC2 spot instance, its IAM policy and user-data). `terraform/hetzner` and `terraform/github-oidc` remain.

## [0.9.4-1] - 2026-10-28

The vendored Splice moves to 0.9.4 and the Canton inside to 3.6.4.

### Added

- Slot `b` is a supported PQS slot. With PQS on (`canton-localnet up --pqs`, `modules.pqs`, or the Action's `pqs: true`) and `b-validator-1` enabled, its Scribe starts alongside those of `a` and `c`. `env --pqs` exports `b`'s `_PQS_*` variables, which now point at a running pipeline. `wait-ready --pqs --slot b` waits on its watermark, and so does the Action.

### Changed

- The vendored Splice moves from 0.9.3 to 0.9.4. The Canton inside moves from 3.6.3 to 3.6.4, a security maintenance release that updates the Canton docker base image with the refreshed CA certificate bundle. Upstream's `cluster/compose/localnet` tree is byte-identical between the two tags, so upstream brings no compose, env or conf change: only the image tag (`SPLICE_VERSION`) moves. The default protocol version stays at 36, so the bump does not require recreating volumes. The Hetzner LocalNet VM still wipes its volumes on any `SPLICE_VERSION` change.
- A slot's PQS database is created only when that slot's PQS is on. Connecting to an off slot now fails with `database "pqs-<slot>" does not exist` instead of reaching an empty database that answers SQLSTATE 42883. Volumes from an earlier release keep their databases until `canton-localnet down --volumes`.
- `DarUploader` and `PartyAllocator` take an optional trailing `JsonLedgerAdminClient? adminClient` constructor parameter, and `LocalnetFixture` passes them the admin client it registers. Synchronizer discovery during an upload or a party allocation now logs through the fixture's logger factory; both classes used to build a private admin client with no logger, so it logged to nothing. Existing call sites compile unchanged and keep the private client when they pass none; the added parameter changes the constructor signature for binary consumers, so recompile against this version.
- `Peaceful.Canton.Localnet.Testing` no longer lists `Microsoft.Extensions.Options` as a direct dependency: no code in the package used it. Consumers still receive it transitively through `Microsoft.Extensions.Http`, so nothing changes for a restore.
- The integration-testing guide states that `canton-localnet env` assumes the default OAuth2 stack: against a stack started with `AUTH_MODE=secret` it still exports the OAuth2 token URL, client id and client secret, none of which authenticate there. Use `env` only with the default `AUTH_MODE=oauth2`.

### Fixed

- `PartyAllocator` (.NET fixture) retries a transient `503` or `504`, a `409` `REQUEST_ALREADY_IN_FLIGHT` (the participant is still allocating the same party after the JSON API timed out), or a request timeout, from `POST /v2/parties` with the exponential backoff `DarUploader` uses (6 attempts, 1s base, 16s cap), instead of failing on the first one. A participant that times out under host load may still create the party, so when a retry is answered `Party already exists` the allocator looks the party up by its hint (`GET /v2/parties?filter-party=<hint>::`) and returns the existing party id. The first attempt keeps the old behaviour: an already-existing party is still an error. The constructor takes an optional trailing `DarUploaderRetryOptions? retryOptions`; existing call sites compile unchanged, and binary consumers recompile.
- `canton-localnet vm tunnel --help` lists all eight forwarded ports (`10975`, `11975`, `12975`, `13975`, `14975`, `11901`, `7575`, `8082`) instead of three, and `vm tunnel` and `vm provision` report a missing `terraform` binary up front instead of failing when reading the outputs. The README marks the AWS `vm provision|destroy` verbs as deprecated and points to the Hetzner VM.
- The Go fixture (`go/fixture`) rejects any HTTP response body over 16 MiB with a `response exceeds 16777216 bytes` error instead of reading it into memory. The cap covers ledger-API calls and the OAuth2 token endpoint.
- `canton-localnet up` with PQS on no longer starts the `a-validator-1` Scribe when slot `a` is disabled. That Scribe restarted against a ledger port nothing listened on while the boot reported success. With PQS on and none of `a`, `b` and `c` enabled, no Scribe starts.
- The Action refuses `pqs: true` with `d` in `validators` in its first second. It used to boot the whole stack and then fail at the env export.
- `LocalnetEndpoints.ToString()` and `OAuth2TokenProviderOptions.ToString()` (C#), and `Endpoints` and `OAuth2TokenProviderConfig` under `%v`, `%+v`, `%#v` and `%s` (Go fixture), and the Go `*Fixture`, `*ValidatorFixture` and `*OAuth2TokenProvider` handles, print `ClientSecret` as `<redacted>` instead of the secret, so logging the endpoints, the options or a Go fixture handle no longer writes the client secret to the log. The other members print as before and C# equality still compares the secret.
- `UserBuilder.CreateAsync` (.NET fixture) and `UserBuilder.Create` (Go fixture) create the user and its `actAs`/`readAs` rights in one `POST /v2/users` request instead of a create followed by a `POST /v2/users/{id}/rights`. A failure between the two requests can no longer leave a user with no rights behind.
- The Hetzner LocalNet VM (`terraform/hetzner/`) wipes its docker volumes when the LocalNet version changes, instead of starting the new Canton on the previous version's database. Provisioning records `SPLICE_VERSION`, `POSTGRES_VERSION` and `CANTON_PROTOCOL_VERSION` on the persistent volume after each successful `make up`, and runs `make clean` before `make up` when they differ or were never recorded. Canton validates its schema rather than migrating it, so a box carried across a Canton bump used to fail Flyway validation and halt at every boot until someone ran `make clean` by hand. An unchanged version still keeps the volumes, so ledger state carries over across the nightly rebuild as before.

## [0.9.3-1] - 2026-10-21

The vendored Splice moves to 0.9.3 and the Canton inside to 3.6.3.

### Added

- With observability on, the OpenTelemetry collector publishes OTLP to the host on `HOST_BIND_IP`: gRPC on `14001` and HTTP on `14003`. A host app exports traces with `OTEL_EXPORTER_OTLP_ENDPOINT=http://localhost:14001` and no compose override.

### Changed

- The vendored Splice moves from 0.9.1 to 0.9.3, skipping 0.9.2. The Canton inside moves from 3.6.1 to 3.6.3, which fixes a slow database query present in Splice 0.9.0 to 0.9.2. Upstream's `cluster/compose/localnet` tree is byte-identical between the two tags, so upstream brings no compose, env or conf change: only the image tag (`SPLICE_VERSION`) moves. Splice 0.9.3 raises the default protocol version from 35 to 36, so a freshly bootstrapped LocalNet runs the global synchronizer on protocol version 36 and its physical synchronizer id ends in `::36-0`; the multi-sync app synchronizer follows, since it bootstraps on the console's latest protocol version.
  Recreate the volumes (`canton-localnet down --volumes`) when moving any stack from an earlier release to 0.9.3: the default protocol version applies only when a synchronizer is bootstrapped, so a stack on existing volumes stays on protocol 35, and with multi-sync on, an app sequencer already initialised on protocol 35 refuses the protocol-36 bootstrap.
- Grafana's memory limit rises from 256 MB to 512 MB, which holds while browsing traces in Tempo; at 256 MB Grafana thrashed against its limit.

### Fixed

- The console image that runs the multi-sync bootstrap is now tagged with the Splice version (`localnet-console:<version>`) and always built locally, so a Splice bump rebuilds it. It used to be built once as `localnet-multi-sync-startup:latest` and reused across bumps, which left the bootstrap on an old Canton console; on Splice 0.9.3 a console from Canton 3.5 rejects the protocol-36 synchronizer id and `--multi-sync` fails.

## [0.9.1-1] - 2026-10-13

The vendored Splice moves to 0.9.1. The Canton inside stays at 3.6.1.

### Changed

- The vendored Splice moves from 0.9.0 to 0.9.1, a patch release on the 0.9 line. The Canton inside stays at 3.6.1, and upstream's `cluster/compose/localnet` tree is byte-identical between the two tags, so the compose, env and conf files are unchanged: only the image tag (`SPLICE_VERSION`) moves. Splice 0.9.1 fixes the SV frontend's governance forms and backports an integration-test fix. Nothing to do on the consumer side.

## [0.9.0-2] - 2026-10-09

PQS moves to scribe 3.6.0, the first scribe built for Canton 3.6, and is now
configured through the `PQS_` prefix. The vendored Splice stays at 0.9.0.
Drop-in from `0.9.0-1` unless you override scribe settings or pin a scribe
image, with no volume wipe.

### Added

- The composite Action has Marketplace branding, a blue `refresh-cw` icon, so
  its GitHub Marketplace listing shows a branded tile. Nothing to do.
- `make` takes `PQS_SLOTS=a,c` to choose which slots run PQS, from `a`, `b`,
  `c` and `sv`.
  - Each listed slot gets its PQS profile and its on/off toggle from the same
    list, so the two cannot disagree. An unknown slot fails `make`. `PQS=true`
    still means slot `a`, so nothing changes unless you want PQS on another
    slot. `docs/public/topologies.md` lists what each slot supports.
  - A slot whose PQS is off still has an empty database, and querying it fails
    with `function active(text) does not exist` (SQLSTATE 42883). Read that as
    "PQS is not running for this slot" and start it with `PQS_SLOTS`.

### Fixed

- `make down`, `make clean`, `make stop-app`, `make clean-app` and
  `canton-localnet down` now remove the PQS containers of every slot.
  - Before, only slot `a` (and `c` in the CLI, when enabled) was torn down, so
    a `pqs-c-validator-1` started earlier kept running and restarting against
    a wiped database. Nothing to do; stale PQS containers left by an earlier
    version go away on the next teardown.
- The C# `LocalnetFixture.FromEnvironment()` no longer returns an empty
  `ValidatorUserId` for `b-validator-1`, `c-validator-1`, `d-validator-1` and
  `sv-validator-1`.
  - Before, those slots failed late with `User id must be non-empty` after your
    test had already uploaded DARs and allocated parties. Each slot now defaults
    to its LocalNet validator user id, and `sv-validator-1` to its HS256 user.
    The `CANTON_LOCALNET_<SLOT>_VALIDATOR_USER_ID` override still wins. Drop any
    workaround that set the id by hand.

### Changed

- PQS (`participant-query-store`) moves from scribe 3.5.7 to 3.6.0, matching the
  Canton 3.6.1 inside Splice 0.9.0.
  - Before, PQS stayed on 3.5.7 because no scribe image was built for Canton
    3.6. Scribe 3.6.0 reads the same ledger and fills the same PQS schema, so
    queries against PQS need no change.
- The compose configures PQS with the `PQS_` prefix, and scribe's deprecation
  warning is gone.
  - `SCRIBE_SOURCE_*`, `SCRIBE_TARGET_POSTGRES_*`, `SCRIBE_PIPELINE_OAUTH_*`
    and `SCRIBE_CONFIG` are now `PQS_SOURCE_*`, `PQS_TARGET_POSTGRES_*`,
    `PQS_PIPELINE_OAUTH_*` and `PQS_CONFIG`. Rename any of them you override on
    a PQS container; if you set none, there is nothing to do.
- Pinning a 3.5.x scribe image is no longer supported.
  - `SCRIBE_IMAGE` and `SCRIBE_VERSION` remain the image overrides, but 3.5.x
    images do not read `PQS_*` settings, so the stack will not boot with one.
    Drop any such pin and use the 3.6.0 default.
- The `canton-localnet` CLI is built with `spf13/cobra` v1.10.2 and the Go
  fixture uses `lib/pq` v1.12.3. Nothing to do.
- The .NET test projects use `Microsoft.Testing.Extensions.CodeCoverage`
  18.12.0 and the composite Action pins `actions/upload-artifact` v7.0.2 and
  `actions/download-artifact` v8.0.2. Nothing to do.
- The C# package version moves to `0.9.0-2` (NuGet `0.9.0.2`); pin
  `go/fixture` at `v0.9.0-2`.

## [0.9.0-1] - 2026-10-07

Vendored Splice moves 0.8.4 → 0.9.0, which brings Canton 3.6.1 inside the
images, up from 3.5.19. This is a Canton minor upgrade: the Compose topology,
ports, slots, env vars and fixture surface are unchanged, and the only change to
the vendored stack is that the Postgres health check now names the loopback
host and port explicitly. PQS (`participant-query-store`) has no 3.6 image yet
and stays on 3.5.7. Upgrade from `0.8.x` by running `canton-localnet down --volumes`
first and booting on fresh volumes.

### Added

- `canton-localnet up --timeout <duration>` gives up and exits non-zero when
  the boot has not finished in time.
  - Before, a boot that stalled, for example on a machine too small for
    LocalNet, never failed by itself: the vendored Splice health check retries
    for hours. Pass a duration such as `--timeout 15m` in CI to turn a stall
    into a failure. The default, `0`, keeps the unbounded behaviour.
- The composite Action takes an `up-timeout` input, the longest one `up`
  attempt may take before it is killed and the one retry starts.
  - Set it below `timeout` (for example `up-timeout: 10m` with
    `timeout: 15m`) so a stalled first attempt leaves room for the retry.
    Empty, the default, or zero keeps today's behaviour, where an attempt may
    use whatever is left of `timeout`.
- The diagnostics artifact the Action uploads when the boot fails now
  carries host diagnostics.
  - A `host/` folder holds `free -m`, `nproc`, the kernel out-of-memory lines
    from `dmesg` and the peak memory used during the run. For this LocalNet's
    compose project only, it also holds `docker stats`, per-container state and
    health, and the tail of the `splice` and `canton` logs. When the first `up`
    attempt also failed, a `host-attempt1/` folder holds the same capture
    taken before the retry. Containers of other workloads on a shared Docker
    daemon are never listed or logged. Read it when a boot fails or stalls to
    tell a starved runner from a LocalNet fault; there is nothing to
    configure.

### Changed

- The vendored Splice moves from 0.8.4 to 0.9.0, and the Canton inside the
  `canton` and `splice-app` images from 3.5.19 to 3.6.1.
  - Canton 3.6 removes the `topology.use-new-processor` and
    `topology.use-new-client` configuration keys. If you pass an
    `ADDITIONAL_CONFIG` that sets either, delete it.
  - Canton migrates its databases automatically on startup, but an in-place
    upgrade over a `0.8.x` volume was not exercised, so boot this release on
    fresh volumes: `canton-localnet down --volumes` (or `make clean`) first.
    Ledger state, onboarded parties and uploaded DARs do not survive the wipe.
  - Canton 3.6 makes Daml-LF 2.3 the default compile target, and Ledger API
    clients on this LocalNet gain `POST /v2/updates/update-by-hash` and
    `POST /v2/commands/completion-by-hash`. A project that already compiles
    for LF 2.2 keeps working.
  - Splice 0.9.0 removes Scan's `/v0/state/acs`, `/v1/state/acs`,
    `/v0/holdings/state` and `/v1/holdings/state` endpoints, and the SV app's
    `/v0/dso`. If your client calls any of them, move it to Scan's
    `/v2/state/acs` and `/v2/holdings/state`, and to the SV app's `/v1/dso`
    or Scan's `/v0/dso`, before booting this release.
- The Postgres container health check runs `pg_isready` against `127.0.0.1:5432`
  explicitly, as upstream Splice 0.9.0 does. Nothing to do.
- The C# package version moves to `0.9.0-1` (NuGet `0.9.0.1`); pin
  `go/fixture` at `v0.9.0-1`.

## [0.8.4-3] - 2026-10-05

The composite Action now leaves a run report in the job summary, and boot
with PQS waits until PQS is actually following the ledger, so a contract
created right after boot reaches PQS with its ledger effective time. Slot `c`'s
PQS was never started and now is. The vendored Splice stays at 0.8.4.
Drop-in from `0.8.4-2`, with no volume wipe and no config to edit.

### Added

- The composite Action writes a run report to the job summary.
  - The header names the action ref with the CLI and Splice versions. A
    **Validators** table has one row per booted slot: JSON API, ledger gRPC,
    admin gRPC and validator API URLs, whether PQS is on and, with
    `party: true`, the primary party. A **Shared endpoints** block lists the
    Scan, Keycloak and token URLs.
  - A **Timings** table gives the duration of each boot phase: CLI resolve,
    pre-boot cleanup, `up` (image pull and compose up, one phase),
    `wait-ready`, the PQS watermark wait and env export, plus the total.
    When boot is slow, it shows which phase.
  - The teardown step appends whether `down --volumes` succeeded and lists
    any container that was unhealthy or had exited non-zero when teardown
    began. Those containers' logs are uploaded as the
    `canton-localnet-teardown-diagnostics-<job>` artifact, which until now
    appeared only when teardown itself failed.
  - The report lists endpoints only. A client secret, JWT, PQS password or PQS
    connection string is never written to it. There is nothing to configure:
    every run gets the report.
- `canton-localnet env --format github --summary-file <path>` appends the same
  markdown report to a file, rendered from the values `env` exports, so the
  report cannot disagree with the environment your steps see. Use it to
  produce the report outside the Action, for example in a job that boots
  LocalNet with the CLI.
- `canton-localnet wait-ready --pqs` also waits until the slot's PQS is
  following the ledger.
  - Pass `--slot a` or `--slot c` with it. It shares the existing
    `--timeout`, and a failure names PQS and the slot.
  - It runs `psql` inside the compose `postgres` container, so `docker` must
    be on `PATH`. The Action already does this for you; use the flag when you
    boot with the CLI and enable PQS.

### Fixed

- With `pqs: true`, a contract created right after boot could reach PQS
  without its ledger effective time.
  - Before, the boot step returned as soon as the participants were ready,
    while PQS (Scribe) was still starting. A contract created in that window,
    for example an `Amulet` from `canton-localnet tap`, was loaded from a
    snapshot of the active contracts, and PQS reported a null
    `created_effective_at` for it. A test that read that column failed only
    when it ran fast enough after boot.
  - Now boot does not return until Scribe has set its watermark, so every
    contract you create afterwards is streamed with its effective time. The
    Action waits for slots `a` and `c`, the slots that run PQS, and you need
    no polling step in your workflow. The wait counts against the existing
    `timeout` input, and its duration is shown in the job summary.
  - If you boot with the CLI instead of the Action, add `--pqs` to your
    `wait-ready` call to get the same guarantee.
- With `pqs: true` and slot `c` enabled, slot `c`'s PQS never started.
  - Its profile defaulted to off, so its PQS user was never created, Scribe
    never received credentials and its PQS database never got a schema. A
    suite that queried slot `c`'s PQS found nothing to connect to.
  - `canton-localnet up` now turns the PQS profile on for `c` whenever PQS and
    `c` are both enabled. If you worked around this by
    setting `PQS_C_VALIDATOR_1_PROFILE=on` yourself, you can remove that
    setting; leaving it is harmless.
- With `pqs: true`, the PQS wait now uses the file named by the `config` input.
  - Before, that wait ignored `config` and searched upward from your workspace
    for a `canton-localnet.yaml`. If your repository holds another one, for
    example with an unresolved `${SECRET}`, the step failed while parsing it
    after the stack had already booted.
  - Now every call the Action makes, the PQS wait included, reads the same
    config. There is nothing to change in your workflow.

### Changed

- The C# package version moves to `0.8.4-3` (NuGet `0.8.4.3`); pin
  `go/fixture` at `v0.8.4-3`.

## [0.8.4-2] - 2026-10-03

`canton-localnet env` and the GitHub Action now export what a live test suite
needs beyond the OAuth2 credential contract: the validator party, each slot's
participant admin gRPC URL and the Scan registry URL. A new
`canton-localnet tap` funds a validator party with Amulet, by a fixed amount or
up to a target balance, so a suite that reads Amulet through PQS can run right
after boot. The vendored Splice stays at
0.8.4. Drop-in from `0.8.4-1`, with no volume wipe and no config to edit.

### Added

- `canton-localnet env` exports every slot's participant admin gRPC endpoint as
  `CANTON_LOCALNET_<SLOT>_ADMIN_GRPC_URL`.
  - For slot `a` that is `http://localhost:11902`, derived from the same slot
    port prefix as `_GRPC_URL`. It is exported on every run, with no flag and
    no network call.
- `canton-localnet env` exports one global, `CANTON_LOCALNET_SCAN_URL`
  (`http://scan.localhost:10000`), the token-standard registry
  (`/registry/...`).
  - nginx serves the registry only under the `scan.localhost` virtual host,
    so the name must resolve to loopback. `*.localhost` does on a developer
    machine and on `ubuntu-latest`; where it does not, add
    `127.0.0.1 scan.localhost` to `/etc/hosts`.
  - For a stack on another host, set `CANTON_LOCALNET_SCAN_URL` before
    running `canton-localnet env` and it is exported verbatim.
  - The Action boots its own local stack, so it fails before booting if
    `CANTON_LOCALNET_SCAN_URL` is set in the job environment to anything
    other than a loopback URL, the same way it already refuses endpoint
    overrides.
- `canton-localnet env --party`, and the Action's `party` input, export each
  slot's validator party as `CANTON_LOCALNET_<SLOT>_PARTY`.
  - The value is the validator user's primary party (for slot `a`,
    `a-validator-1::1220…`), on which that user holds `CanActAs`.
  - The lookup mints a token for one `GET /v2/users/{id}` call. The token is
    exported only if you also pass `--jwt` (Action input `jwt: true`).
    With both off, `env` still makes no token request at all.
- `canton-localnet tap --slot <a|b|c|d> --amount <decimal>` mints Amulet into
  the slot's validator party wallet and prints the new contract id.
  - Use it when a suite needs the validator party to hold an `Amulet`
    contract, for example to read Amulet rows from PQS, which shows the new
    contract within a second. In a workflow, add
    `run: canton-localnet tap --slot a --amount 10` after the Action's boot
    step: the Action already puts `canton-localnet` on `PATH`.
  - It logs in as the slot's demo wallet user through Keycloak and calls the
    Splice validator wallet API, so the caller needs no Splice-specific code.
    Override the login per slot with `CANTON_LOCALNET_<SLOT>_WALLET_CLIENT_ID`,
    `_WALLET_USER` and `_WALLET_PASSWORD`.
  - `--amount` is converted at LocalNet's amulet price, so the wallet
    balance, not `--amount`, is the holding: `--amount 10` mints 2000 Amulet.
    Every call mints a new contract and adds to the balance.
  - Safe to call straight after boot. It retries a 429 or a refused
    connection, honouring `Retry-After`, for up to 60 seconds; the Keycloak
    login also retries 502, 503 and 504. The mint itself does not retry those,
    since a mint may already have committed behind them. Any other failure
    exits 1 naming the last status.
  - `--slot sv` is refused, since `sv-validator-1` has no Keycloak wallet
    login.
- `canton-localnet tap --slot <a|b|c|d> --at-least <amulet>` raises the
  validator wallet's spendable balance to a target and prints the resulting
  balance.
  - Use it in place of `--amount` when a suite needs a known balance however
    many times the step has run before, for example
    `run: canton-localnet tap --slot a --at-least 1000`. At or above the
    target it taps nothing, so a rerun is a no-op.
  - The balance it reads and prints is the wallet's `effective_unlocked_qty`:
    unlocked Amulet net of holding fees. Locked Amulet does not count.
  - Below the target, it taps exactly the gap, converted to USD at the
    amulet price of the latest open mining round and rounded up so the mint
    cannot land short. It then reads the balance again and tops up if
    holding fees or a price change left it short, for up to three taps. If
    the balance is still short after three taps, it exits 1 naming the balance
    it reached.
  - `--amount` and `--at-least` are mutually exclusive, and exactly one is
    required. The retry rules are the same as for `--amount`.

### Fixed

- `canton-localnet info --json` now reports the validator user's primary
  party as `validator_primary_party`.
  - It previously returned the participant id in that field, which is not a
    party a ledger command can act as. A script that read it as a party now
    gets the right value with no change on its side.
  - Without `--offline`, `info` now also reads the validator user
    (`GET /v2/users/{id}`) and fails, naming that lookup, if the call fails.
    `--offline` still skips every network call.

### Changed

- The C# package version moves to `0.8.4-2` (NuGet `0.8.4.2`); pin
  `go/fixture` at `v0.8.4-2`.

## [0.8.4-1] - 2026-09-30

Vendored Splice moves 0.8.3 → 0.8.4, which brings Canton 3.5.19 inside the
images, and LocalNet host ports now bind to `127.0.0.1` by default instead of
every interface. This release also adds `canton-localnet env`, a pair of
composite GitHub Actions that boot and tear down LocalNet in a workflow,
synchronizer-aware party allocation and DAR upload in the C# fixture, and
dedicated CI clients on `a-validator-1`. Drop-in from `0.8.3-2` with no
volume wipe; the one config to edit is a `POSTGRES_HOST_PORT` that pins a host
IP (see Security). Set `HOST_BIND_IP=0.0.0.0` if the stack must be reachable
from other hosts.

### Security

- Every host-published port now binds to `127.0.0.1` by default instead of
  all interfaces.
  - This covers the participant ledger, admin and JSON API ports, the Splice
    validator admin ports, Postgres `5432`, Keycloak `8082`, swagger-ui, the
    OpenTelemetry collector and Grafana `3030`. Until this release, anyone on
    the same network could reach them, including Keycloak and Postgres with
    their well-known LocalNet credentials.
  - The bind address comes from `HOST_BIND_IP`. If the stack must be reached
    from other hosts (a shared VM, a remote CI runner, a teammate's machine),
    run it with `HOST_BIND_IP=0.0.0.0` to restore the old all-interfaces
    behaviour, and firewall it yourself.
  - `POSTGRES_HOST_PORT=<host>:<container>` and `TEST_PORT` keep working
    unchanged; the bind address is prefixed for you. A three-part
    `POSTGRES_HOST_PORT=<ip>:<host>:<container>` no longer works, since the
    prefixed address makes it an invalid mapping: drop the IP and set
    `HOST_BIND_IP=<ip>` instead.
  - On Docker Engine older than 28.0.0, a port published to `127.0.0.1` can
    still be reachable from other hosts on the same network segment. Upgrade
    Docker Engine to 28 or later. `make check-docker-version` warns when the
    local server is too old, and fails with `STRICT=true`.
  - `make check-port-bind-ip` renders the compose config and fails if any
    published port is not bound to the expected address.
- The GitHub Action's diagnostics no longer dump every container on the
  Docker daemon when a boot or teardown fails.
  - A self-hosted runner shares its daemon with other jobs, so a whole-daemon
    `docker ps -a` in an uploaded diagnostics artifact could name and show
    the commands of containers that belong to someone else's job. The dump
    is now scoped to this LocalNet's own compose project.
- The Action now fails closed, before booting, if a per-slot
  `CANTON_LOCALNET_*_CLIENT_SECRET` or `CANTON_LOCALNET_*_CLIENT_ID`
  override is set in the job environment.
  - The Action always boots its own Keycloak with the fixed LocalNet demo
    credentials; a leaked override would previously have been exported by
    `canton-localnet env` anyway, as a client secret or client id Keycloak
    silently rejects. Those overrides are `canton-localnet env`'s own
    escape hatch for running it by hand against a LocalNet you manage
    yourself — not this Action.
  - The `CLIENT_SECRET` guard now compares the override's raw value
    instead of trimming it first, matching what `canton-localnet env`
    actually exports: a secret that only matches the fixed one after
    trimming surrounding whitespace is still rejected, rather than
    passing the guard and then failing against the booted Keycloak.

### Added

- `canton-localnet env` prints the endpoints and credentials of one or more
  LocalNet `--slot`s, as `sh` exports, `json`, or `github` (appended to
  `$GITHUB_ENV`).
  - The OAuth2 credential contract (token URL, client id and secret) is
    always exported and needs no network call, alongside each slot's JSON
    API, gRPC and validator API URLs.
  - `--jwt` also mints a bearer token per slot and fetches the live
    participant id; `--offline` skips the participant-id lookup.
  - `--pqs` adds the PQS Postgres connection details of slots `a`, `b` and
    `c`, including an Npgsql-style `_PQS_CONNECTION_STRING`; slot `d` has no
    PQS database and is refused. For slot `a` it exports the
    read-only `pqs-a-validator-1-reader` role rather than the `cnadmin`
    superuser, so a write path (DDL, `INSERT`) against that database needs
    `DB_USER` / `DB_PASSWORD` explicitly.
  - With `--format github`, every secret is masked with `::add-mask::`
    before anything reaches `$GITHUB_ENV`, and `$GITHUB_OUTPUT` is never
    written.
  - `env` covers the OAuth2 slots `a` to `d`. `--slot sv` is refused with an
    error, since `sv-validator-1` has no OAuth2 client.
- `peacefulstudio/canton-localnet@<tag>` boots LocalNet in a GitHub Actions
  job, with no checkout of this repository and no App token.
  - It cleans up any leftover stack, runs `up` with one retry and
    `wait-ready`, then exports every enabled OAuth2 slot's endpoints and
    credentials into `$GITHUB_ENV` through `canton-localnet env --format
    github`, masked.
  - `validators`, `pqs`, `observability`, `multi-sync` and `jwt` choose what
    to boot and export; `config` takes your own `canton-localnet.yaml`
    instead.
  - `cli: source` (the default) builds the CLI from the action's own
    checkout. `cli: release` downloads and checksum-verifies the release
    binary instead; it needs the action's `uses:` pinned to a literal release
    tag, and fails closed on a commit-SHA pin.
- `peacefulstudio/canton-localnet/teardown@<tag>` tears LocalNet down.
  - Call it with `if: always()` after your test steps. It runs
    `down --volumes`, uploads bounded diagnostics on failure, and exits
    non-zero when teardown fails instead of reading green.
  - `docs/public/github-action.md` has the full inputs and outputs contract
    and a minimal consumer workflow.
- `a-validator-1` gains six confidential CI clients in its `AValidator1`
  Keycloak realm, so parallel CI jobs sharing one LocalNet can each act as a
  separate ledger user.
  - The clients are `a-validator-1-ci-1` to `a-validator-1-ci-4`,
    `a-validator-1-ci-provider` and `a-validator-1-ci-app`, each with its own
    fixed-UUID service-account user. Onboarding grants each one
    `ParticipantAdmin` plus `CanActAs` and `CanReadAs` on the validator
    party.
  - `canton-localnet env --slot a --ci-slot <1-4>` exports one of the four
    numbered clients in place of the interactive validator client, under
    the same `CANTON_LOCALNET_A_VALIDATOR_1_*` variable names the fixtures
    already read.
  - An existing LocalNet gets them on its next `up`: onboarding adds them to
    the already-imported realm through Keycloak's admin API.
- `canton-localnet rights prune` gains `--user <id>` and `--preserve-base`.
  - `--user` prunes an arbitrary ledger user, such as one of the CI clients,
    instead of the slot's own validator user.
  - `--preserve-base` also keeps `CanReadAs` on the preserved party, next to
    the always-kept `ParticipantAdmin` and `CanActAs`, so pruning a CI user
    returns it to exactly the rights it was onboarded with.
- Postgres gains a read-only login role, `pqs-a-validator-1-reader`, that can
  connect to the `pqs-a-validator-1` database and to no other LocalNet service
  database.
  - It reads every table Scribe has created or creates later. Postgres now
    revokes the default `PUBLIC` connect right on each LocalNet service
    database; `cnadmin` is a superuser, so every existing service is
    unaffected.

### Fixed

- The GitHub Action's multi-synchronizer readiness wait now also triggers
  when a `config` file you supply enables `multiSync`, not only when the
  `multi-sync` input is set.
  - Previously, a `config` input with `multiSync: true` booted the
    multi-sync profile — the CLI already honors it — but the Action still
    skipped waiting for the app-synchronizer to come up unless `multi-sync`
    was also passed as an input.

### Changed

- `PartyAllocator` and `DarUploader` in `Peaceful.Canton.Localnet.Testing`
  now work on a multi-synchronizer LocalNet as well as a single-sync one.
  - `AllocateAsync` and `AllocateWithHintAsync` keep allocating on the
    global synchronizer by default, resolved by alias through the new
    `JsonLedgerAdminClient.GetGlobalSynchronizerIdAsync`. New
    `AllocateOnSynchronizerAsync` and `AllocateWithHintOnSynchronizerAsync`
    overloads take a `synchronizerId` to allocate elsewhere, and
    `LocalnetFixture.AllocatePartyOnSynchronizerAsync` and
    `ValidatorFixture.AllocatePartyOnSynchronizerAsync` expose the same
    overload.
  - `DarUploader.UploadAsync` now vets the DAR on every connected
    synchronizer, and behaves as before on a single-sync stack.
  - New `UploadAndVerifyAsync` and `UploadAndVerifyDarAsync` overloads take
    an `expectedMainPackageId`. When every target answers
    `KNOWN_PACKAGE_VERSION`, the uploader reads the package back and
    throws, naming the id, if it is not really there; an identical
    re-upload with no expected id still returns `AlreadyKnown`
    unconditionally. `JsonLedgerAdminClient.PackageExistsAsync` backs that
    check.
  - `JsonLedgerAdminClient.GetConnectedSynchronizersAsync`'s `party`
    parameter is now optional; omit it to query participant-wide.
- Upgrade the vendored Splice / Canton LocalNet from 0.8.3 to 0.8.4.
  - The pin is upstream `hyperledger-labs/splice`
    `fa6b029f2563423f3f612302cfdc84986366479d`, in `compose/splice.sha` and
    `compose/links.csv`. `SPLICE_VERSION=0.8.4` in `compose/.env.defaults`
    moves the `canton`, `splice-app` and web-ui image tags.
  - The `0.8.4` images carry Canton 3.5.19, up from 3.5.18.
  - Upstream's 0.8.3 → 0.8.4 diff touches nothing in the compose tree, so
    the upgrade changes no file under `compose/modules/localnet/`. Its other
    changes — web UI backports, Istio and Cloud Armor cluster config, and
    observability dashboards — reach this stack only through the new image
    tags, if at all.
  - Existing volumes keep working: the `POSTGRES_VERSION=18` and
    `NGINX_VERSION=1.30.0` pins, the postgres `/var/lib/postgresql` mount
    path and the 5-validator topology are unchanged.
- The C# package version moves to `0.8.4-1` (NuGet `0.8.4.1`); pin
  `go/fixture` at `v0.8.4-1`.

## [0.8.3-2] - 2026-09-24

PQS now projects contracts held by parties allocated after it starts.
Drop-in from `0.8.3-1`: the vendored Splice stays at 0.8.3, no volume wipe,
and no config you hold needs editing.

### Changed

- The C# package version moves to `0.8.3-2` (NuGet `0.8.3.2`); pin
  `go/fixture` at `v0.8.3-2`.

### Fixed

- PQS on `a-validator-1`, `b-validator-1` and `c-validator-1` now streams
  contracts for every party on its participant, including parties allocated
  after PQS started.
  - The onboarding scripts granted each PQS user `CanReadAs` on the validator
    party only, so scribe's default `*` party filter resolved to that single
    party at startup and never picked up contracts held by freshly allocated
    parties.
  - Each of those PQS users now also holds `CanReadAsAnyParty`, and scribe
    logs `participant can access any party` on startup.
  - The right is granted by the onboarding container, so an existing LocalNet
    picks it up on the next `make down` / `make up PQS=true`. No volume wipe
    is needed.
  - The `sv-validator-1` PQS instance reads as the SV's validator user and is
    unchanged by this release.

## [0.8.3-1] - 2026-09-22

Vendored Splice moves 0.7.5 → 0.8.3, crossing upstream's 0.8.0, 0.8.1 and
0.8.2 releases. Drop-in from `0.7.5-2`: no breaking change, no volume wipe,
and no config you hold needs editing. This is the first public release on the
0.8 line; it also carries a memory-cap fix for the `--multi-sync` lane.

### Changed

- Upgrade the vendored Splice / Canton LocalNet from 0.7.5 to 0.8.3.
  - The pin is upstream `hyperledger-labs/splice`
    `8460154135f39019b8bb370c9c1321ff13c9bb10`, in `compose/splice.sha` and
    `compose/links.csv`. `SPLICE_VERSION=0.8.3` in `compose/.env.defaults`
    moves the `canton`, `splice-app` and web-ui image tags.
  - No file under `compose/modules/localnet/` changed. The one upstream
    change to the compose tree across these releases is a new default
    `POSTGRES_VERSION`, which this stack already overrides with its own
    `POSTGRES_VERSION=18` pin.
  - Existing volumes keep working: the `POSTGRES_VERSION=18` and
    `NGINX_VERSION=1.30.0` pins, the postgres `/var/lib/postgresql` mount
    path, the 5-validator topology and the per-slot `env/` wiring are
    unchanged.
  - Upstream's 0.8.x changes outside the compose tree — the removed
    `TransferCommand` flag, the Helm-only validator settings, and a Scan-proxy
    fix for the Token Standard V2 allocation- and transfer-instruction
    endpoints — reach this stack only through the new image tags.
- The C# package version moves to `0.8.3-1` (NuGet `0.8.3.1`); pin
  `go/fixture` at `v0.8.3-1`.

### Fixed

- `multi-sync-startup` now runs under the same memory cap as `console`.
  - It ran uncapped for about 90 seconds under `MULTI_SYNC=true` and sized
    its JVM heap from host RAM, because Compose's `extends:` does not carry
    `console`'s limits across from `resource-constraints.yaml`.
  - The cap and `_JAVA_OPTIONS` now sit on the service itself. Nothing to do
    on upgrade.

## [0.7.5-2] - 2026-09-09

Same Splice pin as `0.7.5-1`. This release gives shared-stack consumers a
way to take user rights without silting the participant: a leased grant that
hands them back on dispose, a strict revoke inverse, and a CLI
`rights list` / `rights prune` pair for cleaning up leaks a killed suite
left behind.

### Added

- An inverse for user-rights grants on `Peaceful.Canton.Localnet.Testing`.
  `UserBuilder.RevokeRightsAsync` issues the `PATCH
  /v2/users/{id}/rights` that undoes `GrantRightsAsync`. It is the strict
  inverse: it throws unless the participant reports every requested right as
  newly revoked, so a right that was already gone counts as a shortfall and
  calling it twice for the same parties throws the second time. A silent
  partial revoke leaves rights behind, which is precisely the failure this
  closes.

  `UserBuilder.GrantRightsLeaseAsync` grants and returns a
  `UserRightsLease` — a new public `IAsyncDisposable` — that hands the
  rights back on dispose. It owns **only** the rights the participant
  reported as `newlyGrantedRights`, never the full requested set: a right
  that was already on the user belongs to whoever granted it first, and
  revoking it here would break them. A lease that newly granted nothing
  therefore owns nothing, reports an empty `Rights`, and disposes without a
  request; `Rights`, `ActAs` and `ReadAs` say what it holds, so an
  overlapping second lease is observable rather than a silent no-op. The
  rights it holds are kept as the participant's own JSON and echoed back
  verbatim on revoke, so a right variant this package does not model round
  trips instead of being flattened into a shape the participant rejects.

  Disposal revokes on `CancellationToken.None`, so a run cancelled
  mid-flight still returns its rights, and the grant itself is issued the
  same way — the caller's token governs the run-up to it and nothing after,
  because a cancellation landing between the participant committing the
  rights and the lease being returned would strand them. A revoke that
  succeeded is never repeated. One that fails throws — an invisible leak is
  worse than a visible failure — and leaves the lease disposable again,
  narrowed to the rights the participant did not confirm, so the hand-back
  can be retried; a retry that finds the rights already gone from the user
  settles rather than looping. `UserRightsGrantedWithoutLeaseException` (a
  `JsonLedgerApiException`) covers the one case where rights are committed
  and no lease can be built: it carries the requested parties, and names the
  call that hands them back.

  Both reach the fixtures as `GrantUserRightsLeaseAsync` and
  `RevokeUserRightsAsync` on `LocalnetFixture` and `ValidatorFixture`.

  Until now `GrantUserRightsAsync` had no inverse anywhere on the package's
  public surface, so every consumer that granted rights had to hand-roll its
  own revoke-on-teardown; `canton-ledger-api-csharp` did exactly
  that. A Canton participant caps a user at 1000 rights and parties are
  never deletable, so a long-lived shared LocalNet silts up until command
  submission fails with `TOO_MANY_USER_RIGHTS`. `GrantUserRightsAsync` keeps
  its signature, and its behaviour except for the deduplication noted under
  *Changed* — a caller who repeats a party in one list now puts one right on
  the wire instead of two. Its XML doc points at the leased variant as the
  preferred way to take rights on a shared stack, and
  `docs/public/integration-testing.md` gains a *User rights on a shared
  stack* section.

- An integration test pinning the JSON Ledger API's encoding of empty rights
  lists, run by the `integration (compose stack)` lane against a live
  participant. The OpenAPI spec marks `newlyGrantedRights`,
  `newlyRevokedRights` and `rights` as optional with no `required` array, and
  the lease's design turns on the difference between an absent field and an
  empty one, so the test asserts on the raw response bodies for a grant that
  was already held, a revoke of a right already gone, and a user holding no
  rights. Its failure message carries the participant version, so a Splice
  repin that changes the encoding reports itself.

- `canton-localnet rights list --slot <s>` and `canton-localnet rights
  prune --slot <s>`, with `make list-rights` / `make prune-rights`
  wrapping them. A Canton participant caps a user at 1000 rights and
  never deletes a party, so every `CanActAs` grant an integration suite
  makes on an ephemeral party is permanent; a run killed before its
  teardown leaks its grants, and a long-lived shared LocalNet silts up
  until further grants fail with `TOO_MANY_USER_RIGHTS`. `rights list`
  is the audit read — it splits the slot's validator user's rights into
  what a prune would preserve and what it would revoke, collapsing
  ephemeral party families such as `grpc-writer-parity-<hex>::…` onto a
  single counted row, or naming every party with `--full`. `rights
  prune` is the sweep; its contract and rails are stated in `rights
  prune --help` and restated in the plan it prints on every run. Both
  reuse the existing `auth token` minting, so the bearer and the
  Keycloak client secret never reach output, a log line, an error, or a
  process argument.

  `prune` writes nothing without `--yes` or an answered interactive
  prompt. `--dry-run` plans and runs every check without writing, and is
  mutually exclusive with `--yes`. The preserved party is read from the
  participant as the target user's `primaryParty` — it is not derivable
  from the slot name, since `sv-validator-1` operates as the founded
  party `sv::<ns>` — and `--preserve-party <party>` overrides that
  lookup, requiring a full party id containing `::` that the user still
  holds an act-as right on. `--max-revoke` (default 1000, the
  participant's own per-user cap) bounds a runaway revoke list.

  `prune` exits `2` when the sweep was not authorised, because the
  prompt was declined or `--yes` was withheld from a non-interactive
  run; `0` when there was nothing to revoke, the revoke succeeded, or
  `--dry-run` planned a run that passes every check; `1` for everything
  else, including an invocation rejected before any ledger call. Only
  `2` guarantees nothing changed — a partial revoke exits `1` with
  rights already gone — so a `1` calls for a `rights list` before
  assuming the state. The distinct `2` keeps a deliberate "no", and a CI
  job that forgot `--yes`, from looking like a completed sweep.

- `slot.Endpoints.ValidatorUserID`, resolved as
  `CANTON_LOCALNET_<SLOT>_USER_ID` > `AUTH_<SLOT>_VALIDATOR_USER_ID` in
  `compose/modules/keycloak/env/<slot>/on/oauth2.env` > a built-in
  default, falling back to the HS256 token subject for `sv-validator-1`.
  A test asserts the built-in defaults still match the compose env tree.

### Changed

- Duplicate parties within a single `actAs` or `readAs` list are collapsed
  before the request is sent. Concatenating two party lists used to
  send the same right twice, which the participant reports as one — and, with
  the strict revoke above, would have thrown while claiming a right was still
  granted. The same party in both `actAs` and `readAs` is unaffected: those
  are two distinct rights.

- `JsonLedgerApiException` is no longer `sealed`, so
  `UserRightsGrantedWithoutLeaseException` can extend it and existing
  `catch (JsonLedgerApiException)` clauses keep catching it. That is the
  point of subclassing — a teardown handler written before this signal
  existed still runs — and it is also the hazard: such a handler that
  swallows rather than logs will discard the one report that rights are
  stranded on the participant. Deriving from `Exception` instead would make
  those handlers miss it entirely, which is worse, so check any `catch
  (JsonLedgerApiException)` you own on a rights path. Unsealing is one-way:
  re-sealing later would be a binary break. xUnit's `Assert.Throws<T>` and
  `ThrowsAsync<T>` match the exact type rather than the hierarchy, so a suite
  that asserts the base type around a call that can now throw the derived one
  needs `ThrowsAny<JsonLedgerApiException>`. No shipped call path throws the
  subclass today — `UserBuilder.GrantRightsLeaseAsync` is new in this release
  — but every consumer of this package is an xUnit suite, so that is how the
  subclass will be met.

### Fixed

- Clear `UserRightsLease.Rights` / `ActAs` / `ReadAs` on a successful dispose,
  and count the partial-revoke exception from the narrowed set the retry's
  `GET` proved. A lease that had handed everything back used to keep
  naming the rights it no longer held, so a consumer asking "did anything
  leak?" got a false positive on the one path where nothing did; the
  exception message could also over-count rights the `GET` had already
  proved gone.

## [0.7.5-1] - 2026-09-02

Vendored Splice moves 0.7.3 → 0.7.5. Drop-in from `0.7.3-1`: no breaking
change, no volume wipe, and no config you hold needs editing.

The only behaviour change reaches the `--multi-sync` lane, whose bootstrap
now follows upstream's hardened `EnableMultiSynchronizer` flow; that lane
also gains gating CI coverage for the first time. Single-synchronizer
consumers see an image-tag bump and nothing else.

### Changed

- Upgrade the vendored Splice / Canton LocalNet from 0.7.3 to 0.7.5,
  pinned to upstream `hyperledger-labs/splice`
  `858a7347aaeb958657b76b0957186102b74e3bd6` in `compose/splice.sha` and
  `compose/links.csv`; `SPLICE_VERSION=0.7.5` in `compose/.env.defaults`
  drives the `canton`, `splice-app` and web-ui image tags. Of the 93
  upstream commits between the two tags, exactly one reaches
  `cluster/compose/localnet`: `49c770819` *"fix: added missing feature
  flag for multisync"* (https://github.com/hyperledger-labs/splice/pull/6809),
  which hardens the multi-synchronizer
  bootstrap in `conf/console/app-synchronizer.sc`. No volume wipe is
  needed: the `POSTGRES_VERSION=18` and `NGINX_VERSION=1.30.0` pins, the
  postgres `/var/lib/postgresql` mount path, the PQS `SCRIBE_VERSION`
  pin, the 5-validator topology and the per-slot `env/` wiring are all
  untouched. `make config` renders 18 services, with every Splice image
  at the 0.7.5 tag. The C# package version moves to `0.7.5-1`.

### Added

- Gating CI coverage for the multi-synchronizer bootstrap. The
  `integration-tests` matrix gains a `multi-sync` scenario that brings the
  stack up with `canton-localnet up --multi-sync` and runs
  `tests/acceptance/multi-sync.sh`, which asserts that
  `multi-sync-startup` exited 0 (its final `retry_until_true` re-reads the
  trust certificates, so a zero exit means `EnableMultiSynchronizer`
  actually became effective), that its logs carry no console failure, that
  the `a`/`b`/`d` validators each report 2 connected synchronizers over the
  JSON Ledger API, and — as a negative control — that `c-validator-1` is
  healthy on only 1. The scenario runs on any `compose/**`, `cli/**` or
  `Makefile` change and on every push to `dev`. Until now
  `conf/console/app-synchronizer.sc` was rewritten on each Splice bump but
  executed by nothing in this repo; its only coverage was a weekly,
  non-gating lane in a consumer repo.

### Fixed

- Multi-synchronizer bootstrap (`compose/modules/localnet/conf/console/app-synchronizer.sc`)
  now adopts upstream's hardened `EnableMultiSynchronizer` flow instead of
  the equivalent block this repo had hand-rolled ahead of upstream, applied
  to the `a`/`b`/`d` validator slots. Two real behaviour fixes come with it,
  plus one piece of hardening. The console now waits until
  each participant is connected to the **global** synchronizer before
  proposing, closing a race in which the flag *could* land on
  `app-synchronizer` only; and it **appends** to the participant's existing
  feature flags instead of replacing them, so no unrelated flag is dropped.
  It additionally re-checks that the flag became effective before the
  bootstrap container exits, and guards the proposal so a re-run is a
  no-op — hardening rather than a fix, since the one-shot
  `multi-sync-startup` container never ran the old block twice. Only the
  `MULTI_SYNC=true` lane is affected.

## [0.7.3-1] - 2026-08-21

Rolls up two vendored Splice bumps — 0.7.0 → 0.7.1 → 0.7.3. `0.7.1-1` was
never cut, so upgrading from `0.7.0-1` crosses both in one step.

Drop-in from `0.7.0-1`: no breaking change, no volume wipe, and no config
you hold needs editing. The Postgres 18 boundary was crossed back in
`0.7.0-1` and is not re-crossed here.

### Changed

- Upgrade the vendored Splice / Canton LocalNet from 0.7.0 to 0.7.1,
  pinned to upstream `hyperledger-labs/splice`
  `c95e1ef5c939cef13cc344d7678f9d2ce2474c6a` in `compose/splice.sha`
  and `compose/links.csv`; `SPLICE_VERSION=0.7.1` in
  `compose/.env.defaults` drives the `canton`/`splice-app`/web-ui
  image tags. Upstream's only change to `cluster/compose/localnet`
  between the two tags is in `env/splice.env`: the traffic-topup
  target is now overridable as
  `TARGET_TRAFFIC_THROUGHPUT=${TARGET_TRAFFIC_THROUGHPUT:-20000}`
  instead of a hardcoded `20000`, so exporting
  `TARGET_TRAFFIC_THROUGHPUT` before `make up` now takes effect. The
  rendered default is unchanged at `20000`, and the three-way merge
  produced no conflicts. No volume wipe is needed: the
  `POSTGRES_VERSION=18` and `NGINX_VERSION=1.30.0` pins, the PQS
  `SCRIBE_VERSION` pin, the 5-validator topology and the per-slot
  `env/` wiring are all untouched. The C# package version is bumped
  to `0.7.1-1`.

- Upgrade the vendored Splice / Canton LocalNet from 0.7.1 to 0.7.3,
  pinned to upstream `hyperledger-labs/splice`
  `0dd6b9263510007e831bcc3ca3a44a41aa862a75` in `compose/splice.sha`
  and `compose/links.csv`; `SPLICE_VERSION=0.7.3` in
  `compose/.env.defaults` drives the `canton`/`splice-app`/web-ui
  image tags. Upstream made no change at all to
  `cluster/compose/localnet` between the two tags — the subtree is
  byte-identical (`ef34a929dc1c47250f12dacf840b753b50100508`) — so
  this is a pure image-tag bump and no file under
  `compose/modules/localnet/` changed. No volume wipe is needed: the
  `POSTGRES_VERSION=18` and `NGINX_VERSION=1.30.0` pins, the PQS
  `SCRIBE_VERSION` pin, the 5-validator topology and the per-slot
  `env/` wiring are all untouched. The C# package version is bumped
  to `0.7.3-1`.

## [0.7.0-1] - 2026-08-13

First stable release since `0.6.5-2` (NuGet `0.6.5.2`, 2026-06-10).
Functionally identical to `0.7.0-1.preview.1` — no code changes; this
promotes that preview to a stable four-part NuGet version, `0.7.0.1`.

Upgrading from `0.6.5.2` crosses six vendored Splice bumps (0.6.9,
0.6.10, 0.6.11, 0.6.13, 0.6.14, 0.7.0) and the three breaking changes
below. Per-release detail is in the `[0.6.9-1.preview.1]` through
`[0.7.0-1.preview.1]` sections.

### Changed — BREAKING

- **Wipe every existing stack before the first `make up` on this
  version.** The postgres 17 → 18 bump and the domain-neutral party
  hints each invalidate existing volumes on their own; postgres or the
  validator will otherwise restart-loop. Run `make clean` (or
  `./canton-localnet down --volumes`) first.
- **`make up` toggles take `true`/`false` instead of `on`/`off`.**
  Callers passing `RES=on` / `PQS=on` / `OBS=on` (or `=off`) must
  switch to `=true` / `=false`.
- **Validator party hints default to the slot name** —
  `a-validator-1`, `b-validator-1`, `c-validator-1`, `d-validator-1` —
  instead of `localnet-validator-1`, `alice-validator-1`,
  `bob-validator-1` and `danielle-validator-1`. Tests or tooling
  asserting on the old hints must be updated.

## [0.7.0-1.preview.1] - 2026-08-05

### Changed

- **BREAKING (postgres 18):** the postgres image pin moves from 17 to
  18 (resolving to 18.4) — `POSTGRES_VERSION` in
  `compose/modules/localnet/compose.env`. PostgreSQL 18 cannot read a
  version-17 data directory, so **any existing stack — local or the
  shared Hetzner VM — must be wiped before the next `make up`**: run
  `make clean` (or `./canton-localnet down --volumes`) first.
  Skipping the wipe leaves `postgres` unable to start against the old
  data directory, and because every other service depends on it the
  whole stack never comes up. The bump also forces a mount-path
  change: the
  `postgres` volume now mounts at `/var/lib/postgresql` instead of
  `/var/lib/postgresql/data` in
  `compose/modules/localnet/compose.yaml`, because postgres:18 stores
  data in major-version-specific subdirectories and refuses to start
  against the old path (docker-library/postgres#1259). That one bites
  on a *fresh* volume, not merely a stale one.
- Upgrade the vendored Splice / Canton LocalNet from 0.6.14 to 0.7.0,
  pinned to upstream `hyperledger-labs/splice`
  `a9076eb91f87a9bd9315d2f9e122d6350bdc9d4c` in `compose/splice.sha`
  and `compose/links.csv`; `SPLICE_VERSION=0.7.0` in
  `compose/.env.defaults` drives the `canton`/`splice-app`/web-ui
  image tags. Upstream made no changes to `cluster/compose/localnet`
  between the two tags — the BASE and THEIRS trees are byte-identical,
  so the three-way merge left every shared file "upstream unchanged",
  making the vendored-tree upgrade a pure version-pin bump; that is
  the third consecutive release with an unchanged vendored tree. Both
  of upstream 0.7.0's own breaking changes are no-ops here: neither
  the Scan `/transactions` endpoint nor `TransferCommand` is
  referenced by the compose stack or by any fixture in this repo. The
  `NGINX_VERSION=1.30.0` pin, the 5-validator topology and the
  per-slot `env/` wiring are untouched. The C# package version is
  bumped to `0.7.0-1`.
- Move the PQS `SCRIBE_VERSION` default from 0.6.14 to 3.5.7 in
  `compose/modules/pqs/compose.env`. scribe versions independently of
  Splice — there is no scribe 0.7.0 — so this is a deliberate move
  off the stale legacy 0.6.x line onto the current line, which tracks
  Canton 3.5.x, and not a lockstep bump with the Splice pin. The
  3.5.7 image moves its `WorkingDir` from `/daml3.4/` to `/` while
  keeping a relative jar path in its entrypoint, so the four
  `working_dir: /daml3.4` lines are removed from
  `compose/modules/pqs/compose.yaml`; retaining them fails with
  `Unable to access jarfile scribe.jar`. PQS is opt-in
  (`make up PQS=true`) and off in CI and in the shared VM's default
  profile, so pass `SCRIBE_VERSION=0.6.14` to stay on the previous
  image.

## [0.6.14-1.preview.1] - 2026-07-28

### Added

- New documentation guides under `docs/public/`:
  `topologies.md` (the flexible-topology narrative — one
  super-validator plus N validators, the five named slots, the
  optional observability / PQS / multi-synchronizer layers, and a
  scenario-to-config matrix) and `integration-testing.md` (a
  consumer HOWTO for attaching the C# and Go test fixtures to a
  running stack), both indexed from a new `docs/public/README.md`
  landing page.
- Internal `localnet-docs-release-update` skill that runs a
  doc-freshness sweep at release time, flagging stale version
  strings and drifted capability/slot references before publish.

### Changed

- **BREAKING (party hints):** party hints now default to the slot
  name on every validator slot (`a-validator-1`, `b-validator-1`,
  `c-validator-1`, `d-validator-1`) instead of the
  consumer-flavoured `localnet-validator-1`, `alice-validator-1`,
  `bob-validator-1` and `danielle-validator-1`. This closes a
  divergence where `make up` and `./canton-localnet up` bootstrapped
  the `a` slot with different hints, leaving each path's postgres
  volume unusable by the other: the container gets stuck restarting
  (climbing `RestartCount`) with `does not match configured hint` in
  `docker logs`, not a Docker-reported `unhealthy` status. It also
  makes `partyHint:` in `canton-localnet.yaml` effective on the `b`,
  `c` and `d` slots, where hardcoded module env values had silently
  overridden it. **Existing volumes are invalidated on both paths**
  — the recorded hint no longer matches the configured one. Run
  `./canton-localnet down --volumes` (or `make clean`) before
  upgrading. `partyHint:` renames the validator itself; the users
  hosted on a validator are named separately via that slot's
  `parties:` list — see `docs/public/canton-localnet-yaml-schema.md`.
- Upgrade the vendored Splice / Canton LocalNet from 0.6.13 to 0.6.14,
  pinned to upstream `hyperledger-labs/splice`
  `398919a5b13479877fd61587003ba7a4ba00091b` in `compose/splice.sha`
  and `compose/links.csv`; `SPLICE_VERSION=0.6.14` in
  `compose/.env.defaults` drives the `canton`/`splice-app`/web-ui image
  tags. Upstream made no changes to `cluster/compose/localnet` between
  the two tags — the BASE and THEIRS trees are byte-identical, so the
  three-way merge left every shared file "upstream unchanged", making
  the vendored-tree upgrade a pure version-pin bump. The
  `POSTGRES_VERSION=17` / `NGINX_VERSION=1.30.0` pins and the per-slot
  `env/` wiring are untouched. The C# package version is bumped to
  `0.6.14-1`.
- Bump the PQS `SCRIBE_VERSION` default from 0.6.13 to 0.6.14 in
  `compose/modules/pqs/compose.env`, aligning it with the Splice pin
  (it had been pinned independently at 0.6.13 since 0.6.9). PQS is
  opt-in (`make up PQS=true`) and off in CI, so pass
  `SCRIBE_VERSION=0.6.13` to stay on the previous image.
- Repositioned the documentation to lead with capabilities, use
  cases, and the flexible topology rather than a bare quickstart:
  the root `README.md` now opens with a capabilities matrix and the
  supported use cases, linking out to the new topology and
  integration-testing guides. Also refreshed stale version and
  topology references across the docs and skills.

### Removed

- Stop publishing `Peaceful.Canton.Localnet.Testing` to the GitHub
  Packages NuGet feed on tag push — nuget.org (via `publish.yaml`,
  triggered on GitHub Release publish) is now the sole NuGet
  distribution channel. The GitHub Packages push had been failing
  on an org-level billing/storage quota, and no downstream consumer
  restored from that feed; all previously published versions were
  removed from GitHub Packages.

### Fixed

- Multi-synchronizer bring-up (`MULTI_SYNC=true make up`) no longer
  fails at the `multi-sync-startup` container. `app-synchronizer.sc`
  referenced `ParticipantTopologyFeatureFlag` without importing it,
  so the Canton console rejected the whole script with
  `not found: value ParticipantTopologyFeatureFlag` /
  `Compilation Failed` before any statement ran — meaning the
  synchronizer bootstrap itself never executed and the multi-sync
  profile could not start at all. Added the missing
  `com.digitalasset.canton.topology.transaction.SynchronizerTrustCertificate.ParticipantTopologyFeatureFlag`
  import. The enum value `EnableMultiSynchronizer` was already
  correct; only the enclosing object was out of scope.

## [0.6.13-1.preview.1] - 2026-07-21

### Changed

- Upgrade the vendored Splice / Canton LocalNet from 0.6.11 to 0.6.13,
  pinned to upstream `hyperledger-labs/splice`
  `52ccdd6841f3eda11fe86313e8cdf9540efedfb7` in `compose/splice.sha`
  and `compose/links.csv`; `SPLICE_VERSION=0.6.13` in
  `compose/.env.defaults` drives the `canton`/`splice-app` image tags.
  Upstream made no changes to `cluster/compose/localnet` between the two
  tags (0.6.12 skipped as an intermediate step) — the BASE and THEIRS
  trees are byte-identical, so the three-way merge left every shared file
  "upstream unchanged", making this a pure version-pin bump. The
  `POSTGRES_VERSION=17` / `NGINX_VERSION=1.30.0` pins and the per-slot
  `env/` wiring are untouched. C# package version bumped to `0.6.13-1`.

## [0.6.11-1.preview.1] - 2026-07-07

### Added

- Multi-sync bring-up (`MULTI_SYNC=true`) now proposes the Canton
  `EnableMultiSynchronizer` participant feature flag for the `a`/`b`/`d`
  validators on every synchronizer they're connected to, so downstream
  reassignment conformance tests run instead of skipping on the
  feature-flag-off guard. Single-sync bring-up is unaffected — the bootstrap
  script this lives in only ever runs under `--multi-sync`.

### Changed

- Upgrade the vendored Splice / Canton LocalNet from 0.6.10 to 0.6.11,
  pinned to upstream `hyperledger-labs/splice`
  `fd93f86ac42ce3a08985dcd0baae530b4f235f60` in `compose/splice.sha`
  and `compose/links.csv`; `SPLICE_VERSION=0.6.11` in
  `compose/.env.defaults` drives the `canton`/`splice-app` image tags.
  Upstream made no changes to `cluster/compose/localnet` between the two
  tags — the BASE and THEIRS trees are byte-identical, so the three-way
  merge left every shared file "upstream unchanged" — making this a pure
  version-pin bump. The `POSTGRES_VERSION=17` / `NGINX_VERSION=1.30.0`
  pins and the per-slot `env/` wiring are untouched. C# package version
  bumped to `0.6.11-1`.

### Fixed

- The baked-in splice-onboarding `upload_dar` helper now discovers the
  connected synchronizers via `GET /v2/state/connected-synchronizers` and vets
  each DAR per synchronizer (`POST /v2/packages?synchronizerId=<id>`), instead
  of a bare upload that Canton could no longer autodetect once the
  multi-synchronizer profile connects a validator to two synchronizers
  (`PACKAGE_SERVICE_CANNOT_AUTODETECT_SYNCHRONIZER`). Synchronizer ids are
  discovered at run time because they are not stable across a localnet down/up,
  and re-uploads stay idempotent (`KNOWN_PACKAGE_VERSION` is treated as
  success).
- Pin `modules.obs`/`modules.pqs` off via a repo-root `canton-localnet.yaml` so
  bare `canton-localnet up` (CI's invocation) matches `make up` parity instead
  of falling through to `yamlconfig.Defaults()` (obs+pqs on), which
  overcommitted the CI runner and caused intermittent
  `integration (compose stack)` failures.

## [0.6.10-1.preview.1] - 2026-07-03

### Added

- Multi-synchronizer profile: `canton-localnet up --multi-sync` (and `MULTI_SYNC=true make up`) brings up Splice's `app-synchronizer`; `a`/`b`/`d` validators connect to both synchronizers. `wait-ready --synchronizers 2` gates on the connection count. Fixtures (C# + Go) gain `GetConnectedSynchronizers`/`GetAppSynchronizerId` to discover the second synchronizer id. Local/CI only.

### Changed

- **BREAKING (Make toggles):** the `RES`, `PQS`, and `OBS` make
  variables now take `true` / `false` instead of `on` / `off`, for
  consistency with the new `MULTI_SYNC` toggle. Callers of `make up`
  passing `RES=on` / `PQS=on` / `OBS=on` (or `=off`) must switch to
  `=true` / `=false`.
- Upgrade the vendored Splice / Canton LocalNet from 0.6.9 to 0.6.10,
  pinned to upstream `hyperledger-labs/splice`
  `63cfb340ce0f8f254386d2d5df58905d695de902` in `compose/splice.sha`
  and `compose/links.csv`; `SPLICE_VERSION=0.6.10` in
  `compose/.env.defaults` drives the `canton`/`splice-app` image tags.
  Merged as a three-way merge that preserves this repo's 5-validator
  topology, the `POSTGRES_VERSION=17` / `NGINX_VERSION=1.30.0` pins, and
  the per-slot `env/` wiring. One upstream functional change carried
  over: postgres now initializes with `--data-checksums`. The
  PQS `SCRIBE_VERSION` (0.6.13) is an independent pin and is left
  unchanged. C# package version bumped to `0.6.10-1`.

### Fixed

- The `c-validator-1` console failed to start: its `entrypoint.sh`
  never exported `C_VALIDATOR_1_VALIDATOR_USER_TOKEN`, which the
  console config already references, so the unresolved variable
  aborted bring-up with a substitution error. The token is now
  exported like the other slots'.
- The `sv-validator-1` console keyed its remote participant under `sv`
  in `app-auth.conf` while `app.conf` (and every other validator) used
  `sv-validator-1`, so console commands failed with
  `Key not found: admin-api/ledger-api`. Both files now agree on
  `sv-validator-1`.

## [0.6.9-1.preview.1] - 2026-06-24

Preview of `0.6.9-1` (NuGet `0.6.9.1-preview.1`, opt-in prerelease) — the
Splice 0.6.9 LocalNet upgrade and the all-five-validator default.

### Changed

- Default LocalNet topology now runs all five validators (`sv`, `a`, `b`,
  `c`, `d`). Previously `c-validator-1` defaulted off; its
  `C_VALIDATOR_1_PROFILE` default in `compose/modules/localnet/compose.env`
  flips from `off` to `on`, so `make up` (and the CLI `canton-localnet up`,
  which already enabled all five) now agree on a full-fidelity local
  default. The shared Hetzner VM deployment runs a reduced `sv + a + b` set
  — `terraform/hetzner/templates/cloud-init.yaml.tftpl` exports
  `C_VALIDATOR_1_PROFILE=off` and `D_VALIDATOR_1_PROFILE=off` before
  `make up`, since `c` and `d` are not exercised by CI integration tests and
  dropping them saves resources on the billing box.
- Bump the `go-ci.yaml` reusable workflow pin from `@v1` to `@v2`. The `@v1`
  reusable carried a broken `sudo chown` coverage step that failed on
  self-hosted Hetzner runners (`sudo: a password is required`), breaking Go CI;
  the fix shipped in `@v2` (peacefulstudio/github-actions#29). The go-ci input
  contract is unchanged between v1 and v2, so this is a non-breaking repoint.
- Upgrade the vendored Splice / Canton LocalNet from 0.6.5 to 0.6.9,
  pinned to upstream `hyperledger-labs/splice`
  `bc6a3587e7ea94230ba0c36c638945282c52b304` in `compose/splice.sha`
  and `compose/links.csv`; `SPLICE_VERSION=0.6.9` in
  `compose/.env.defaults` drives the `canton`/`splice-app` image tags.
  Merged as a three-way merge that preserves this repo's 5-validator
  topology, the `POSTGRES_VERSION=17` / `NGINX_VERSION=1.30.0` pins, and
  the per-slot `env/` wiring. Two upstream functional changes carried
  over: the splice container health check switched from `curl -f` to
  `wget --no-verbose --tries=1 --spider`, and `domain-migration-id`
  (`${?MIGRATION_ID}`) was dropped from `conf/splice/app.conf`. The
  PQS `SCRIBE_VERSION` (0.6.13) is an independent pin and is left
  unchanged. C# package version bumped to `0.6.9-1`.

## [0.6.5-3.preview.1] - 2026-06-14

Preview of `0.6.5.3` (NuGet `0.6.5.3-preview.1`, opt-in prerelease) and
the first published build to carry the changes below — the `0.6.5-3`
final was drafted but never pushed to nuget.org.

### Added

- Embed the Peaceful Studio package icon and NuGet `PackageTags`
  (`canton`, `localnet`, `splice`, `daml`, `xunit`, …) so the package
  presents with branding and is discoverable on nuget.org.
- Preview release lane: `v<X.Y.Z>-<N>.<label>` tags map to NuGet
  prereleases (`v0.6.5-3.preview.1` → `0.6.5.3-preview.1`).

### Fixed

- `DarUploader.UploadAsync` transparently retries a transient
  `503 Service Unavailable` from `POST /v2/packages` with bounded
  exponential backoff (6 attempts, 1s base capped at 16s), tunable via
  the new optional `DarUploaderRetryOptions` parameter; `2xx` and the
  idempotent `400 KNOWN_PACKAGE_VERSION` outcome are unchanged, other
  failures (`401`/`403`) still fail fast.
- NuGet publish no longer fails at the test step — dropped the legacy
  VSTest `--filter` flag that Microsoft.Testing.Platform rejects.

## [0.6.5-3] - 2026-06-13

### Added

- Embed the Peaceful Studio package icon and NuGet `PackageTags`
  (`canton`, `localnet`, `splice`, `daml`, `xunit`, …) in
  `Peaceful.Canton.Localnet.Testing`, completing the
  `dotnet-extensions` packaging baseline so the package presents with
  branding and is discoverable on nuget.org.

### Fixed

- `DarUploader.UploadAsync` now transparently retries a transient
  `503 Service Unavailable` from `POST /v2/packages` with bounded
  exponential backoff (6 attempts, 1s base delay capped at 16s),
  fixing intermittent integration-suite failures on slow CI runners
  where the package service is still warming up on the first ledger
  call. Retry behaviour is tunable via the new optional
  `DarUploaderRetryOptions` constructor parameter; `2xx` success and
  the idempotent `400 KNOWN_PACKAGE_VERSION` outcome are unchanged, and
  all other failures (e.g. `401`/`403`) still fail fast with no retry.

## [0.6.5-2] - 2026-06-10

### Added

- Publish `Peaceful.Canton.Localnet.Testing` to nuget.org whenever a
  GitHub Release is published, as a stable four-part version mapped
  from the tag (`v0.6.5-1` → `0.6.5.1`) so plain `dotnet add package`
  resolves it without `--prerelease`. GitHub Packages keeps the
  tag-verbatim prerelease version (`0.6.5-1`).

## [0.6.5-1] - 2026-06-06

### Added

- `canton-localnet auth token --slot {sv|a|b|c|d}` and
  `canton-localnet info --slot X [--json] [--offline]` CLI commands.
  The `auth token` command mints a participant-admin bearer —
  OAuth2 `client_credentials` against Keycloak for a/b/c/d, self-signed
  HS256 against the LocalNet shared secret for sv. The `info` command
  prints the slot's ports, Keycloak realm, audience, token URLs (host
  and internal), and — when LocalNet is reachable — `participant_id`,
  `participant_namespace`, and `validator_primary_party`. Together the
  two commands let downstream scripts (e.g. a consumer's
  `allocate-parties-localnet.sh`) stop hardcoding realm names, client
  ids, client secrets, or the `<prefix>975` port scheme. Secrets are
  resolved from `compose/modules/keycloak/env/<slot>/on/oauth2.env` by
  default so rotations in this repo flow to consumers automatically;
  per-slot env-var overrides (ADR-0003 names) win when set.
- Per-realm onboarding service-account client (`{slot}-onboarding`) on
  each user-facing validator realm (`AValidator1`, `BValidator1`,
  `CValidator1`, `DValidator1`), with `realm-management` client roles
  `manage-users`, `view-users`, `query-users` scoped to its realm only.
  Removes the need for master-realm `admin/admin` admin in
  downstream user-creation flows (sign-up UI, integration test
  seeders). Dev secrets are surfaced via
  `AUTH_{SLOT}_ONBOARDING_CLIENT_ID` and
  `AUTH_{SLOT}_ONBOARDING_CLIENT_SECRET` in
  `compose/modules/keycloak/env/{slot}/on/oauth2.env` and
  `compose/modules/localnet/env/{slot}-auth-on.env`.
- Restart-survival acceptance test for the onboarding clients
  (`tests/acceptance/restart-survival.sh` + `make test-restart-survival`)
  that seeds a sentinel user via each slot's `{slot}-onboarding`
  client, drives a `canton-localnet down && canton-localnet up` cycle
  (volumes preserved), and re-verifies the sentinel survives — wired
  into the `warm-restart` CI scenario in
  `.github/workflows/integration-tests.yaml`.
- Hetzner Cloud LocalNet VM Terraform module (`terraform/hetzner/`):
  a part-time CCX33 server gated by `server_enabled`, brought up
  on weekday mornings and deleted each evening (delete-not-poweroff) by
  `.github/workflows/hetzner-localnet-schedule.yaml`. Ledger state
  persists on a retained ext4 volume (Docker `data-root` relocated onto
  it) behind a retained primary IP across the nightly recreate. A
  `LOCALNET_PAUSED` repo variable forces the VM down for holds.
- Keyless CI Terraform-state access via AWS OIDC
  (`terraform/github-oidc/`): an IAM role whose trust policy is
  scoped to this repo's `dev` branch and `localnet-infra` GitHub
  environment, replacing long-lived AWS keys in CI.

### Changed

- `EndpointDiscovery` now orders `LocalnetProfile` as sv, a, b, c, d
  across the enum and every `switch`, and the sv-validator-1 slot no
  longer ships fabricated OAuth2 defaults. Its default token URL and
  client id join its (already default-less) client secret as required
  env — no Keycloak realm is provisioned for the SV slot (the keycloak
  module ships realms for a/b/c/d only), so the previous `sv-validator`
  client id and `sv-validator-1` realm token URL pointed at endpoints
  that do not exist. `Resolve`/`ResolveForSlot` for the SV slot now
  throw a clear "set
  `CANTON_LOCALNET_SV_VALIDATOR_1_{TOKEN_URL,CLIENT_ID,CLIENT_SECRET}`"
  error instead of returning unusable defaults that 404 at token time.
  `IsSlotAvailable`/`IsLocalnetAvailable` now also require the SV token
  URL before reporting the SV slot available, keeping the availability
  gate in lock-step with what `Resolve` can resolve so a gated SV
  integration test skips cleanly instead of throwing. The a/b/c/d
  defaults are unchanged.
- **BREAKING (AWS Terraform root module):** the `terraform/` AWS stack
  is now self-contained — it clones `canton-localnet` and runs `make up`
  directly instead of invoking a consumer repo's `install.sh`/`deploy.sh`.
  The `consumer_repo` / `github_token` / `localnet_branch`
  variables are replaced by `repo_url` / `repo_ref` / `repo_token`;
  update any `.tfvars` accordingly.

- DAR-upload integration tests run for the first time in CI.
  Both Go and C# fixtures self-skip the DAR-upload portion on empty
  `CANTON_LOCALNET_TEST_DAR_PATH` for local-dev ergonomics, and the
  workflow previously tried to extract a DAR at CI time via
  `docker cp` from the splice-onboarding container — but that
  container has never carried DARs in this stack (built from
  `alpine + jwt-cli + jq + curl + bash`; see
  `compose/modules/splice-onboarding/docker/Dockerfile`), and neither
  does the `canton` container at our current `IMAGE_TAG=0.6.2`
  (`/canton/dars` does not exist on its filesystem; the bundled DARs
  appear to be embedded inside the Canton jar). The extract step
  therefore always hit a `::warning::no DAR files inside container …`
  branch and `exit 0`'d, keeping CI green on a permanent silent skip
  ever since the step was introduced. Replace the extraction with a
  CI-time `daml build` of a 5-line `Noop.daml` under `testdata/noop/`
  using the same Daml SDK (3.4.11) the rest of the Peaceful Studio
  stack uses, so the produced DAR is guaranteed to be within Canton
  0.6.2's accepted Daml-LF range (2.1..2.2). The SDK install is
  cached under `~/.daml` so subsequent runs incur only the build cost
  (~1s). The Go and C# integration steps now read the freshly built
  DAR via `${{ steps.build-dar.outputs.dar_path }}`, exercising
  `UploadDar` / `UploadDarAsync` end-to-end. No binary DAR is
  vendored in-tree.

- `Peaceful.Canton.Localnet.Testing` NuGet packaging now conforms with
  the `peacefulstudio/dotnet-extensions` baseline: the package embeds
  its README (`PackageReadmeFile`, fixing the missing-readme pack
  warning), ships a `.snupkg` symbol package with Source Link
  (`Microsoft.SourceLink.GitHub`, `EmbedUntrackedSources`,
  `PublishRepositoryUrl`), pins `AssemblyVersion`/`FileVersion`, and
  packs to `output/nuget`. Prepares the package for publication to
  nuget.org via the shared `csharp-publish-public.yaml` workflow.

### Fixed

- `canton-localnet up` no longer aborts with `dependency failed to
  start: container splice is unhealthy` when splice is merely slow to
  pass its `readyz` healthcheck on a loaded runner. Bumped the splice
  healthcheck `start_period` from `30s` to `600s` in
  `compose/modules/localnet/compose.yaml`. While a container's health
  status is `starting`, Compose's `up` dependency-waiter keeps waiting;
  once `start_period` elapses, the first failing probe flips the status
  to `unhealthy` and the waiter aborts the dependents (`nginx`,
  `splice-onboarding`), exiting 1 before the generous `wait-ready`
  step ever runs. The previous `30s` window was far shorter than
  splice's real readiness time (CI budgets 600s per validator), so the
  gate tripped intermittently. The high `retries: 1000` is unchanged;
  a genuine container crash still surfaces immediately because the
  waiter errors on an exited container. This removes the need for the
  consumer-side bring-up retry that papered over the race.
- Right-sized canton / splice JVM heaps and missing PQS caps for the
  full 5-validator topology. The `canton` and `splice` JVMs each
  host every enabled slot's participant / validator app, so heap
  pressure scales linearly with slot count. Previous values (canton
  `-Xmx2560m` / `mem_limit 4g`, splice `-Xmx2560m` / `mem_limit 3g`)
  predated the c-/d-validator additions and OOM-killed the splice
  container on cold start (exit 137) and accumulated `RestartCount`
  on the canton container at idle on a 5-slot stack. New values
  (canton `-Xmx4g` / `mem_limit 5g`, splice `-Xmx3g` / `mem_limit 4g`)
  follow the rule of thumb "~+500 MB/validator for splice across the
  range and for canton up to 3 slots, ~+750 MB/validator for canton
  above 3 slots" now documented inline in
  `compose/modules/localnet/resource-constraints.yaml` and in the new
  "Resource sizing" section of `CONTEXT.md` (with a Docker Desktop
  allocation table per topology, flagged as estimates pending a
  live-bring-up validation). Also adds the missing `pqs-sv-validator-1`
  cap to `compose/modules/pqs/resource-constraints.yaml` (a/b/c had
  blocks, sv ran uncapped) — `pqs-d-validator-1` is intentionally
  skipped because no PQS service for slot `d` exists in
  `compose/modules/pqs/compose.yaml` today. Bumps `postgres-metrics`
  `mem_limit` from `32mb` to `96mb` in
  `compose/modules/observability/compose.yaml` (idle was ~65% of
  32 MiB; would OOM under load). The CLI stale-observability-container
  guard from the same investigation is deferred to a follow-up issue.
- Scribe (PQS) image pin bumped from `0.6.11` to `0.6.13` in
  `compose/modules/pqs/compose.env`. Scribe `0.6.11` crash-loops on
  any participant carrying a Daml LF 2.2 package with
  `java.util.NoSuchElementException: key not found: LanguageMinorVersion(2)`,
  which surfaced as `pqs-a-validator-1` failing to start once Splice's
  own onboarding wrote LF 2.2 events into the ledger stream. The
  override is still honoured (`SCRIBE_VERSION=… canton-localnet up`),
  so downstream consumers can pin back if needed.

### Security

- Scope the CI Terraform-state OIDC role to a single branch and
  environment: the trust policy now requires the `aud`, `sub`
  (`…:environment:localnet-infra`), and `ref` (`refs/heads/dev`) claims
  together, replacing a `repo:…:*` wildcard, and the state-access policy
  is scoped to the Hetzner key prefix rather than the whole bucket.
- Pass the repo clone token via a per-invocation
  `git -c http.extraHeader=…` on both the AWS and Hetzner provisioners
  instead of embedding it in the clone URL; the token is never
  written to `.git/config` or the boot log.

## [0.6.2-4] - 2026-05-16

### Breaking

- **Slot rename — `sv` → `sv-validator-1`, `app-provider` → `a-validator-1`,
  `app-user` → `b-validator-1`**. The rename applies to every form
  of the identifier across the artifact:
  - **Kebab / lowercase** (compose profile names, file paths under
    `compose/modules/localnet/conf/{canton,splice,console}/<slot>/`,
    service / container names like `wallet-web-ui-<slot>` /
    `ans-web-ui-<slot>` / `pqs-<slot>`, Keycloak client IDs like
    `app-provider-validator` → `a-validator-1-validator`).
  - **SCREAMING_SNAKE** (env var prefixes): `APP_PROVIDER_PARTY_HINT` →
    `A_VALIDATOR_1_PARTY_HINT`; `APP_USER_PARTY_HINT` →
    `B_VALIDATOR_1_PARTY_HINT`; `SV_PROFILE` → `SV_VALIDATOR_1_PROFILE`;
    `APP_PROVIDER_PROFILE` → `A_VALIDATOR_1_PROFILE`;
    `APP_USER_PROFILE` → `B_VALIDATOR_1_PROFILE`;
    `AUTH_APP_PROVIDER_*` → `AUTH_A_VALIDATOR_1_*`;
    `AUTH_APP_USER_*` → `AUTH_B_VALIDATOR_1_*`;
    `AUTH_SV_*` → `AUTH_SV_VALIDATOR_1_*`;
    `CANTON_LOCALNET_APP_PROVIDER_*` → `CANTON_LOCALNET_A_VALIDATOR_1_*`;
    `CANTON_LOCALNET_APP_USER_*` → `CANTON_LOCALNET_B_VALIDATOR_1_*`;
    `CANTON_LOCALNET_SV_*` → `CANTON_LOCALNET_SV_VALIDATOR_1_*`;
    `PQS_APP_PROVIDER_PROFILE` → `PQS_A_VALIDATOR_1_PROFILE`;
    `PQS_APP_USER_PROFILE` → `PQS_B_VALIDATOR_1_PROFILE`;
    `PQS_SV_PROFILE` → `PQS_SV_VALIDATOR_1_PROFILE`.
  - **PascalCase** (Keycloak realm names): `AppProvider` → `AValidator1`;
    `AppUser` → `BValidator1`. C# enum `LocalnetProfile.AppProvider` →
    `LocalnetProfile.AValidator1`; `LocalnetProfile.AppUser` →
    `LocalnetProfile.BValidator1`; `LocalnetProfile.Sv` →
    `LocalnetProfile.SvValidator1`.
  - **Go** (`Role` constants in `go/fixture`): `RoleAppProvider` →
    `RoleAValidator1`; `RoleAppUser` → `RoleBValidator1`; `RoleSV` →
    `RoleSvValidator1`.
  - **CLI** (compose profile names emitted by `cli/internal/compose`):
    `--profile app-provider` → `--profile a-validator-1`;
    `--profile app-user` → `--profile b-validator-1`;
    `--profile sv` → `--profile sv-validator-1`;
    `--profile pqs-app-provider` → `--profile pqs-a-validator-1`.
- **5-digit port scheme** (ADR-0002). Host-exposed ports follow a
  two-digit prefix per slot (`sv-validator-1`=10, `a-validator-1`=11,
  `b-validator-1`=12) plus the existing 3-digit suffix:
  - Participant ledger API: `3901`/`2901`/`4901` →
    `11901`/`12901`/`10901`.
  - Participant admin API: `3902`/`2902`/`4902` →
    `11902`/`12902`/`10902`.
  - Participant JSON API: `3975`/`2975`/`4975` →
    `11975`/`12975`/`10975`.
  - Splice validator admin: `3903`/`2903`/`4903` →
    `11903`/`12903`/`10903`.
  - UIs: `3000`/`2000`/`4000` → `11000`/`12000`/`10000`.
  - Canton-internal ports (5008 sequencer, 5009 mediator, 5012 scan,
    etc.) are unchanged.
- New foundational docs ship with this release: `CONTEXT.md` (domain
  glossary), architecture decision records, and
  `docs/public/MIGRATION.md` (terse before/after table for consumer
  migration).

### Added

- `.github/workflows/integration-tests.yaml` — end-to-end CI
  integration test for the 5-slot topology. Three scenarios run in
  parallel on `ubuntu-latest`: `5-healthy-validators` brings up the
  default stack and polls `/readyz` on every validator's JSON Ledger API
  (`sv`/`a`/`b`/`c`/`d` at port prefixes 10/11/12/13/14);
  `3-healthy-validators` writes a `canton-localnet.yaml` setting
  `c-validator-1.enabled: false` and `d-validator-1.enabled: false`,
  runs `canton-localnet up`, then asserts no `c-validator-1` /
  `d-validator-1` container is running while `sv` / `a` / `b` reach
  `/readyz`; `warm-restart` runs `canton-localnet down` (preserving
  volumes) followed by `canton-localnet up` to re-attach to existing
  state — the regression test for the splice restart-loop diagnostic.
  The initial bring-up is wrapped in one retry to absorb the splice
  SV-validator bootstrap race on slow runners (capturing diagnostics
  before the retry); the warm-restart step itself is single-shot
  because it IS the test signal. Each scenario tears down with
  `--volumes` on completion and uploads `docker ps` + compose logs as
  an artifact on failure.
- Multi-validator fixture API. `LocalnetFixture.Validator(slot)`
  (C#) and `Fixture.Validator(role)` (Go) return a per-slot view
  exposing the same deep modules (admin client, DAR uploader, party
  allocator, user builder) scoped to a single validator slot. Tests
  that span multiple validators — e.g. allocate a party on
  `a-validator-1`, observe it on `b-validator-1` — no longer have to
  juggle separate top-level fixtures. The first call for each slot
  resolves endpoints and builds scoped clients; repeat calls return
  the cached instance. Passing the fixture's default slot reuses the
  fixture's root clients so the two surfaces stay consistent. C# also
  exposes `LocalnetFixture.KnownSlots()` and Go exposes
  `fixture.KnownRoles()` returning the canonical five slots in stable
  order (sv, a, b, c, d).
- Validator slot `d-validator-1` at port prefix 14.
- Validator slot `c-validator-1` at port prefix 13
- `canton-localnet.yaml` consumer config (preview-1, unstable) —
  walk-up discovery and env translation. The CLI walks up from
  the working directory looking for a `canton-localnet.yaml` (matching
  `git` / `docker compose` / `kubectl` semantics), or accepts an
  explicit `--config <path>`. With no file found anywhere, the CLI
  falls back to built-in defaults (all five slots enabled, obs + pqs
  on, party hints equal to slot names). Partial configs merge over
  the defaults; references to unknown slots are a hard error. The
  parser emits env vars (`<SLOT>_PROFILE`, `<SLOT>_PARTY_HINT`,
  `<SLOT>_OAUTH_CLIENT_ID`, `<SLOT>_OAUTH_CLIENT_SECRET`,
  `OBS_PROFILE`, `PQS_PROFILE`) that the existing compose pipeline
  already consumes. Schema documented in
  `docs/public/canton-localnet-yaml-schema.md`.

### Changed

- CI cost-reduction batch (this PR). Seven changes shipped together to
  cut GitHub Actions consumption ~50% without changing CI infrastructure:
  (1) every PR workflow (`integration-tests.yaml`, `cli.yml`,
  `go-fixture.yaml`, `csharp.yml`, `go-ci.yaml`, `terraform-ci.yaml`)
  now declares
  `concurrency.group: ${{ github.workflow }}-${{ github.ref }}` with
  `cancel-in-progress: true`, so superseded push/PR runs cancel
  immediately instead of finishing in parallel. (2) `go-fixture.yaml`'s
  unit job drops macOS on PRs via a `fromJSON(github.event_name ==
  'push' && '["ubuntu-latest","macos-latest"]' || '["ubuntu-latest"]')`
  matrix expression. (3) `cli.yml`'s `build` job applies the same
  conditional matrix. (4) `csharp.yml` passes the same conditional
  expression for `os-list` to the reusable
  `peacefulstudio/github-actions` csharp-ci workflow, so PRs run only
  ubuntu while `push` to dev still exercises ubuntu/macos/windows.
  (5) New consolidated `.github/workflows/compose-integration.yaml`
  boots LocalNet once and runs the CLI `wait-ready` probe, the Go
  `-tags integration` tests, and the C# `Category=Integration` xUnit
  run sequentially against the same stack, replacing three duplicate
  "boot + smoke" jobs in `cli.yml` (`integration-up-wait-ready`),
  `go-fixture.yaml` (`integration`), and `csharp.yml` (`integration`).
  Path filters in those three workflows now scope to their own
  source — `cli/**`, `go/fixture/**`, `csharp/**` — so `compose/**`
  changes no longer fan out to every per-language workflow.
  (6) `integration-tests.yaml` gains a `setup` job that emits a JSON
  scenario list consumed by the `scenario` job's matrix via
  `fromJSON(needs.setup.outputs.scenarios)`. On `push` to dev or PRs
  carrying the `ci:full` label all 5 scenarios run; PRs without the
  label default to just `5-healthy-validators`. (7) The same `setup`
  job uses `dorny/paths-filter@v3` (SHA-pinned) to layer in extra
  scenarios on PRs: `observability-on` / `observability-off` when
  `compose/modules/observability/**` changes; `3-healthy-validators`
  and `warm-restart` when `cli/**` / `compose/**` / `Makefile`
  changes. The basic `5-healthy-validators` still runs on every
  triggering event.
- Docs refresh for the 5-validator topology and YAML config layer
  (this PR). `README.md`'s JSON Ledger API port table now lists all
  five slots (`sv`, `a`, `b`, `c`, `d`); the `vm tunnel` line spells
  out which service each forwarded port belongs to and notes that the
  default port set lags ADR-0002's 5-digit renumbering for legacy
  tunnel-script compatibility. The Go and C# fixture READMEs gain
  entries for the `c-validator-1` and `d-validator-1` env vars and
  explicitly frame fixture env vars as the test-config layer distinct
  from `canton-localnet.yaml`. `CONTEXT.md` no longer describes the
  5-slot topology as "next iteration", and `docs/public/MIGRATION.md`
  calls out that `c`/`d` are new slots without a "before" form. The
  README YAML example and the `docs/public/canton-localnet-yaml-schema.md`
  example
  both have their `clientId` updated from the legacy
  `app-provider-validator` to `a-validator-1-validator` (the latter
  caught in pre-flight review — the schema-doc example would have
  produced auth failures for any user copy-pasting it, since no
  `app-provider-validator` client exists in the Keycloak realm).
  `csharp/README.md`'s `CANTON_LOCALNET_TOKEN_URL` row and
  `go/fixture/README.md`'s `CANTON_LOCALNET_SV_VALIDATOR_1_CLIENT_SECRET`
  row both now explain that the `SvValidator1` / `RoleSvValidator1`
  profile derives a `realms/sv-validator-1` URL but no SV realm is
  currently imported into Keycloak (only A/B/C/D realms ship), so the
  URL 404s at runtime — users must either override
  `CANTON_LOCALNET_TOKEN_URL` (C#) or supply an SV realm import.
  `CONTRIBUTING.md` Go version updated to match the current `go.mod`
  pins (fixture 1.23+, CLI 1.26+).
- Consolidated `.github/workflows/compose-ci.yaml` into
  `.github/workflows/integration-tests.yaml` as new
  `observability-on` / `observability-off` scenarios and deleted the
  standalone `compose-ci.yaml`. The same one-shot bring-up retry
  that rescued the `warm-restart` scenario now wraps every initial
  `make up` / `canton-localnet up` invocation across
  `integration-tests.yaml` and `cli.yml`, absorbing the splice
  SV-validator bootstrap race on slow runners. The `cli.yml` `smoke
  (up + wait-ready + down)` job is renamed to
  `integration-up-wait-ready` and its diagnostics artifact follows
  suit (`smoke-diagnostics` → `integration-up-wait-ready-diagnostics`).

### Fixed

- `cli/internal/tunnel/tunnel.go` package and `DefaultPorts`
  doc-comments updated: port `8082` is the Keycloak (`nginx-keycloak`)
  endpoint, not a "validator wallet UI"; `7575` is now described as
  the in-container Splice JSON Ledger API port with a cross-reference
  to the host-side `11975` under ADR-0002. The default port set value
  (`[11901, 7575, 8082]`) is unchanged — `vm tunnel`'s defaults still
  mirror the legacy `tunnel.sh` scripts in downstream consumers and
  `terraform-provider-canton`; only the doc-comments describing the
  set were stale.
- `LocalnetFixture_returns_distinct_participant_ids_per_validator_slot`
  (C#) now gates on a new `EndpointDiscovery.IsSlotAvailable(profile)`
  helper for both a-validator-1 and b-validator-1 (was: only the default
  profile via `IsLocalnetAvailable()`), so the test skips cleanly when
  the b-validator side of the stack isn't reachable instead of failing
  noisily. Matches the Go counterpart's per-slot `skipIfStackUnreachable`
  gating. The `SkipMessage` constant is refreshed to mention the per-slot
  `CANTON_LOCALNET_<SLOT>_*` variable shape alongside the legacy globals.
- Multi-validator fixture routing. `LocalnetFixture.Validator(slot)`
  (C#) and `Fixture.Validator(role)` (Go) now route per-slot endpoints
  through a slot-namespaced discovery surface — every override variable is
  prefixed with the canonical slot (`CANTON_LOCALNET_A_VALIDATOR_1_*`,
  `CANTON_LOCALNET_B_VALIDATOR_1_*`, etc.) and defaults derive from the
  slot's two-digit port prefix (ADR-0002). The C# bug was that
  `EndpointDiscovery.Resolve(profile)` read the legacy un-namespaced globals
  (`CANTON_LOCALNET_JSON_API_URL`, `CANTON_LOCALNET_CLIENT_ID`,
  `CANTON_LOCALNET_CLIENT_SECRET`, …) regardless of which profile it was
  resolving, so when integration CI set those to a-validator-1's endpoints
  every per-slot view collapsed onto a-validator-1 and
  `Validator("a-validator-1").GetParticipantIdAsync()` ==
  `Validator("b-validator-1").GetParticipantIdAsync()`. Fix: a new
  `EndpointDiscovery.ResolveForSlot(profile)` ignores those legacy globals
  entirely; `LocalnetFixture.BuildValidator(non-default-slot)` calls it
  instead of `Resolve`. Legacy globals still apply to the fixture's selected
  default profile (single-validator consumers see no behaviour change).
  The Go side never had this bug — its `EndpointDiscovery.For` already used
  per-slot env vars exclusively — but `TestSmoke_MultiValidator_GetParticipantIdPerSlot`
  is upgraded to assert `participantId(a) != participantId(b)` so a
  regression at that layer would also fail CI. Discovery shape decision
  recorded in an architecture decision record;
  the previously-skipped
  `LocalnetFixture_returns_distinct_participant_ids_per_validator_slot`
  smoke test is re-enabled.
- `.github/workflows/csharp.yml` now references the
  `peacefulstudio/github-actions` reusable CSharp CI workflow at
  `@v1` instead of an unreachable 40-char SHA pin. The pinned commit
  was no longer reachable from a branch in the action repo, so
  GitHub Actions failed every csharp run with "workflow was not
  found" before any job dispatched. Matches the repo convention
  already used by `go-ci.yaml` and `claude.yaml` (mutable major tag
  for first-party actions; SHA pinning is retained for third-party
  step actions where supply-chain risk is real).
- `canton-localnet up` now honours the YAML config's per-slot
  `enabled` flag. The CLI's compose pipeline previously
  hardcoded the `sv`/`a`/`b`/`d` profile list and gated `c` on a
  `C_VALIDATOR_1_PROFILE=on` env var, so `canton-localnet.yaml`
  disabling `c-validator-1` or `d-validator-1` had no effect on which
  containers came up. `compose.Options` now carries an
  `EnabledSlots []string` that the CLI populates from
  `yamlconfig.Config.EnabledSlots()`; `compose.Build` emits one
  `--profile <slot>` per enabled slot (sv is always added). The
  `pqs-c-validator-1` profile follows c's enablement uniformly — no
  more env-var indirection.
- Top-level `Makefile` `PROFILES` list now includes
  `--profile c-validator-1`. An earlier change introduced the
  `c-validator-1` compose profile but did not update the Makefile's
  hardcoded profile list, so `make up` silently omitted the
  c-validator stack. Surfaced by the new 5-validator integration test.
- `cli/internal/health.WaitReady` now preserves the last observed HTTP
  status in its timeout error even when a later probe ends in a
  transport error (e.g. context-deadline-exceeded as the overall
  budget expires). Previously the most recent probe's error
  unconditionally overwrote the diagnostic, so seeing a 503 followed
  by a deadline-exceeded would report only the deadline. Also
  de-flaked `TestWaitReadyTimeout` on macOS-arm64, where this race
  was reliably reproducible.

### Notes

- The `canton-localnet.yaml` schema (`schemaVersion: preview-1`) is
  **preview / unstable** until compose codegen lands (per the
  recorded architecture decision). Breaking
  schema changes are allowed in this window and will be called out
  in subsequent CHANGELOG entries.

## [0.6.2-3] - 2026-05-14

### Fixed

- Removed unused `xunit.v3` PackageReference from
  `Peaceful.Canton.Localnet.Testing.csproj` (it was unused in the
  library source and leaked as a transitive runtime dependency on
  the published nupkg, causing
  `CS0433 The type 'Assert' exists in both 'xunit.assert' and 'xunit.v3.assert'`
  in consumer projects pinned to xunit v2). Discovered while wiring
  the package into a consumer test suite, which uses xunit 2.
  (This section is reconstructed retroactively in v0.6.2-4 — the
  promotion step was skipped at `v0.6.2-3` tag time, so the bullet
  sat in `[Unreleased]` and was extracted into the GitHub Release
  body for `v0.6.2-3` as-is.)

## [0.6.2-2] - 2026-05-14

### Fixed

- `release.yml` now creates the GitHub Release as a draft with all
  assets attached, then transitions it to a published release via
  `gh release edit --draft=false`. This works around GitHub's
  organization-level immutable-releases enforcement, which locks a
  release on creation when published directly and caused v0.6.2-1's
  `publish-release` job to fail at the asset-upload step with
  `Cannot upload assets to an immutable release`. Drafts are mutable;
  flipping `draft=false` after upload is the documented workaround.
  v0.6.2-1's NuGet package, Go module, and OCI compose artifact are
  valid and published — only the GitHub Release asset attachment
  failed on that tag. v0.6.2-2 supersedes v0.6.2-1 as the first
  complete release on splice 0.6.2; the tag `v0.6.2-1` cannot be
  reused for a GitHub Release because GitHub retains its immutable
  release record.

## [0.6.2-1] - 2026-05-14

### Added

- Tag-driven release pipeline — `.github/workflows/release.yml`
  triggered on `v<splice>-<patch>` tag pushes (e.g. `v0.6.2-1`).
  Produces four artifacts in lockstep on every tag: the
  `Peaceful.Canton.Localnet.Testing.<version>.nupkg` pushed to the
  GitHub Packages NuGet feed; the Go module version reachable via
  `go get github.com/peacefulstudio/canton-localnet/go/fixture@<version>`
  (the tag itself is the module version); multi-platform CLI
  binaries (`linux/amd64`, `linux/arm64`, `darwin/amd64`,
  `darwin/arm64`, `windows/amd64`) attached to the GitHub Release
  with a SHA-256 `checksums.txt`, embedding the version via
  `-ldflags -X main.version=<version>` so `canton-localnet --version`
  reports it; and the `compose/` directory packaged via `oras` and
  pushed to `ghcr.io/peacefulstudio/canton-localnet:<version>`.
  Release notes are extracted from `CHANGELOG.md`'s `[Unreleased]`
  section verbatim. The version-format rule (never a plain
  `v<splice>`, patch resets on splice bump) and the release SOP are
  documented in the new [`RELEASE.md`](RELEASE.md), linked from
  `CONTRIBUTING.md`.
- `canton-localnet vm` parent command with three subcommands —
  `provision` runs `terraform init` + `terraform apply
  -auto-approve` against `terraform/` and prints the elastic IP plus a
  ready-to-paste ssh command on success (re-running is a no-op
  terraform refresh); `destroy` runs `terraform destroy
  -auto-approve` behind an interactive `Type DESTROY` confirmation
  prompt (skippable with `--yes`, required for non-TTY use); `tunnel`
  opens `ssh -L 11901:localhost:11901 -L 7575:localhost:7575 -L
  8082:localhost:8082` against the provisioned VM, defaulting the
  host / user / identity to the terraform outputs `elastic_ip` /
  `ssh_command` / `ssh_key_path` and accepting `--host` / `--user` /
  `--identity` overrides. Replaces the bespoke `tunnel.sh` scripts
  downstream consumers and `terraform-provider-canton` CI carry today.
  Internals: `cli/internal/terraform` wraps the terraform binary
  through an injectable Runner (so tests don't shell out) and
  decodes `terraform output -json` into a typed `Outputs` struct;
  `cli/internal/tunnel` builds the ssh argument vector with the
  splice port set as `DefaultPorts` and exposes a `Client.Open` that
  shells out to `ssh` and propagates `ctx.Done()` for clean Ctrl-C
  teardown.
- `csharp/Peaceful.Canton.Localnet.Testing` — DAR upload, party allocation,
  and user binding. Three new sibling deep modules of
  `JsonLedgerAdminClient`, wired into `LocalnetFixture` via the existing
  DI / `IHttpClientFactory` graph and exposed as convenience pass-throughs:
  - `DarUploader.UploadAsync` / `UploadManyAsync` — `POST /v2/packages`
    with raw DAR bytes (`application/octet-stream`). Idempotent: a
    `400 KNOWN_PACKAGE_VERSION` response is treated as success
    (`DarUploadOutcome.AlreadyKnown`). `UploadManyAsync` sequences
    uploads in input order and stops at the first genuine failure.
  - `PartyAllocator.AllocateAsync` — `POST /v2/parties` with hint
    `<consumer-prefix>-<instance-suffix>`. The instance suffix is a
    12-hex cryptographic random generated once per allocator instance
    so concurrent test runs and reruns against a long-lived stack
    don't collide. Returns `AllocatedParty(PartyId, PartyIdHint, IsLocal)`.
  - `UserBuilder.CreateAsync` — `POST /v2/users` followed by
    `POST /v2/users/{id}/rights` to grant `CanActAs`/`CanReadAs`. The
    rights call is skipped when both lists are empty.
  - `LocalnetFixture.UploadDarAsync` / `UploadDarsAsync` /
    `AllocatePartyAsync` / `CreateUserAsync` — convenience pass-throughs
    matching the README's 30-line example.
  - `csharp/tests/.../TestData/splice-util-0.1.0.dar` — vendored from
    the upstream `hyperledger-labs/splice` 0.6.2 image (already credited
    in `NOTICE`) so the smoke test has a real DAR to upload without a
    local daml SDK. The DAR is committed and copied to the test output
    directory; the smoke test self-skips when the localnet env vars are
    absent, matching the existing pattern.
- `csharp/Peaceful.Canton.Localnet.Testing` — xUnit fixture v0.
  Four sub-modules:
  - `EndpointDiscovery` — resolves the JSON Ledger API base URL, Keycloak
    token endpoint, audience, and client credentials from
    `CANTON_LOCALNET_*` env vars (defaults match the compose stack in
    `compose/modules/localnet/env/common.env`).
  - `OAuth2TokenProvider` — `client_credentials` grant with thread-safe
    in-memory cache, configurable expiry leeway (default 30 s), and
    refresh on expiry. Surfaces token-endpoint errors as
    `OAuth2TokenException`.
  - `JsonLedgerAdminClient` — `HttpClient` + `System.Text.Json` wrapper.
    v0 implements `GET /v2/parties/participant-id` only; DAR upload,
    party allocation, and user binding land in a later slice.
  - `LocalnetFixture` — `IAsyncDisposable` surface that composes the
    above via `Microsoft.Extensions.DependencyInjection` and exposes
    `GetParticipantIdAsync`.
  Built and packed as `Peaceful.Canton.Localnet.Testing.<version>.nupkg`
  (not yet published).
- `.github/workflows/csharp.yml` — thin caller for the reusable
  `peacefulstudio/github-actions/.github/workflows/csharp-ci.yaml`
  workflow. Passes `working-directory: csharp`, the
  ubuntu/macos/windows OS matrix, the `Category!=Integration` test
  filter, and `pack: true` so the fixture nupkg is built and uploaded
  as a workflow artifact. Replaces the legacy in-tree
  `csharp-ci.yaml` (single-OS, no integration filter, included a
  test-discovery bug that ran `dotnet test` against the production
  assembly).
- `terraform/` — EC2 spot instance + security group + Elastic IP
  configuration migrated from an internal Peaceful Studio
  terraform module. Backend points at the shared CI state
  bucket at a new state key
  `canton-localnet/vm/terraform.tfstate`; the consumer state at
  the consumer's own state file is left intact. Resource names
  / SG name / key-pair name preserve the legacy resource prefix so
  `terraform import` produces a clean plan; the `Project` tag is the
  only intentional value change (legacy prefix → `canton-localnet`), used
  to scope the CI IAM policy. Variable names and output names
  (`instance_id`, `elastic_ip`, `ssh_command`, `ssh_key_path`,
  `region`, `ami_id`) match the consumer so its tunnel scripts work
  unchanged after switching their output source.
- `terraform/iam-policy.json` — least-privilege IAM policy for the
  canton-localnet GitHub Actions OIDC role: read/write the new S3 state
  key, EC2 / SG / EIP write actions scoped by
  `aws:ResourceTag/Project = canton-localnet`, `ec2:Describe*` read-only
  (no resource-level conditions available for those).
- `terraform/README.md` — step-by-step state-migration runbook for the
  maintainer-only one-time import (`terraform import` commands per
  resource, expected `terraform plan` outcome, rollback plan).
- `terraform-ci.yaml` workflow hardened: SHA-pinned
  `actions/checkout@v6.0.2`, `hashicorp/setup-terraform@v3.1.2`, and
  `marocchino/sticky-pull-request-comment@v3.0.4`. Runs
  `terraform fmt -check -recursive` + `terraform validate` (via
  `init -backend=false`) on PRs touching `terraform/**`. No
  `terraform plan` in CI until the IAM grant in the migration runbook
  lands.
- This change is **human-in-the-loop**: the terraform code is in;
  the AWS state migration and CI IAM grant are a maintainer checklist
  in the merging PR body, not executed by the agent.
- `cli/` — `canton-localnet` Go binary (module
  `github.com/peacefulstudio/canton-localnet/cli`) with three
  subcommands: `up`, `down`, `wait-ready`. `up`/`down` wrap the same
  `docker compose -f ...` invocation as the top-level Makefile (same
  modules, env-files, profiles, and `OBS` / `PQS` / `--auth` /
  `--no-resource-limits` toggles); `wait-ready` polls the JSON Ledger
  API readiness endpoint (default `http://localhost:3975/readyz`) with
  a configurable `--timeout` (default 5 minutes), `--interval`, and
  `--request-timeout`. Built with `spf13/cobra`. Internals:
  `cli/internal/compose` (compose plan assembly, table-tested across
  OBS / PQS / RES / auth toggles), `cli/internal/health` (httptest-tested
  readiness polling with success + timeout + context-cancel coverage),
  `cli/internal/repo` (walks up from `cwd` to find the
  `compose/modules` root, overridable via `--repo-root`).
- `.github/workflows/cli.yml` — matrix `go build ./cli/...` +
  `go test -race ./cli/...` on `ubuntu-latest` and `macos-latest`, plus
  a separate ubuntu-only smoke job that runs `canton-localnet up`,
  `canton-localnet wait-ready --timeout 10m`, then
  `canton-localnet down`. Third-party actions are SHA-pinned and every
  `run:` block sets `-euo pipefail`.
- `LICENSE` (Apache-2.0) and `NOTICE` files.
- Community files: `CONTRIBUTING.md`, `CODE_OF_CONDUCT.md`, `SECURITY.md`,
  `.github/ISSUE_TEMPLATE/` (bug report, feature request, config), and
  `.github/PULL_REQUEST_TEMPLATE.md`.
- Apache-2.0 badge, project stewardship paragraph, Contributing block,
  and License section in `README.md`.
- `compose/` — Canton LocalNet stack vendored from
  `hyperledger-labs/splice` 0.6.2 (SHA pinned in `compose/splice.sha`).
  Includes the `localnet`, `keycloak`, `pqs`, and `splice-onboarding`
  modules. Re-vendoring is automated via `make vendor` and
  `compose/scripts/vendor.sh` driven by `compose/links.csv`.
- Top-level `Makefile` with `up` / `down` / `wait-ready` / `vendor`
  targets. OAuth2 is the default auth mode; shared-secret mode is
  available via `make up AUTH_MODE=secret` as an undocumented escape
  hatch and is not CI-tested.
- `compose-ci.yaml` workflow: smoke-tests `make up && make wait-ready`
  on `ubuntu-latest` against the OAuth2 stack on every PR touching
  `compose/**` or the Makefile.
- `go/fixture/` — Go module
  (`github.com/peacefulstudio/canton-localnet/go/fixture`) providing
  the Go-side integration-test harness paired with the C# fixture.
  Exports `EndpointDiscovery` (env-driven URL resolution),
  `OAuth2TokenProvider` (client_credentials grant with cached
  refresh, 30 s pre-expiry skew, coalesced concurrent fetches),
  `JsonLedgerAdminClient` (v0 implements `GET /v2/parties/participant-id`),
  and `Fixture` (composes the above behind `Setup` / `Teardown`).
  Stdlib-only.
- `go/fixture/dar_uploader.go`, `party_allocator.go`,
  `user_builder.go` — three deep modules added on top of the v0 Go
  fixture, mirroring the C# side. `DarUploader` posts
  raw DAR bytes to `POST /v2/packages` and treats an HTTP 400 whose
  body contains `KNOWN_PACKAGE_VERSION` as success, so repeated
  uploads of the same DAR (possibly with a different hash from a
  non-deterministic build) are idempotent. `UploadAll` runs DAR paths
  sequentially and stops at the first genuine failure.
  `PartyAllocator` posts to `POST /v2/parties` with hints of the form
  `<consumer-prefix>-<instance-suffix>` where the suffix is a random
  16-character hex string generated once per allocator instance.
  `UserBuilder` posts `{user, rights}` to `POST /v2/users` and then,
  if any `ActAs`/`ReadAs` parties are supplied, grants them via
  `POST /v2/users/{id}/rights` using the `CanActAs` / `CanReadAs`
  right kinds. All three are wired onto `*Fixture` as the convenience
  methods `UploadDar`, `UploadDars`, `AllocateParty`, and
  `CreateUser`. Stdlib-only.
- `go/fixture/smoke_integration_test.go` — extended with
  `TestSmoke_AllocatePartyUploadDarBuildUser`, which exercises party
  allocation, DAR upload (twice, to assert the
  `KNOWN_PACKAGE_VERSION` idempotency path against the live ledger),
  and user creation end-to-end. The DAR portion is gated on
  `CANTON_LOCALNET_TEST_DAR_PATH`; when unset the rest of the test
  still runs.
- `.github/workflows/go-fixture.yaml` — integration job now extracts
  one DAR from the running `splice-onboarding` container (`docker cp`
  from `/canton/dars/*.dar`) before the smoke test and exposes the
  path via `CANTON_LOCALNET_TEST_DAR_PATH`, so the DAR-upload portion
  of the new integration test runs against a real DAR without
  committing one to the repo.
- `go-fixture.yaml` workflow: runs `go vet` and `go test -race` for
  `go/fixture/` on ubuntu-latest and macos-latest, plus an
  integration smoke job on ubuntu-latest that boots the compose
  stack and runs `go test -tags integration` against it.
- README quickstart documenting the `make up` / `make wait-ready` /
  `make down` loop and the JSON Ledger API ports per profile.
- Third-party attribution paragraph in `NOTICE` crediting
  `hyperledger-labs/splice` (and its earlier home,
  `digital-asset/cn-quickstart`) as the upstream source for the
  vendored compose modules. Upstream Digital Asset copyright headers
  on each file are preserved verbatim.

### Changed

- Refactored Go fixture HTTP path into a shared helper. The
  POST + bearer-auth + body-capture + status-check pattern duplicated
  across `DarUploader`, `PartyAllocator`, `UserBuilder` (and the
  pre-existing `JsonLedgerAdminClient`) is now one unexported
  `doRequest` in `go/fixture/httputil.go`, and the four
  per-constructor `strings.TrimRight(baseURL, "/")` calls collapse to
  a single `normalizeBaseURL`. The DAR `KNOWN_PACKAGE_VERSION`
  400-as-success shortcut is preserved as a per-call
  `treat400AsSuccess` hook. No public API change.
- Aligned C# smoke-test DAR strategy with Go: the C# `LocalnetFixture` upload smoke now reads the
  DAR path from the `CANTON_LOCALNET_TEST_DAR_PATH` env var (matching
  the Go side) and self-skips with `Assert.Skip` when the var is unset
  or points at a missing file. `.github/workflows/csharp.yml` grew a
  sibling `integration` job that boots the compose stack, extracts a
  DAR from the running splice-onboarding container via `docker cp`
  (same shell as the Go workflow's extraction step), and runs the
  `Category=Integration` filter against it; compose diagnostics on
  failure upload as `compose-diagnostics-csharp` so they don't collide
  with the Go job's artifact. The previously vendored
  `csharp/tests/.../TestData/splice-util-0.1.0.dar` (226 KB) is removed
  from the repo along with its NOTICE entry and the `<None Include>`
  copy block in the test csproj — the DAR now comes "for free" with
  whatever splice version compose is running, so a splice bump no
  longer requires a manual DAR re-vendor.
- Licensing established as Apache-2.0. Every new source file must carry
  the two-line SPDX header (`Copyright (c) YYYY Peaceful Studio OÜ` +
  `SPDX-License-Identifier: Apache-2.0`) regardless of language; for
  future .NET projects in this repo, the central `<Copyright>` tag in
  `Directory.Build.props` is retained alongside the per-file headers
  (it drives the assembly attribute).
- Hardened CI workflows (`automerge.yaml`, `claude.yaml`):
  SHA-pinned third-party action `dependabot/fetch-metadata`, added
  `set -euo pipefail` and fork-PR-token guards on write-API steps.

[Unreleased]: https://github.com/peacefulstudio/canton-localnet/compare/v0.11.0-1...HEAD
[0.11.0-1]: https://github.com/peacefulstudio/canton-localnet/compare/v0.10.6-1...v0.11.0-1
[0.10.6-1]: https://github.com/peacefulstudio/canton-localnet/compare/v0.10.5-1...v0.10.6-1
[0.10.5-1]: https://github.com/peacefulstudio/canton-localnet/compare/v0.10.4-1...v0.10.5-1
[0.10.4-1]: https://github.com/peacefulstudio/canton-localnet/compare/v0.10.3-1...v0.10.4-1
[0.10.3-1]: https://github.com/peacefulstudio/canton-localnet/compare/v0.10.2-1...v0.10.3-1
[0.10.2-1]: https://github.com/peacefulstudio/canton-localnet/compare/v0.10.1-2...v0.10.2-1
[0.10.1-2]: https://github.com/peacefulstudio/canton-localnet/compare/v0.10.1-1...v0.10.1-2
[0.10.1-1]: https://github.com/peacefulstudio/canton-localnet/compare/v0.10.0-1...v0.10.1-1
[0.10.0-1]: https://github.com/peacefulstudio/canton-localnet/compare/v0.9.4-1...v0.10.0-1
[0.9.4-1]: https://github.com/peacefulstudio/canton-localnet/compare/v0.9.3-1...v0.9.4-1
[0.9.3-1]: https://github.com/peacefulstudio/canton-localnet/compare/v0.9.1-1...v0.9.3-1
[0.9.1-1]: https://github.com/peacefulstudio/canton-localnet/compare/v0.9.0-2...v0.9.1-1
