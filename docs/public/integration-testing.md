<!-- Copyright (c) 2026 Peaceful Studio OÜ -->
<!-- SPDX-License-Identifier: Apache-2.0 -->

# Integration testing on canton-localnet

Base your Canton integration tests on this component. It gives every test
suite the same thing: a real, multi-participant Canton ledger with OAuth2,
a JSON Ledger API, and a gRPC Ledger API — brought up with one command and
attached to from your test code through a thin fixture.

This guide covers the attach model, the C# and Go fixtures, the per-slot
environment contract they read, and the two CI wiring shapes that are proven
in this repository's own workflows.

## The attach model

The fixtures do **not** start or stop the stack. They **attach** to a
LocalNet that is already running. The lifecycle is owned by whoever drives
the test run:

```bash
canton-localnet up
canton-localnet wait-ready --timeout 10m --interval 5s
# ... run your integration tests here ...
canton-localnet down --volumes
```

While it waits, `wait-ready` watches the `splice` container's restart count. Once the
container has restarted, `wait-ready` scans its logs for known fatal startup lines and
stops with the cause instead of running to `--timeout`. The first known line is
`does not match configured hint`: a postgres volume bootstrapped with one party hint
while the configuration names another (for example after changing `partyHint:`). The
error names the recorded and configured hints, the slot and the remediation,
`canton-localnet down --volumes` (or `make clean`).

Once the stack is ready, `wait-ready` fails when a node container has restarted.
`restart: always` brings a crashed `canton` or `splice` back silently, and the stack
then comes up degraded, so any container of the `localnet` compose project (or of
`COMPOSE_PROJECT_NAME`) that Docker restarts without bound and whose `RestartCount` is above
0 stops `wait-ready` with an error naming it, its exit code, whether it was OOM-killed and
the last `Caused by` line of its log. Containers without a restart policy and the
bounded `on-failure` PQS pipelines never trip it. `RestartCount` covers the container's
whole life, so on a stack that has been up for a while pass `--since` with the time the
boot you are waiting on started (for example when you ran `up`): a container that last
restarted before it only warns, and the error says `during boot` instead of `since it was
created`. Recreate the containers with `canton-localnet down` and `canton-localnet up`,
which clears the count and keeps the volumes; the composite action's failure
diagnostics record each container's restart count, OOM-kill flag and exit code. The
restart check runs after the wait under its own 60 s budget, and fails if docker does not
answer within it.

One restart is tolerated. On a starved host (a 2 vCPU runner), splice's first call to
`canton` can pass its 60 s deadline, splice logs `Initialization failed, so exiting`, exits,
and `restart: always` starts it again, after which it comes up healthy. When `splice` is the
only container that restarted, every JVM run of its log that ended in a restart shows that
failure and none shows a `java.lang.OutOfMemoryError`, and Docker recorded no OOM kill for it, `wait-ready` passes and prints a warning (a `::warning::`
annotation under GitHub Actions) with the exit code and the `Caused by` line. A restart of
`canton`, an OOM kill, or a `splice` restart for any other reason still fails.

`up` handles the same restart. Docker reports a container that exited as `unhealthy` until
it restarts, so compose can abandon the boot with `dependency failed to start: container
splice is unhealthy`, and some Compose releases (5.1.3) then hang instead of exiting. When
`up` sees that error, or compose exits non-zero, it checks why. If the cause is the
tolerated `splice` restart, `up` stops compose, prints the warning and runs
`docker compose up -d` once more within the remaining `--timeout`. Any other cause fails
`up` with the finding in front of compose's error.

With PQS enabled, add `--pqs` and `--slot a`, `b` or `c` to `wait-ready` (or
`--slot sv` for an SV PQS started through Make). Under Make, `make up PQS=true`
starts PQS for slots `a`, `b` and `c` (as `up --pqs` does, skipping a slot whose
`<SLOT>_VALIDATOR_1_PROFILE` is `off`) and `make up PQS_SLOTS=a,c` for the listed slots (`a`,
`b`, `c`, `sv`; `sv` carries the limit listed in
[topologies](topologies.md#participant-query-store-pqs)). A slot whose PQS is
off has no PQS database, so connecting to it fails with
`database "pqs-<slot>" does not exist`.

`wait-ready --pqs` also waits until that slot's Scribe pipeline has set its watermark
(`select latest_offset()` returns non-null), which is the point from which
PQS streams transactions with their effective time. A contract created before
that point is seeded from an ACS snapshot and reports no
`created_effective_at`. The wait shares `--timeout` and its error names PQS and
the slot. It runs `psql` inside the compose `postgres` container, so it needs
`docker` on `PATH`. The composite action does this for you.

This separation is deliberate. Booting a Canton network is slow and
stateful; a test process should not pay that cost per run. Bring the stack
up once (locally, in a CI runner, or on a long-lived VM), point many test
runs at it, and tear it down out-of-band. The fixture's job is only to
discover endpoints, acquire tokens, and talk to the ledger.

Because the fixture attaches rather than boots, an integration test **skips
itself** when no stack is reachable — so the same test binary runs green on
a developer laptop with nothing up, and runs for real in CI once the stack
is ready.

## C# fixture pattern

Package: `Peaceful.Canton.Localnet.Testing` (NuGet). The entry point is
`LocalnetFixture`, an `IAsyncDisposable` that composes token acquisition,
DAR upload, party allocation, and user management behind one surface.

```csharp
using Peaceful.Canton.Localnet.Testing;
using Xunit;

public class LedgerRoundTripTests
{
    [Fact]
    [Trait("Category", "Integration")]
    public async Task Allocates_a_party_and_creates_a_user()
    {
        if (!EndpointDiscovery.IsLocalnetAvailable())
        {
            Assert.Skip("LocalNet not reachable; bring it up with `canton-localnet up`.");
        }

        await using var fixture = LocalnetFixture.FromEnvironment();

        await fixture.UploadDarAsync("./dars/my-workflow-1.0.0.dar");

        var party = await fixture.AllocatePartyAsync("globex");

        await fixture.CreateUserAsync(
            userId: "globex-app",
            primaryParty: party.PartyId,
            actAs: new[] { party.PartyId });

        var participantId = await fixture.GetParticipantIdAsync();
        Assert.NotEmpty(participantId);
    }
}
```

`EndpointDiscovery.IsLocalnetAvailable()` is the availability gate: it
returns `false` when the discovery variables are unset, and `Assert.Skip`
(xUnit v3) turns that into a skipped test rather than a failure.
`FromEnvironment()` resolves the default slot (`a-validator-1`) from the
environment; `await using` disposes the token provider and the backing
clients at scope exit, and deletes the users the fixture created (see
[Users the fixture created](#users-the-fixture-created)).

`LocalnetFixture` is not an xUnit class fixture on its own: its constructor is
private and it does not implement `IAsyncLifetime`, so
`IClassFixture<LocalnetFixture>` does not build. Create it per test, as above.
To share one across the tests of a class, wrap it in a class fixture of your own:

```csharp
using Peaceful.Canton.Localnet.Testing;
using Xunit;

public sealed class LocalnetClassFixture : IAsyncLifetime
{
    public LocalnetFixture? Localnet { get; private set; }

    public ValueTask InitializeAsync()
    {
        if (EndpointDiscovery.IsLocalnetAvailable())
        {
            Localnet = LocalnetFixture.FromEnvironment();
        }

        return ValueTask.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        if (Localnet is not null)
        {
            await Localnet.DisposeAsync();
        }
    }
}

public class SharedLedgerTests(LocalnetClassFixture stack) : IClassFixture<LocalnetClassFixture>
{
    [Fact]
    [Trait("Category", "Integration")]
    public async Task Allocates_a_party()
    {
        Assert.SkipUnless(stack.Localnet is not null, "LocalNet not reachable; bring it up with `canton-localnet up`.");

        var party = await stack.Localnet!.AllocatePartyAsync("globex");

        Assert.NotEmpty(party.PartyId);
    }
}
```

The users created through the shared fixture are deleted when xUnit disposes it,
after the last test of the class.

For scenarios that span more than one validator, `Validator(slot)` returns a
per-slot view exposing the same surface scoped to that slot — allocate a
party on one validator, observe it from another:

```csharp
await using var fixture = LocalnetFixture.FromEnvironment();

var a = fixture.Validator("a-validator-1");
var b = fixture.Validator("b-validator-1");

var shared = await a.AllocatePartyAsync("shared");
var bParticipantId = await b.GetParticipantIdAsync();
```

Canonical slot names come from `KnownSlots()`: `sv-validator-1`,
`a-validator-1`, `b-validator-1`, `c-validator-1`, `d-validator-1`.

## User rights on a shared stack

A Canton participant caps a ledger user at 1000 rights, and parties are
never deletable. On a long-lived stack — the shared-VM shape below, or any
LocalNet that outlives a single CI job — rights that are granted and never
handed back accumulate on the validator's service-account user until
command submission fails with `TOO_MANY_USER_RIGHTS` and the stack has to
be rebuilt.

`GrantUserRightsLeaseAsync` is the grant that cleans up after itself:

```csharp
await using var fixture = LocalnetFixture.FromEnvironment();

var party = await fixture.AllocatePartyAsync("globex");

await using var rights = await fixture.GrantUserRightsLeaseAsync(
    fixture.ValidatorUserId,
    actAs: new[] { party.PartyId });

// submit commands as party.PartyId here; the rights go back at scope exit
```

Three properties worth knowing before you rely on it:

- **A lease owns only what it newly granted.** If the right was already on
  the user, some other holder granted it first and the lease leaves it
  alone — `lease.Rights` is then empty, and disposing it issues no request.
  That also means a second, overlapping lease is not the one that decides
  when the right goes away: the first holder's dispose ends it for both.
  Check `lease.Rights`, `lease.ActAs` and `lease.ReadAs` **before disposing**
  if you need to know whether you are the owner: a clean dispose empties them
  too, so after one an empty list answers a different question — that nothing
  was left behind.

  Rights on a shared user are shared, not owned, and one more case follows
  from that: if a lease's first revoke fails and its retry succeeds, the
  retry's `PATCH` can revoke a right that a second lease acquired in the
  gap. The count check passes, the first lease reports success, and the
  second silently loses its authorization. This is inherent to retrying a
  `PATCH` against a shared user and is not defended against — the only
  defence costs a round trip and races in its own way. Overlapping leases on
  the same party across concurrent tests are the thing to avoid.

- **Disposal revokes on `CancellationToken.None`**, so a run cancelled
  mid-flight still hands the rights back, and it throws if the participant
  does not confirm the hand-back. A silently swallowed revoke is a
  permanent, invisible leak; a thrown one is visible. The throw does mean
  that `await using` — which compiles to `try`/`finally` — can replace a
  failing assertion in your test body with the revoke's exception. Disposing
  explicitly buys back the transient case:

  ```csharp
  var rights = await fixture.GrantUserRightsLeaseAsync(userId, actAs: parties);
  try
  {
      // test body
  }
  finally
  {
      try { await rights.DisposeAsync(); }
      catch (JsonLedgerApiException) { await rights.DisposeAsync(); }
  }
  ```

  A failed revoke narrows the lease to the rights the participant did not
  confirm and leaves it disposable again, which is what makes that second
  `DisposeAsync()` a retry rather than a no-op. It recovers a dropped
  connection, an `HttpClient.Timeout` or a brief 503 and keeps your test body's
  exception: a revoke that fails before its response is read throws
  `JsonLedgerApiException` with status `0` and the transport exception as its
  `InnerException`. It does not keep both when the rights genuinely will not
  come back: a second failure throws out of the `finally` and masks the body
  exception exactly as `await using` would.

- **`RevokeUserRightsAsync` is not the teardown tool.** It is the strict
  inverse of a grant: it throws unless the participant reports every
  requested right as newly revoked, so calling it twice for the same
  parties throws the second time. Use it when you know exactly which rights
  you hold; use the lease for teardown.

## Users the fixture created

Parties cannot be deleted, but ledger users can. `LocalnetFixture.CreateUserAsync`
(and the same method on a `Validator(slot)` view) records every user it creates,
and `DisposeAsync` deletes them with one `DELETE /v2/users/{id}` each, after
you have disposed your rights leases: deleting a user drops its rights, so a
lease disposed afterwards finds no user. `UserBuilder.CreateAsync` called
directly stays non-owning, so the fixture leaves that user alone.

The first attempt is strict: any non-success response throws, so a user left on
a shared participant is never silent. A failed delete does not stop the other
users, and the fixture stays disposable. Call `DisposeAsync()` again to retry
only the users still outstanding. On that second attempt and later, the
participant's `404` with code `USER_NOT_FOUND` counts as success, because a
first delete that committed but whose response never arrived leaves exactly
that answer. Teardown never issues a `GET`.

The Go `Fixture.CreateUser` and `Teardown` follow the same rules, and a failed
`Teardown` leaves the fixture set up so that a second call is the retry.

## Go fixture pattern

Module: `github.com/peacefulstudio/canton-localnet/go/fixture`. The
`Fixture` type composes the same primitives behind a `Setup` / `Teardown`
surface that carries no test-framework dependency.

```go
//go:build integration

package myapp_test

import (
	"context"
	"net"
	"net/url"
	"testing"
	"time"

	"github.com/peacefulstudio/canton-localnet/go/fixture"
)

func TestLedgerRoundTrip(t *testing.T) {
	ctx := context.Background()

	f, err := fixture.New(fixture.Config{Role: fixture.RoleAValidator1})
	if err != nil {
		t.Fatal(err)
	}

	if err := f.Setup(ctx); err != nil {
		t.Fatal(err)
	}
	t.Cleanup(func() {
		if err := f.Teardown(context.Background()); err != nil {
			t.Errorf("teardown: %v", err)
		}
	})

	u, _ := url.Parse(f.Endpoints().JSONLedgerAPIURL)
	if conn, err := net.DialTimeout("tcp", u.Host, 2*time.Second); err != nil {
		t.Skipf("LocalNet %s unreachable; bring it up with `canton-localnet up`", u.Host)
	} else {
		_ = conn.Close()
	}

	if err := f.UploadDar(ctx, "testdata/my-workflow.dar"); err != nil {
		t.Fatal(err)
	}

	party, err := f.AllocateParty(ctx, "globex")
	if err != nil {
		t.Fatal(err)
	}

	_, err = f.CreateUser(ctx, fixture.UserOptions{
		UserID:       "globex-app",
		PrimaryParty: party,
		ActAs:        []string{party},
	})
	if err != nil {
		t.Fatal(err)
	}
}
```

The `//go:build integration` tag keeps this test out of the default
`go test ./...` run; it runs under `go test -tags integration ./...`. The
`net.DialTimeout` probe is the Go equivalent of the C# availability gate: an
unreachable stack becomes a `t.Skipf`, not a failure. `Setup` is idempotent;
`Teardown` deletes the users `CreateUser` made (see
[Users the fixture created](#users-the-fixture-created)) and invalidates the
cached token. For cross-validator scenarios,
`f.Validator(role)` (or `f.MustValidator(role)`) returns a per-slot view.

## Env-var contract

Both fixtures discover a running stack from the same per-slot environment
variables (ADR-0003), namespaced with the canonical slot in
`SCREAMING_SNAKE_CASE`. Both fixtures speak the JSON Ledger API, and both also
resolve the slot's gRPC Ledger API address for a consumer that drives it
directly: `LocalnetEndpoints.GrpcLedgerApi` in C#, `Endpoints.GRPCLedgerAPIURL`
in Go. For `a-validator-1`:

| Variable | Default | Purpose |
|---|---|---|
| `CANTON_LOCALNET_A_VALIDATOR_1_JSON_API_URL` | `http://localhost:11975` | JSON Ledger API base URL. |
| `CANTON_LOCALNET_A_VALIDATOR_1_GRPC_URL` | `http://localhost:11901` | Participant gRPC Ledger API address (`canton-localnet env` export). |
| `CANTON_LOCALNET_A_VALIDATOR_1_TOKEN_URL` | `http://localhost:8082/realms/AValidator1/protocol/openid-connect/token` | Keycloak `client_credentials` token endpoint. |
| `CANTON_LOCALNET_A_VALIDATOR_1_CLIENT_ID` | `a-validator-1-validator` | OAuth2 client id. |
| `CANTON_LOCALNET_A_VALIDATOR_1_CLIENT_SECRET` | demo secret | OAuth2 client secret. |
| `CANTON_LOCALNET_A_VALIDATOR_1_AUDIENCE` | `https://canton.network.global` | Expected `aud` claim. |
| `CANTON_LOCALNET_A_VALIDATOR_1_SCOPE` | `openid` | OAuth2 scope. |
| `CANTON_LOCALNET_A_VALIDATOR_1_VALIDATOR_USER_ID` | slot default | Ledger user id the slot's token authenticates as. Read by the C# fixture and by the `canton-localnet` CLI (`rights`, `env`); the Go fixture does not read it. The CLI also accepts `CANTON_LOCALNET_A_VALIDATOR_1_USER_ID` as a fallback. |
| `CANTON_LOCALNET_A_VALIDATOR_1_ADMIN_GRPC_URL` | `http://localhost:11902` | Participant admin gRPC endpoint (`canton-localnet env` export). |
| `CANTON_LOCALNET_A_VALIDATOR_1_PARTY` | none | Validator user's primary party; exported by `canton-localnet env --party` only. |
| `CANTON_LOCALNET_SCAN_URL` | `http://scan.localhost:10000` | Token-standard registry / Scan; global, needs `*.localhost` to resolve to loopback. |

The port prefix encodes the slot: `10`=sv, `11`=a, `12`=b, `13`=c, `14`=d; the
`975` suffix is the JSON Ledger API and `901` the gRPC Ledger API, so
`b-validator-1` is `12975` and `12901` against realm `BValidator1`. Keycloak is shared on `8082`.

**C# only: legacy globals.** The C# fixture also honours the un-namespaced
`CANTON_LOCALNET_JSON_API_URL` / `_TOKEN_URL` / `_CLIENT_ID` / `_CLIENT_SECRET`
/ `_AUDIENCE` / `_SCOPE` globals for its default slot only, and selects that
slot from `CANTON_LOCALNET_PROFILE`. A per-slot variable wins over the matching
global. The Go fixture reads none of these globals except `_AUDIENCE` and
`_SCOPE`, and has no profile selector: its slot is the `Role` you pass.

**Go only: host and port.** When a slot's `_JSON_API_URL` is unset, the Go
fixture composes it as `http://${CANTON_LOCALNET_HOST}:${CANTON_LOCALNET_<SLOT>_JSON_PORT}`
(`CANTON_LOCALNET_HOST` default `localhost`, port per the table above), and a
slot's unset `_GRPC_URL` as `http://${CANTON_LOCALNET_HOST}:${CANTON_LOCALNET_<SLOT>_GRPC_PORT}`. When a
slot's `_TOKEN_URL` is unset, it composes
`http://${CANTON_LOCALNET_KEYCLOAK_HOST}:${CANTON_LOCALNET_KEYCLOAK_PORT}/realms/<realm>/protocol/openid-connect/token`
(host default `localhost`, port default `8082`). A per-slot URL always wins over
these. The global `CANTON_LOCALNET_AUDIENCE` and `CANTON_LOCALNET_SCOPE` apply to
every slot that has no per-slot value. The C# fixture ignores all of these.

**Security note — demo credentials only.** The default `CLIENT_SECRET`
values for `a`/`b`/`c`/`d` are the public demo credentials shipped with the
LocalNet Keycloak realms. They are valid only against an ephemeral
`localhost` LocalNet and **must never** be used in any non-`localhost` or
production deployment. The `sv-validator-1` slot ships **no** OAuth2
defaults (no SV realm is imported), so both fixtures resolve it only when
`CANTON_LOCALNET_SV_VALIDATOR_1_TOKEN_URL`, `_CLIENT_ID` and `_CLIENT_SECRET`
are all set, and otherwise fail naming the missing variables.

The same case table, `testdata/endpoint-discovery/cases.json`, is read by a Go
table test and a C# `[Theory]`, so the two fixtures cannot drift on the shared
shape.

## `canton-localnet env` — resolving the contract for you

Rather than reading the tables above and wiring the variables by hand,
`canton-localnet env --slot <slot>...` resolves the same contract from a
running (or configured) stack and renders it in one of three formats.
`--slot` is repeatable; the first one given becomes `CANTON_LOCALNET_PROFILE`
for the C# fixture's default-slot selection.

```bash
canton-localnet env --slot a --slot b
```

- `--format sh` (the default) prints `export KEY='VALUE'` lines for `eval`.
- `--format json` prints one JSON object, for `jq` or programmatic use.
- `--format github` masks every secret value on stdout with GitHub Actions'
  `::add-mask::` directive — one command per line of the secret, escaped
  per the workflow-command rules, and before any network call this
  invocation makes — then appends the whole snapshot — secret and
  non-secret — to `$GITHUB_ENV` via a heredoc whose delimiter is checked
  against every value first. It writes nothing to `$GITHUB_OUTPUT`, and it
  requires `$GITHUB_ENV` to be set (i.e. running inside a GitHub Actions
  step).

**`sh` and `json` print every secret in clear on stdout — they mask
nothing.** They're for a developer's own terminal or a script that
consumes the output directly, never for a shared CI log; use
`--format github` there.

**`--slot sv` is refused in v1.** `canton-localnet env` is OAuth2-only:
`sv-validator-1` has no OAuth2 client, and exporting its HS256 shared
secret as a snapshot would produce a contract no fixture consumes.
HS256 fixture support is tracked as a separate follow-up; until then,
mint an SV token directly with `canton-localnet auth token --slot sv`.

**`env` assumes an OAuth2 stack.** It never inspects the running stack's auth
mode. Against a stack started with `make up AUTH_MODE=secret` (the
shared-secret escape hatch, not CI-tested), `env` without `--jwt` makes no
network call and still exports the OAuth2 token URL, client id and client
secret together with `AUTH_KIND=oauth2`. A secret-mode stack does not start
Keycloak, so none of those values authenticate, and the fixtures and
`canton-localnet auth token` (which fetch from Keycloak for `a`/`b`/`c`/`d`)
need it as well. Use `env` only with the default `AUTH_MODE=oauth2`.

The credential contract — token URL, client id, client secret — is
always exported for `a`/`b`/`c`/`d`; it never costs a network round
trip. Each slot also exports its own
`CANTON_LOCALNET_<SLOT>_AUTH_KIND` (`oauth2`; v1 has no other kind) and,
with `--pqs`, its PQS Postgres connection details:
`_PQS_HOST`/`_PQS_PORT`/`_PQS_DATABASE`/`_PQS_USER`/`_PQS_PASSWORD` plus a
`_PQS_CONNECTION_STRING` in Npgsql keyword form
(`Host=…;Port=…;Database=…;Username=…;Password=…`) — the form
`canton-ledger-api-csharp`'s integration lane already builds by hand. A
`_PQS_URL` carries the same connection as a libpq URI
(`postgresql://user:password@host:port/database`, user and password
percent-encoded) for clients that cannot parse the Npgsql form, such as
`psql` or the Rust SDK.

A bearer token is minted, and the live participant id fetched with it, only
when `--jwt` is passed — **with `--jwt` and `--party` both off, no token
request is made at all**. Add
`--offline` alongside `--jwt` to mint and export the token without the extra
live participant-id lookup.

`--party` mints a token for one `GET /v2/users/{validator user id}` and
exports the user's `primaryParty` as `_PARTY`; the token is exported only
alongside `--jwt`. `canton-localnet info --json` returns the same party as
`validator_primary_party`.

## CI wiring — two proven shapes

Both shapes below are exactly how this repository and the components that
build on it wire integration tests in CI.

### (a) In-runner — boot a fresh stack per job

Best for hermetic, throwaway runs on a standard hosted runner: build the Go
CLI from source, bring the stack up, wait for readiness, run the tests, tear
down with volumes.

```yaml
- name: Build canton-localnet CLI
  working-directory: cli
  run: go build -o "${GITHUB_WORKSPACE}/canton-localnet" ./cmd/canton-localnet

- name: Bring up LocalNet
  run: "${GITHUB_WORKSPACE}/canton-localnet" up

- name: Wait for readiness
  run: "${GITHUB_WORKSPACE}/canton-localnet" wait-ready --timeout 10m --interval 5s

- name: Integration tests
  run: |
    go test -tags integration -count=1 ./...
    dotnet test --filter-trait "Category=Integration"

- name: Tear down
  if: always()
  run: "${GITHUB_WORKSPACE}/canton-localnet" down --volumes
```

### (b) Shared long-lived VM — attach over an SSH tunnel

Best when the boot cost should be amortized across many runs, or the ledger
must outlive a single job: install the released CLI, open an SSH tunnel to a
long-lived LocalNet host so the slot ports appear on `localhost`, then run
tests that point at those ports.

```yaml
- name: Open SSH tunnel to the shared LocalNet
  run: |
    ssh -f -N \
      -L 11975:localhost:11975 \
      -L 11901:localhost:11901 \
      -L 8082:localhost:8082 \
      -i ~/.ssh/localnet_key ubuntu@"$LOCALNET_HOST"

- name: Integration tests (attach to tunnelled ports)
  env:
    CANTON_LOCALNET_A_VALIDATOR_1_JSON_PORT: "11975"
    CANTON_LOCALNET_KEYCLOAK_HOST: localhost
  run: go test -tags integration -count=1 ./...
```

The CLI's `canton-localnet tunnel --host <host>` opens the same forward
without a checkout: it forwards every slot's JSON Ledger API port plus
`11901`, `7575` and `8082`, and connects as `root` unless `--user` says
otherwise.

## Who builds on this

Several public Peaceful Studio repositories base their integration suites on
this component — evidence that the pattern holds up beyond this repo:

- **[`canton-ledger-api-csharp`](https://github.com/peacefulstudio/canton-ledger-api-csharp)** —
  end-to-end tests that round-trip a richly-typed Daml contract (records,
  variants, enums, `Optional`, `List`, `TextMap`, `Numeric`, `Party`,
  `Date`, `Time`, nested `ContractId<T>`) through a real ledger: create,
  exercise, subscribe — proving the generated C# actually works against
  Canton. Uses the in-runner shape.
- **[`terraform-provider-canton`](https://github.com/peacefulstudio/terraform-provider-canton)** —
  Terraform provider acceptance tests (`TF_ACC=1`) run against a running
  LocalNet reached over an SSH tunnel to a shared VM, using their own `go test`
  acceptance harness rather than the fixtures above. Uses the long-lived-VM
  shape.
- **[`canton-dotnet-sdk-mini-demo`](https://github.com/peacefulstudio/canton-dotnet-sdk-mini-demo)** —
  a minimal runtime sample taking a contract from Daml source → generated C#
  → live ledger round-trip against a running LocalNet, using
  `LocalnetFixture` to bootstrap. It does not start a LocalNet itself.

## See also

- [Topologies](topologies.md) — how far the topology can be pushed, and the scenario/config matrix.
- [Config schema](canton-localnet-yaml-schema.md) — the `canton-localnet.yaml` reference.
- [Migration](MIGRATION.md) — moving between releases.
- C# fixture reference: [`csharp/README.md`](../../csharp/README.md).
- Go fixture reference: [`go/fixture/README.md`](../../go/fixture/README.md).
