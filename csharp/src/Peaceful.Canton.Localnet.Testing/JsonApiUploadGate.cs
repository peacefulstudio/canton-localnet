// Copyright (c) 2026 Peaceful Studio OÜ
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Concurrent;

namespace Peaceful.Canton.Localnet.Testing;

// Workaround for a Canton thread starvation bug: in 3.7.7, JsPackageService.upload reads the request
// body with a blocking call on the JSON API's shared threads, so overlapping POST /v2/dars requests
// can block every thread until the 5 s read timeout (HTTP 500 LEDGER_API_INTERNAL_ERROR). Canton fixed
// it on main on 2026-11-19 ("Collects the DAR from the request body without blocking a dispatcher
// thread", canton#37359 in the source comment); Canton 3.8.1 carries the fix and 3.7.7 does not.
// Remove this gate once no participant these fixtures run against is on a Canton without the fix.
internal static class JsonApiUploadGate
{
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> Gates = new(StringComparer.Ordinal);

    internal static async Task<IDisposable> EnterAsync(Uri jsonApiBaseAddress, CancellationToken cancellationToken)
    {
        var gate = Gates.GetOrAdd(KeyFor(jsonApiBaseAddress), _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        return new Lease(gate);
    }

    private static string KeyFor(Uri address) => $"{address.Scheme}://{address.Host}:{address.Port}";

    private sealed class Lease(SemaphoreSlim gate) : IDisposable
    {
        private int _released;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _released, 1) == 0)
            {
                gate.Release();
            }
        }
    }
}
