# Migration guide

## v0.10.6-1 → v0.11.0-1: Splice 0.11.0 on Canton 3.8.1, fresh volumes

Splice 0.11.0 keeps protocol version 37 and moves the Canton inside to 3.8.1. The participants now initialize
themselves and the `sv-validator-1` and `a-validator-1` sequencers use the BFT driver with their own schemas,
so the volumes of an earlier release hold identities and schemas this release does not use.

**Start this release on fresh volumes:**

```bash
canton-localnet down --volumes
canton-localnet up
```

`make clean` followed by `make up` does the same. Ports, slots, env-var names and auth are unchanged.

**Ledger API changes from Canton 3.8.0 and 3.8.1.** Upstream lists the 3.8.0 breaking changes as: Ledger API yes, Admin API and console yes, protocol yes ("Synchronizers on protocol version 37 are not affected"), configuration yes; for 3.8.1: Ledger API yes, Admin API and console no, protocol no, configuration yes. For a Ledger API client, upstream states:

- `SYNC_SERVICE_BECAME_PASSIVE` is no longer reported, and `SUBMISSION_DURING_SHUTDOWN` uses the status code `UNAVAILABLE` instead of `ABORTED`. A client that retries on `ABORTED` must also retry on `UNAVAILABLE`.
- The JSON Ledger API redacts error details in the same way as the gRPC Ledger API.
- Ledger API requests have size limits, including on bytes fields such as the `dar_file` of an upload. A request over a limit is rejected with `FIELD_CARDINALITY_LIMIT_EXCEEDED` or `FIELD_SIZE_LIMIT_EXCEEDED`.
- `SubmitAndWait*` and `ExecuteAndWait*` track a command for at most `max-tracking-timeout` (default 5 minutes), even if the request sets a longer gRPC deadline. Read the outcome of such a command from the completion stream.
- The default signing scheme for new keys is EC-P384 with EC-DSA-SHA384. The confs in this repository set no signing defaults, so a LocalNet on fresh volumes uses it.

Upstream also rejects "scope-only" JWTs by default. LocalNet is not affected, because every `app-auth.conf` sets `target-audience`.

## v0.10.3-1 → v0.10.4-1: Splice 0.10.4, one-way Scan migration, removed Scan endpoints

Splice 0.10.4 keeps protocol version 37 and the Daml SDK (3.5.2), and the compose stack changes by its
image tag only. Three changes can affect a setup that used to work.

- **A Scan that has started on 0.10.4 cannot go back.** On its first start on existing volumes, Scan
  renames its update history tables to `*_legacy` and creates tables partitioned by record time. The same
  volumes then no longer start an earlier Splice version: to return to an earlier release, wipe them with
  `canton-localnet down --volumes`. A fresh LocalNet is unaffected.
- **Five internal Scan and validator endpoints are gone.** Scan drops `/v0/transfer-command-counter/{party}`,
  `/v0/transfer-command/status` and the deprecated `/v0/amulet-config-for-round`; the validator drops
  `/v0/scan-proxy/transfer-command-counter/{party}` and `/v0/scan-proxy/transfer-command/status`. A client
  that reads the open mining rounds uses the `transferConfigUsd` and `amuletPrice` fields of
  `/v0/open-and-issuing-mining-rounds` instead.
- **The Scan setting `per-acs-snapshot-tables-enabled` is deprecated.** `true` has no effect and `false` is
  rejected at startup. Remove it from any Scan conf you overlay.

## v0.10.2-1 → v0.10.3-1: Splice 0.10.3, bare Postgres host port, new diagnostics artifact names

Splice 0.10.3 keeps protocol version 37 and the Daml SDK (3.5.2). Three changes can break a setup that
used to work.

- **`POSTGRES_HOST_PORT` is a bare host port.** `POSTGRES_HOST_PORT=5433 make up` publishes
  `127.0.0.1:5433` on the `postgres` container's port 5432. The `HOST:CONTAINER` form that worked before,
  `POSTGRES_HOST_PORT=5433:5432`, now fails in compose with `invalid IP address`: change it to
  `POSTGRES_HOST_PORT=5433`, and set `HOST_BIND_IP` for a bind address. `canton-localnet env --pqs` rejects
  any value that is not a port between 1 and 65535.
- **The action's diagnostics artifacts have new names.** They are
  `canton-localnet-diagnostics-<job>-<job-index>-<run-attempt>` and
  `canton-localnet-teardown-diagnostics-<job>-<job-index>-<run-attempt>`, where `<job-index>` is
  `strategy.job-index` (`0` outside a matrix). A step that downloads an artifact by the old name must append
  `-<job-index>-<run-attempt>`, or download by the `canton-localnet-*diagnostics-*` pattern.
- **The Terraform modules need Terraform 1.14 or later.** `terraform/hetzner` and `terraform/github-oidc`
  required 1.11 before.

Docker server 28.0.0 is now the documented minimum. `make up` and `canton-localnet up` warn on an older
server and still start the stack; `make up STRICT=true` fails instead.

## v0.10.0-1 → v0.10.1-1: fixture API changes

The stack itself needs no volume wipe: Splice 0.10.1 keeps protocol version 37
and the Daml SDK. The fixtures change in four ways that can break a build.

- **Party allocation drops `displayName`.** Canton's JSON API ignores it. In
  .NET, `PartyAllocator.AllocateAsync(string, string?, CancellationToken)`
  becomes `AllocateAsync(string, CancellationToken)`, and the
  `AllocateOnSynchronizerAsync`, `AllocateWithHintAsync`,
  `AllocateWithHintOnSynchronizerAsync` overloads and
  `LocalnetFixture` / `ValidatorFixture` `AllocatePartyAsync` and
  `AllocatePartyOnSynchronizerAsync` lose the same argument. In Go,
  `PartyAllocator.Allocate(ctx, prefix, displayName)` and
  `AllocateParty(ctx, prefix, displayName)` become `Allocate(ctx, prefix)` and
  `AllocateParty(ctx, prefix)`. Drop the argument at each call site.
- **`UploadAndVerifyAsync` is gone.** `DarUploader.UploadAndVerifyAsync`,
  `LocalnetFixture.UploadAndVerifyDarAsync`,
  `ValidatorFixture.UploadAndVerifyDarAsync` and
  `JsonLedgerAdminClient.PackageExistsAsync` are removed. Call `UploadAsync`,
  which now does the verification.
- **A DAR whose name and version Canton already vetted under another package
  id fails.** The upload throws `DarNotVettedException` (.NET) or returns
  `*DarNotVettedError` (Go) instead of reporting success.
- **`LocalnetEndpoints` gains `GrpcLedgerApi`.** The .NET record takes it after
  `JsonLedgerApi` in its positional constructor, so a call that builds one
  positionally needs the new argument. Named construction and the Go
  `Endpoints` struct are unaffected.

## v0.9.4-1 → v0.10.0-1: protocol version 37, unprivileged nginx

Splice 0.10.0 bootstraps the global synchronizer on protocol version 37 instead
of 36. The protocol version is only chosen when a synchronizer is first
created, so a stack on existing volumes stays on 36.

**Recreate the volumes before bringing an existing stack up on this release:**

```bash
canton-localnet down --volumes
canton-localnet up
```

Ledger state, onboarded parties, and uploaded DARs do not survive the wipe;
re-run whatever seeds them.

The `nginx` and `nginx-keycloak` containers now run
`nginx/nginx-unprivileged:1.30.6-alpine-slim`, pinned by digest, as a non-root
user. If you override `NGINX_VERSION`, give a tag of `nginx/nginx-unprivileged`,
not of `nginx`. A config you mount into either container must listen on a port
above 1023 and keep its pid file in a writable path such as `/tmp`.

If you mount your own Splice validator config over a slot's, rename
`participant-client.admin-api.port` to
`participant-client.admin-api.client-config.port` and add
`participant-client.admin-api.auth-config.type = "none"`; Splice 0.10.0 refuses
to start without both.

## v0.9.1-1 → v0.9.3-1: protocol version 36

Splice 0.9.3 bootstraps the global synchronizer on protocol version 36 instead
of 35. The protocol version is only chosen when a synchronizer is first
created, so a stack on existing volumes stays on 35, and a multi-sync app
sequencer already initialised on 35 refuses the protocol-36 bootstrap.

**Recreate the volumes before bringing an existing stack up on this release:**

```bash
canton-localnet down --volumes
canton-localnet up
```

Ledger state, onboarded parties, and uploaded DARs do not survive the wipe;
re-run whatever seeds them.

## v0.9.0-1 → v0.9.0-2: PQS scribe 3.6.0 and the `PQS_` prefix

PQS moves from `scribe` 3.5.7 to 3.6.0, the first scribe image built for
Canton 3.6, which matches the Canton 3.6.1 inside Splice 0.9.0. The compose
now configures it with the `PQS_` prefix instead of `SCRIBE_`:

| Before | After |
|---|---|
| `SCRIBE_SOURCE_*` | `PQS_SOURCE_*` |
| `SCRIBE_TARGET_POSTGRES_*` | `PQS_TARGET_POSTGRES_*` |
| `SCRIBE_PIPELINE_OAUTH_*` | `PQS_PIPELINE_OAUTH_*` |
| `SCRIBE_CONFIG` | `PQS_CONFIG` |

Rename any of these you override on a PQS container. `SCRIBE_IMAGE` and
`SCRIBE_VERSION` keep their names, but a 3.5.x scribe image no longer works with
this compose because it does not read `PQS_*` settings; do not pin one.

## v0.6.14-1.preview.1 → v0.7.0-1.preview.1: Postgres 18

This release moves the stack from Splice 0.6.14 to 0.7.0 and, with it, Postgres
17 to 18.4. Postgres 18 images keep their data in a major-version subdirectory,
so the `postgres` volume now mounts at `/var/lib/postgresql` rather than
`/var/lib/postgresql/data` (docker-library/postgres#1259).

**An existing stack has to be wiped before it will boot.** Postgres 18 cannot
use the data directory Postgres 17 left behind, and LocalNet has no in-place
major upgrade path.

```bash
make clean   # docker compose down -v — removes containers and volumes
make up
```

Ledger state, onboarded parties, and uploaded DARs do not survive the wipe;
re-run whatever seeds them. A long-lived host whose docker volumes outlive the
containers needs the same `make clean` run explicitly — recreating the host does
not clear the old data directory.

PQS moves from `scribe` 0.6.14 to 3.5.7. Scribe versions independently of Splice
and tracks the Canton 3.5.x line, so its pin no longer resembles the release
tag. The two versions are unrelated from here on. Nothing to do unless you want
the previous image, which `SCRIBE_VERSION=0.6.14` still pins.

No new or removed config, port, slot, env-var, or fixture surface in this
release — only the `POSTGRES_VERSION` and `SCRIBE_VERSION` default values above.

## v0.6.2-3 → v0.6.2-4: slot rename + 5-digit port scheme

This release renames the three pre-existing localnet slots and renumbers
every host-exposed port. Both changes are bundled into one breaking
release per the rename strategy.

### Slot identifier rename

| Before          | After             |
|-----------------|-------------------|
| `sv`            | `sv-validator-1`  |
| `app-provider`  | `a-validator-1`   |
| `app-user`      | `b-validator-1`   |

This rename applies to every form of the identifier:

- **Kebab/lowercase** (compose profile names, file paths, service / container
  names, Keycloak client IDs): `app-provider` → `a-validator-1`, etc.
- **SCREAMING_SNAKE** (env var prefixes): `APP_PROVIDER_PARTY_HINT` →
  `A_VALIDATOR_1_PARTY_HINT`; `SV_PROFILE` → `SV_VALIDATOR_1_PROFILE`;
  `AUTH_APP_PROVIDER_AUDIENCE` → `AUTH_A_VALIDATOR_1_AUDIENCE`; etc.
- **PascalCase** (C# enum, Keycloak realm names): `AppProvider` →
  `AValidator1`; `AppUser` → `BValidator1`; the SV enum value `Sv` →
  `SvValidator1`.
- **Go** (`Role` constants): `RoleAppProvider` → `RoleAValidator1`;
  `RoleAppUser` → `RoleBValidator1`; `RoleSV` → `RoleSvValidator1`.

### Port renumbering — 5-digit two-digit-prefix scheme

| Slot             | Prefix | Participant ledger | Participant admin | Participant JSON API | Splice validator admin | UI    |
|------------------|--------|--------------------|-------------------|----------------------|------------------------|-------|
| `sv-validator-1` | 10     | 10901              | 10902             | 10975                | 10903                  | 10000 |
| `a-validator-1`  | 11     | 11901              | 11902             | 11975                | 11903                  | 11000 |
| `b-validator-1`  | 12     | 12901              | 12902             | 12975                | 12903                  | 12000 |

Canton-internal ports (5008 sequencer, 5009 mediator, 5012 scan, etc.)
are unchanged.

> The same release also adds two brand-new slots `c-validator-1`
> (prefix `13`) and `d-validator-1` (prefix `14`); they don't appear in
> the rename table above because there is no "before" form for them.
> See [the quickstart port table](quickstart.md#local-quickstart) for
> the full 5-slot picture.

### Quick-find table for connection strings

| Before                         | After                            |
|--------------------------------|----------------------------------|
| `http://localhost:3975`        | `http://localhost:11975`         |
| `http://localhost:2975`        | `http://localhost:12975`         |
| `http://localhost:4975`        | `http://localhost:10975`         |
| `http://localhost:3000`        | `http://localhost:11000`         |
| `http://localhost:2000`        | `http://localhost:12000`         |
| `http://localhost:4000`        | `http://localhost:10000`         |
| `realms/AppProvider/...`       | `realms/AValidator1/...`         |
| `realms/AppUser/...`           | `realms/BValidator1/...`         |
| client_id `app-provider-validator`     | client_id `a-validator-1-validator`     |
| client_id `app-user-validator`         | client_id `b-validator-1-validator`     |

### Env-var rename quick reference (consumer overrides)

| Before                                | After                                       |
|---------------------------------------|---------------------------------------------|
| `APP_PROVIDER_PARTY_HINT`             | `A_VALIDATOR_1_PARTY_HINT`                  |
| `APP_USER_PARTY_HINT`                 | `B_VALIDATOR_1_PARTY_HINT`                  |
| `APP_PROVIDER_PROFILE`                | `A_VALIDATOR_1_PROFILE`                     |
| `APP_USER_PROFILE`                    | `B_VALIDATOR_1_PROFILE`                     |
| `SV_PROFILE`                          | `SV_VALIDATOR_1_PROFILE`                    |
| `AUTH_APP_PROVIDER_AUDIENCE`          | `AUTH_A_VALIDATOR_1_AUDIENCE`               |
| `AUTH_APP_USER_AUDIENCE`              | `AUTH_B_VALIDATOR_1_AUDIENCE`               |
| `AUTH_SV_AUDIENCE`                    | `AUTH_SV_VALIDATOR_1_AUDIENCE`              |
| `CANTON_LOCALNET_APP_PROVIDER_*`      | `CANTON_LOCALNET_A_VALIDATOR_1_*`           |
| `CANTON_LOCALNET_APP_USER_*`          | `CANTON_LOCALNET_B_VALIDATOR_1_*`           |
| `CANTON_LOCALNET_SV_*`                | `CANTON_LOCALNET_SV_VALIDATOR_1_*`          |

### Profile / make targets

`make up` defaults to **all five** slots enabled (the three renamed ones
plus the new `c-validator-1` and `d-validator-1`). The underlying
compose profile names changed:

```bash
make up                          # equivalent to --profile sv-validator-1 --profile a-validator-1 --profile b-validator-1 --profile c-validator-1 --profile d-validator-1
docker compose --profile a-validator-1 ...   # before: --profile app-provider
docker compose --profile b-validator-1 ...   # before: --profile app-user
docker compose --profile sv-validator-1 ...  # before: --profile sv
```

PQS profile: `pqs-app-provider` → `pqs-a-validator-1`.

To boot fewer validators, write a `canton-localnet.yaml` with the
relevant slots set to `enabled: false` and use `canton-localnet up`
(see [`docs/public/canton-localnet-yaml-schema.md`](canton-localnet-yaml-schema.md)).
