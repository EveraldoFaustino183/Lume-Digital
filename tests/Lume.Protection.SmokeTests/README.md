# Lume protection smoke tests

Run from the repository root:

```powershell
dotnet run --project .\tests\Lume.Protection.SmokeTests\Lume.Protection.SmokeTests.csproj
```

The runner has no third-party test packages. It covers domain rule precedence and validation, the in-memory Protection Lock workflow, DNS packet parsing/error responses, and the proxy's UDP/TCP block and forwarding paths. Forwarding uses a fake DNS server on loopback and an ephemeral port through an internal test-only constructor; the public proxy constructor still rejects loopback upstreams. The runner does not query an external resolver or change Windows DNS settings.

These smoke tests do not replace Windows service/system DNS tests, Android `VpnService` tests, or full DNS protocol fuzzing. The Android app and Windows system integration do not exist yet.
