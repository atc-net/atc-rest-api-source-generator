# HttpsRedirectDemo

A client that is given the **http** address of an API that redirects http to https. The API needs a bearer token,
and the client adds its token in a `DelegatingHandler`. Every call is answered with a `307 Temporary Redirect` to
https, and the client follows it. The sample shows what then arrives at the API: the same request on https, but
without its `Authorization` header, so the API answers `401 Unauthorized`.

## Projects

| Project | What it is |
|---------|------------|
| `HttpsRedirectDemo.yaml` | Three operations under `/api/v1`, all secured by a bearer token: a streamed `GET /devices` (`x-return-async-enumerable`), `GET /devices/{deviceId}` and `POST /devices` |
| `HttpsRedirectDemo.Api.Contracts` | The generated server code (`.atc-rest-api-server`) |
| `HttpsRedirectDemo.Api.Domain` | The handlers over an in-memory repository (`.atc-rest-api-server-handlers`) |
| `HttpsRedirectDemo.Api` | The host: http on port 5070 and https on port 7070 (launch profile `https`) |
| `HttpsRedirectDemo.ClientApp` | A console app with the generated `EndpointPerOperation` client (`.atc-rest-api-client`) |
| `HttpsRedirectDemo.Aspire` | Runs the API and the client twice: `client-http` and `client-https` |

## The API

- **HTTPS redirection ahead of authentication.** `UseHttpsRedirection()` (and `UseHsts()`) is added through
  `UseHttpsRedirectDemoApiMiddleware(o => o.AfterErrorHandling = ...)`, so it runs before authentication. An http
  request is redirected before its token is looked at.
- **Redirect settings.** The status code and the https port come from the `HttpsRedirection` section of
  `appsettings.json`. The default is `307`, which keeps the method and the body. Set `301` or `302` to see a POST
  turned into a GET, or `308` for a permanent redirect that keeps both.
- **Demo authentication.** Any bearer token is accepted. A request without one is answered with a 401
  (see `ServiceCollectionExtensions.cs`).
- **Request log.** `RequestTraceMiddleware` is first in the pipeline and logs one line per request: the scheme, the
  method and path, whether the request carried an `Authorization` header, the status code, and where a redirect
  points.

## The client

The client wiring is the usual one for a token-protected API:

```csharp
services.AddTransient<BearerTokenHandler>();
services.AddAtcRestClient(
    options.ApiClientName,
    options,
    clientBuilder => clientBuilder.AddHttpMessageHandler<BearerTokenHandler>());
services.AddHttpsRedirectDemoEndpoints();
```

By default the client calls `http://localhost:5070`. With `--https` it calls `https://localhost:7070`, the run to
compare with. Under Aspire it takes the addresses from `services__api__http__0` and `services__api__https__0`.
`BearerTokenHandler` writes the address each call was sent to, the address it was redirected to (from
`response.RequestMessage`), and whether that last request still carried the token.

## Running it

The https address needs a trusted development certificate (`dotnet dev-certs https --trust`). The Aspire AppHost
needs the [Aspire CLI](https://aspire.dev/get-started/install-cli/) installed, as every Aspire 17 AppHost here does.

```bash
# Everything at once: the API, client-http and client-https (dashboard at https://localhost:17274)
dotnet run --project sample/HttpsRedirectDemo/HttpsRedirectDemo.Aspire

# Or one at a time: the API first, then the client on http (redirected) or on https (direct)
dotnet run --project sample/HttpsRedirectDemo/HttpsRedirectDemo.Api --launch-profile https
dotnet run --project sample/HttpsRedirectDemo/HttpsRedirectDemo.ClientApp
dotnet run --project sample/HttpsRedirectDemo/HttpsRedirectDemo.ClientApp -- --https
```

The client on http:

```text
1. GET /api/v1/devices (streamed)
   -> GET http://localhost:5070/api/v1/devices with Authorization
   -> redirected: GET https://localhost:7070/api/v1/devices WITHOUT Authorization
   <- 401 Unauthorized
   FAILED: 401 Unauthorized
```

The API log for the same call:

```text
http  GET /api/v1/devices with Authorization => 307 -> https://localhost:7070/api/v1/devices
https GET /api/v1/devices WITHOUT Authorization => 401
```

## Debugging

- Put a breakpoint in `BearerTokenHandler.SendAsync` (client) and in `RequestTraceMiddleware.InvokeAsync` (API).
- The handler is hit **once** per call, while the middleware is hit **twice**: once on http and once on https.
- The redirect is followed inside the primary handler, below every `DelegatingHandler`. That handler drops the
  `Authorization` header when it follows a redirect. When `base.SendAsync` returns, `response.RequestMessage` is
  the request as it was last sent: its `RequestUri` is the https address, and its `Authorization` header is gone.
