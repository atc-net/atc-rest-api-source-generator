# HttpsRedirectDemo

A client that is given the **http** address of an API that redirects http to https. The API needs a bearer token,
and the client adds its token in a `DelegatingHandler`. Every call is answered with a `307 Temporary Redirect` to
https, and the client follows it. The sample shows what then arrives at the API: the same request on https, but
without its `Authorization` header, so the API answers `401 Unauthorized`.

## The flow

The client is given `http://localhost:5070`. Every call takes the same way into the API, and what comes back depends
on how the API answers a request that is not signed in (`DemoAuthentication:UnauthenticatedAction`):

```mermaid
sequenceDiagram
    autonumber
    participant Endpoint as Generated endpoint<br/>(GetDevicesEndpoint)
    participant Token as BearerTokenHandler
    participant Primary as HttpClient<br/>primary handler
    participant Http as API on http<br/>localhost:5070
    participant Https as API on https<br/>localhost:7070

    Endpoint->>Token: GET http://localhost:5070/api/v1/devices
    Token->>Primary: the request, with Authorization: Bearer demo-token
    Primary->>Http: GET /api/v1/devices with the token
    Note over Http: UseHttpsRedirection() runs<br/>before authentication
    Http-->>Primary: 307 Temporary Redirect<br/>Location: https://localhost:7070/api/v1/devices
    Note over Primary: follows the redirect itself,<br/>below every DelegatingHandler,<br/>and drops the Authorization header
    Primary->>Https: GET /api/v1/devices WITHOUT the token
    alt UnauthenticatedAction = Return401 (the default)
        Https-->>Primary: 401 Unauthorized
        Primary-->>Token: 401
        Token-->>Endpoint: 401
        Note over Endpoint: an error status: IsSuccess is false
    else UnauthenticatedAction = RedirectToLoginPage
        Https-->>Primary: 302 Found<br/>Location: /login?returnUrl=...
        Primary->>Https: GET /login?returnUrl=...
        Https-->>Primary: 200 OK, text/html (the sign-in page)
        Primary-->>Token: 200 text/html
        Token-->>Endpoint: 200 text/html
        Note over Endpoint: ApiRequest.Unanswered: the page is not the<br/>application/json the operation answers a 200 with,<br/>so the result is a failure with that reason
    end
```

- **Steps 1-2.** The generated endpoint sends the request through the named `HttpClient`, and `BearerTokenHandler`,
  a `DelegatingHandler`, adds the bearer token.
- **Steps 3-4.** The request goes to the http address with its token - in clear text. The API's
  `UseHttpsRedirection()` runs ahead of its authentication, so it answers with a `307` to https before it looks at
  the token.
- **Step 5.** The primary handler follows the redirect by itself. It sits below every `DelegatingHandler`, so the
  token handler is not called again, and it drops the `Authorization` header: the request that reaches https
  carries no token.
- **Steps 6-8.** With `Return401` the API answers the unknown caller with a `401`, an error the endpoint reads as one.
- **Steps 9-13.** With `RedirectToLoginPage` the API answers with a `302` to its sign-in page, the primary handler
  follows that one too, and the endpoint gets a `200` with HTML: a success status, but not the operation's answer.

A POST takes the same way, and under `RedirectToLoginPage` it does not even arrive. The `307` keeps the method and the
body, but the sign-in's `302` turns the POST into a GET without its body:

```mermaid
sequenceDiagram
    autonumber
    participant Endpoint as Generated endpoint<br/>(CreateDeviceEndpoint)
    participant Client as HttpClient<br/>(token handler + primary handler)
    participant Http as API on http
    participant Https as API on https

    Endpoint->>Client: POST http://localhost:5070/api/v1/devices<br/>with a JSON body
    Client->>Http: POST /api/v1/devices with the token
    Http-->>Client: 307 to https (keeps the method and the body)
    Client->>Https: POST /api/v1/devices WITHOUT the token
    Https-->>Client: 302 to /login?returnUrl=... (RedirectToLoginPage)
    Note over Client: after a 302 a POST goes on as a GET,<br/>without its body
    Client->>Https: GET /login?returnUrl=...
    Https-->>Client: 200 OK, text/html
    Client-->>Endpoint: 200, response.RequestMessage is the GET
    Note over Endpoint: ApiRequest.Unanswered: the POST was sent on as a GET,<br/>the server did not perform the operation.<br/>IsSuccess and IsCreated are false
```

With `--https` the client calls `https://localhost:7070` directly: there is no redirect, the token arrives, and every
call succeeds.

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
- **Demo authentication.** Any bearer token is accepted (see `ServiceCollectionExtensions.cs`). A request without
  one is answered as `DemoAuthentication:UnauthenticatedAction` in `appsettings.json` says:
  - `Return401` (the default): a `401 Unauthorized`.
  - `RedirectToLoginPage`: a `302` to `/login`, a sign-in page that answers `200` with HTML. This is what a platform
    sign-in in front of an API does with a request that is not signed in (the same values as
    `unauthenticatedClientAction` of App Service and Container Apps authentication).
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

## What the generated client does

A success status alone does not make an answer. Before the generated endpoint reads a response, it checks that the
response is the operation's: the generated `ApiRequest.Unanswered` runs first, and only then does Atc.Rest.Client read
the registered answer. This is `CreateDeviceEndpoint.ExecuteAsync` as the generator writes it:

```csharp
using var requestMessage = requestBuilder.Build(HttpMethod.Post);
using var response = await client.SendAsync(requestMessage, cancellationToken).ConfigureAwait(false);

if (ApiRequest.Unanswered(response, HttpMethod.Post, ("201", "application/json")) is { } unanswered)
{
    return CreateDeviceEndpointResult.Unanswered(response.StatusCode, unanswered);
}

var responseBuilder = httpMessageFactory.FromResponse(response);
responseBuilder.AddSuccessResponse<Device>(HttpStatusCode.Created);
responseBuilder.AddErrorResponse<ProblemDetails>(HttpStatusCode.Unauthorized);
// ...
return await responseBuilder.BuildResponseAsync(x => new CreateDeviceEndpointResult(x), cancellationToken).ConfigureAwait(false);
```

`Unanswered` gets the operation's method and the media types it answers each success status with, and decides:

```mermaid
flowchart TD
    A["The response, after every followed redirect"] --> B{"A success status?"}
    B -- "no" --> R["Read as the operation's error<br/>(the 401: IsSuccess is false)"]
    B -- "yes" --> C{"Another method,<br/>sent on as a GET?"}
    C -- "yes" --> F1["Failure: the server did not<br/>perform the operation"]
    C -- "no" --> D{"text/html or<br/>application/xhtml+xml?"}
    D -- "no" --> OK["The operation's answer: read it"]
    D -- "yes" --> E{"No body?<br/>204, 205 or a length of 0<br/>(not for a HEAD)"}
    E -- "yes" --> OK
    E -- "no" --> G{"Does the operation answer<br/>this status with that page?"}
    G -- "yes" --> OK
    G -- "no" --> F2["Failure: the page is not<br/>the operation's answer"]
```

A failure is the endpoint's result with the status that arrived:

- `IsSuccess` is false, and so is the flag of the success the operation declares (`IsOk`, `IsCreated`). There is no
  `OkContent` to read from a sign-in page.
- `result.Problem.Detail` is the reason. The address in it is the scheme, host and path: the `returnUrl` query is left
  out, as a query can carry a credential and a reason ends up in logs.
- `{Operation}EndpointResult.Unanswered(statusCode, reason)` builds such a result in a test.

Atc.Rest.Client 2.8.1 makes the same checks from what the endpoint registers, so a hand-written endpoint gets them
too. That is why the generator requires it (`ATC_API_DEP011`). The other clients from the same specification behave
alike: the TypedClient fails the call (`IsSuccess` false in the `Result` style, an `ApiException` in the `Throw`
style), and the TypeScript clients make the page a `parseError`. The full rules - a HEAD, a download that declares a
page, a 204 - are in the wiki:
[Redirects in the C# client](https://github.com/atc-net/atc-rest-api-source-generator/wiki/Working-with-CSharp-Client#️-redirects-an-answer-that-is-not-the-operations)
and
[in the TypeScript client](https://github.com/atc-net/atc-rest-api-source-generator/wiki/Working-with-TypeScript-Client#️-redirects-a-page-is-not-the-answer).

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
   FAILED: 401 Unauthorized (IsSuccess: False)
```

The API log for the same call:

```text
http  GET /api/v1/devices with Authorization => 307 -> https://localhost:7070/api/v1/devices
https GET /api/v1/devices WITHOUT Authorization => 401
```

With `RedirectToLoginPage` the redirect ends on the sign-in page, a `200` with HTML. Start the API with
`DemoAuthentication__UnauthenticatedAction=RedirectToLoginPage` set, or change `appsettings.json`. The page is not
the operation's answer, and the POST arrived as a GET, so each call fails with its status and a reason in
`result.Problem` ([Redirects](https://github.com/atc-net/atc-rest-api-source-generator/wiki/Working-with-CSharp-Client#️-redirects-an-answer-that-is-not-the-operations)):

```text
1. GET /api/v1/devices (streamed)
   -> GET http://localhost:5070/api/v1/devices with Authorization
   -> redirected: GET https://localhost:7070/login?returnUrl=%2Fapi%2Fv1%2Fdevices WITHOUT Authorization
   <- 200 OK
   FAILED: 200 OK (IsSuccess: False)
   The 200 answer from https://localhost:7070/login is text/html, not the application/json the operation answers a 200 with.

2. GET /api/v1/devices/8f2a6a1e-3c1b-4c7a-9a52-0a1f3e4b5c01
   ...
   <- 200 OK
   FAILED: 200 OK (IsSuccess: False)
   The 200 answer from https://localhost:7070/login is text/html, not the application/json the operation answers a 200 with.

3. POST /api/v1/devices
   -> POST http://localhost:5070/api/v1/devices with Authorization
   -> redirected: GET https://localhost:7070/login?returnUrl=%2Fapi%2Fv1%2Fdevices WITHOUT Authorization
   <- 200 OK
   FAILED: 200 OK (IsSuccess: False)
   The POST request was sent on as a GET request to https://localhost:7070/login when the client followed a redirect: the server did not perform the operation.
```

The result's `IsOk` is false too: there is no `OkContent` to read from a sign-in page. The fix is the address -
with `--https` every call succeeds, and the token never goes over http.

## Debugging

- Put a breakpoint in `BearerTokenHandler.SendAsync` (client) and in `RequestTraceMiddleware.InvokeAsync` (API).
- The handler is hit **once** per call, while the middleware is hit **twice**: once on http and once on https.
- The redirect is followed inside the primary handler, below every `DelegatingHandler`. That handler drops the
  `Authorization` header when it follows a redirect. When `base.SendAsync` returns, `response.RequestMessage` is
  the request as it was last sent: its `RequestUri` is the https address, and its `Authorization` header is gone.
