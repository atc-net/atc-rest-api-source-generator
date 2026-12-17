namespace Atc.Rest.Api.SourceGenerator.Tests.Generators;

/// <summary>
/// What a generated C# client makes of the answer it gets after HttpClient followed a redirect - an API reached over
/// http that sends the client on to https, a sign-in in front of an API. SocketsHttpHandler follows a redirect below
/// every DelegatingHandler and changes the request it sends on: it drops the Authorization header, sends a POST on as a
/// GET after a 301 or 302 (every method but GET and HEAD after a 303) and moves it to the new address. The answer is the
/// operation's own only when the request the server got was the operation's: a token-less request is refused (401), a
/// sign-in page is not the model the operation declares, nor the file it downloads, and a POST that arrived as a GET was
/// never performed. Each of them is a failure the client reports as such, with a reason - a failed result, or the
/// client's ApiException for the Throw style - never a success, and never an exception from deserializing the page.
/// A stub primary handler follows the redirect the way SocketsHttpHandler does; a real server proves that it does.
/// </summary>
public sealed class FollowedRedirectRuntimeTests
{
    private const string Yaml = """
        openapi: 3.1.0
        info:
          title: ErrorBodies
          version: 1.0.0
        paths:
          /devices:
            get:
              operationId: listDevices
              x-return-async-enumerable: true
              responses:
                '200':
                  description: OK
                  content:
                    application/json:
                      schema:
                        type: array
                        items:
                          $ref: '#/components/schemas/Device'
            post:
              operationId: createDevice
              requestBody:
                required: true
                content:
                  application/json:
                    schema:
                      $ref: '#/components/schemas/Device'
              responses:
                '201':
                  description: Created
                  content:
                    application/json:
                      schema:
                        $ref: '#/components/schemas/Device'
          /devices/{id}:
            parameters:
              - name: id
                in: path
                required: true
                schema:
                  type: string
            get:
              operationId: getDevice
              responses:
                '200':
                  description: OK
                  content:
                    application/json:
                      schema:
                        $ref: '#/components/schemas/Device'
            put:
              operationId: updateDevice
              requestBody:
                required: true
                content:
                  application/json:
                    schema:
                      $ref: '#/components/schemas/Device'
              responses:
                '200':
                  description: OK
                  content:
                    application/json:
                      schema:
                        $ref: '#/components/schemas/Device'
            patch:
              operationId: patchDevice
              requestBody:
                required: true
                content:
                  application/json:
                    schema:
                      $ref: '#/components/schemas/Device'
              responses:
                '200':
                  description: OK
                  content:
                    application/json:
                      schema:
                        $ref: '#/components/schemas/Device'
            delete:
              operationId: deleteDevice
              responses:
                '204':
                  description: No Content
            head:
              operationId: headDevice
              responses:
                '200':
                  description: The device is there
          /devices/{id}/photo:
            parameters:
              - name: id
                in: path
                required: true
                schema:
                  type: string
            get:
              operationId: getDevicePhoto
              responses:
                '200':
                  description: OK
                  content:
                    application/octet-stream:
                      schema:
                        type: string
                        format: binary
          /devices/{id}/manual:
            parameters:
              - name: id
                in: path
                required: true
                schema:
                  type: string
            get:
              operationId: getDeviceManual
              responses:
                '200':
                  description: OK
                  content:
                    text/html:
                      schema:
                        type: string
            head:
              operationId: headDeviceManual
              responses:
                '200':
                  description: The manual is there
          /devices/{id}/leaflet:
            parameters:
              - name: id
                in: path
                required: true
                schema:
                  type: string
            head:
              operationId: headDeviceLeaflet
              responses:
                '200':
                  description: The leaflet is there
                  content:
                    text/html:
                      schema:
                        type: string
          /devices/{id}/notes:
            parameters:
              - name: id
                in: path
                required: true
                schema:
                  type: string
            get:
              operationId: getDeviceNotes
              responses:
                '200':
                  description: OK
                  content:
                    text/*:
                      schema:
                        type: string
          /devices/{id}/status:
            parameters:
              - name: id
                in: path
                required: true
                schema:
                  type: string
            get:
              operationId: getDeviceStatus
              responses:
                '200':
                  description: OK
                  content:
                    application/json:
                      schema:
                        $ref: '#/components/schemas/Device'
                default:
                  description: Unexpected error
          /devices/{id}/report:
            parameters:
              - name: id
                in: path
                required: true
                schema:
                  type: string
            get:
              operationId: getDeviceReport
              responses:
                '200':
                  description: OK
                  content:
                    text/html:
                      schema:
                        type: string
                        format: binary
          /devices/{id}/report/stream:
            parameters:
              - name: id
                in: path
                required: true
                schema:
                  type: string
            get:
              operationId: streamDeviceReport
              x-return-stream: true
              responses:
                '200':
                  description: OK
                  content:
                    text/html:
                      schema:
                        type: string
                        format: binary
          /devices/{id}/export:
            parameters:
              - name: id
                in: path
                required: true
                schema:
                  type: string
            get:
              operationId: exportDevice
              responses:
                '200':
                  description: OK
                  content:
                    '*/*':
                      schema:
                        type: string
                        format: binary
          /devices/{id}/summary:
            parameters:
              - name: id
                in: path
                required: true
                schema:
                  type: string
            get:
              operationId: getDeviceSummary
              responses:
                '200':
                  description: OK
                  content:
                    application/json:
                      schema:
                        $ref: '#/components/schemas/Device'
                    '*/*':
                      schema:
                        type: string
                        format: binary
          /devices/{id}/copies:
            parameters:
              - name: id
                in: path
                required: true
                schema:
                  type: string
            post:
              operationId: copyDevice
              responses:
                '201':
                  description: Created
                  content:
                    application/json:
                      schema:
                        $ref: '#/components/schemas/Device'
                    '*/*':
                      schema:
                        type: string
                        format: binary
          /devices/{id}/invoice:
            parameters:
              - name: id
                in: path
                required: true
                schema:
                  type: string
            get:
              operationId: getDeviceInvoice
              responses:
                '200':
                  description: The invoice
                  content:
                    application/pdf:
                      schema:
                        type: string
                        format: binary
                '202':
                  description: The invoice is being made - a page says when
                  content:
                    text/html:
                      schema:
                        type: string
          /devices/{id}/archive:
            parameters:
              - name: id
                in: path
                required: true
                schema:
                  type: string
            post:
              operationId: archiveDevice
              responses:
                '303':
                  description: See Other
        components:
          schemas:
            Device:
              type: object
              properties:
                id:
                  type: string
                name:
                  type: string
        """;

    /// <summary>
    /// The client's own bearer token, and a primary handler that answers as a server would after SocketsHttpHandler
    /// followed one redirect - with the request changed the way SocketsHttpHandler changes it
    /// </summary>
    private const string StubSource = """"
        using System.Net;
        using System.Net.Http.Headers;
        using System.Text;

        namespace ErrorBodies.RuntimeTest;

        internal sealed class BearerHandler : DelegatingHandler
        {
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "token");
                return base.SendAsync(request, cancellationToken);
            }
        }

        // A handler of the client's that sends a PUT, a PATCH or a DELETE as a POST, with the method it stands for in
        // X-HTTP-Method-Override - for a server or a proxy that takes no other methods than GET and POST
        internal sealed class MethodOverrideHandler : DelegatingHandler
        {
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                if (request.Method == HttpMethod.Put || request.Method == HttpMethod.Patch || request.Method == HttpMethod.Delete)
                {
                    request.Headers.Add("X-HTTP-Method-Override", request.Method.Method);
                    request.Method = HttpMethod.Post;
                }

                return base.SendAsync(request, cancellationToken);
            }
        }

        // landing: "api" (the API itself, answering the request it got - as the method X-HTTP-Method-Override names, when
        // it names one), "401" (an API that refuses the token-less request), "sign-in" (a sign-in page), or
        // "{status}:{html|xhtml|json|jsontext}" (that status with a page, an XHTML page, JSON, or JSON sent as text/plain,
        // for any method)
        internal sealed class FollowingHandler(int redirect, string landing) : HttpMessageHandler
        {
            private const string DeviceJson = "{\"id\":\"1\",\"name\":\"a\"}";

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                if (redirect != 0)
                {
                    request.Headers.Authorization = null;
                    if ((redirect is 301 or 302 && request.Method == HttpMethod.Post) ||
                        (redirect == 303 && request.Method != HttpMethod.Get && request.Method != HttpMethod.Head))
                    {
                        request.Method = HttpMethod.Get;
                        request.Content = null;
                    }

                    request.RequestUri = landing == "sign-in"
                        ? new Uri("https://login.example/sign-in")
                        : new Uri("https://api.example" + request.RequestUri!.PathAndQuery);
                }

                var response = Answer(request);
                response.RequestMessage = request;
                return Task.FromResult(response);
            }

            private HttpResponseMessage Answer(HttpRequestMessage request)
            {
                var isGet = request.Method == HttpMethod.Get;
                var isList = request.RequestUri!.AbsolutePath.EndsWith("/devices", StringComparison.Ordinal);
                switch (landing)
                {
                    case "401":
                        return new HttpResponseMessage(HttpStatusCode.Unauthorized);
                    case "sign-in":
                        return isGet
                            ? Body(HttpStatusCode.OK, "<!DOCTYPE html><html><head><title>Sign in</title></head><body><h1>Sign in</h1></body></html>", "text/html")
                            : new HttpResponseMessage(HttpStatusCode.MethodNotAllowed);
                    case "api":
                        var method = request.Headers.TryGetValues("X-HTTP-Method-Override", out var overridden)
                            ? overridden.First()
                            : request.Method.Method;
                        return method switch
                        {
                            // A photo comes in its own media type, not the application/octet-stream the operation declares
                            "GET" when request.RequestUri.AbsolutePath.EndsWith("/photo", StringComparison.Ordinal) => Body(HttpStatusCode.OK, "PNG", "image/png"),
                            "GET" => Body(HttpStatusCode.OK, isList ? "[" + DeviceJson + "]" : DeviceJson, "application/json"),
                            "POST" => Body(HttpStatusCode.Created, DeviceJson, "application/json"),
                            "PUT" or "PATCH" => Body(HttpStatusCode.OK, DeviceJson, "application/json"),
                            _ => new HttpResponseMessage(HttpStatusCode.NoContent),
                        };
                    default:
                        var status = (HttpStatusCode)int.Parse(landing.Split(':')[0], System.Globalization.CultureInfo.InvariantCulture);
                        return landing.Split(':')[1] switch
                        {
                            "html" => Body(status, "<!DOCTYPE html><html><body>Not the API</body></html>", "text/html"),
                            "xhtml" => Body(status, "<?xml version=\"1.0\"?><html xmlns=\"http://www.w3.org/1999/xhtml\"><body>Not the API</body></html>", "application/xhtml+xml"),
                            "jsontext" => Body(status, isList ? "[" + DeviceJson + "]" : DeviceJson, "text/plain"),
                            _ => Body(status, isList ? "[" + DeviceJson + "]" : DeviceJson, "application/json"),
                        };
                }
            }

            private static HttpResponseMessage Body(HttpStatusCode status, string body, string mediaType)
                => new(status) { Content = new StringContent(body, Encoding.UTF8, mediaType) };
        }
        """";

    /// <summary>
    /// A result: "ok {status}" (" undeclared" when the success is not one the operation declares, " items={n}" for a
    /// stream read to its end), "fail {status}", "ok {status}, then {exception} while reading", or "throws {exception}"
    /// </summary>
    private const string OperationProbeSource = """"
        using Microsoft.Extensions.DependencyInjection;

        namespace ErrorBodies.RuntimeTest;

        public static class RedirectProbe
        {
            public static Task<string> RunAsync(string operation, int redirect, string landing)
                => RunAsync(operation, "http://api.example/", () => new FollowingHandler(redirect, landing), reason: false);

            // Why the answer is no success: the detail of the result's problem
            public static Task<string> ReasonAsync(string operation, int redirect, string landing)
                => RunAsync(operation, "http://api.example/", () => new FollowingHandler(redirect, landing), reason: true);

            // Against a real server, through the primary handler HttpClient has by default (it follows redirects)
            public static Task<string> RealAsync(string operation, string baseAddress)
                => RunAsync(operation, baseAddress, primaryHandler: null, reason: true);

            // Through a handler that sends a PUT, PATCH or DELETE as a POST (X-HTTP-Method-Override), to the API
            public static Task<string> OverrideAsync(string operation)
                => RunAsync(operation, "http://api.example/", () => new FollowingHandler(0, "api"), reason: false, overrideMethod: true);

            // The status flag of the operation's success on its result: "IsOk", "IsCreated", "IsNoContent" when it is set
            public static async Task<string> SuccessFlagAsync(string operation, int redirect, string landing)
            {
                var services = new ServiceCollection();
                services
                    .AddHttpClient(Constants.HttpClientName, c => c.BaseAddress = new Uri("http://api.example/"))
                    .AddHttpMessageHandler(() => new BearerHandler())
                    .ConfigurePrimaryHttpMessageHandler(() => new FollowingHandler(redirect, landing));
                services.AddErrorBodiesEndpoints();
                using var provider = services.BuildServiceProvider();
                var device = new Device("1", "a");
                switch (operation)
                {
                    case "list":
                        using (var list = await provider.GetRequiredService<IListDevicesEndpoint>().ExecuteAsync())
                        {
                            return list.IsOk ? "IsOk" : "none";
                        }

                    case "get":
                        return (await provider.GetRequiredService<IGetDeviceEndpoint>().ExecuteAsync(new GetDeviceParameters("1"))).IsOk ? "IsOk" : "none";
                    case "update":
                        return (await provider.GetRequiredService<IUpdateDeviceEndpoint>().ExecuteAsync(new UpdateDeviceParameters("1", device))).IsOk ? "IsOk" : "none";
                    case "photo":
                        return (await provider.GetRequiredService<IGetDevicePhotoEndpoint>().ExecuteAsync(new GetDevicePhotoParameters("1"))).IsOk ? "IsOk" : "none";
                    case "delete":
                        return (await provider.GetRequiredService<IDeleteDeviceEndpoint>().ExecuteAsync(new DeleteDeviceParameters("1"))).IsNoContent ? "IsNoContent" : "none";
                    case "status":
                        var status = await provider.GetRequiredService<IGetDeviceStatusEndpoint>().ExecuteAsync(new GetDeviceStatusParameters("1"));
                        return status.IsOk ? "IsOk" : status.IsDefaultError ? "IsDefaultError: " + status.DefaultErrorContent.Detail : "none";
                    default:
                        return (await provider.GetRequiredService<ICreateDeviceEndpoint>().ExecuteAsync(new CreateDeviceParameters(device))).IsCreated ? "IsCreated" : "none";
                }
            }

            private static async Task<string> RunAsync(string operation, string baseAddress, Func<HttpMessageHandler>? primaryHandler, bool reason, bool overrideMethod = false)
            {
                var services = new ServiceCollection();
                var http = services
                    .AddHttpClient(Constants.HttpClientName, c => c.BaseAddress = new Uri(baseAddress))
                    .AddHttpMessageHandler(() => new BearerHandler());
                if (overrideMethod)
                {
                    http.AddHttpMessageHandler(() => new MethodOverrideHandler());
                }

                if (primaryHandler is not null)
                {
                    http.ConfigurePrimaryHttpMessageHandler(primaryHandler);
                }

                services.AddErrorBodiesEndpoints();
                using var provider = services.BuildServiceProvider();
                var device = new Device("1", "a");
                try
                {
                    if (reason)
                    {
                        object result = operation switch
                        {
                            "list" => await provider.GetRequiredService<IListDevicesEndpoint>().ExecuteAsync(),
                            "get" => await provider.GetRequiredService<IGetDeviceEndpoint>().ExecuteAsync(new GetDeviceParameters("1")),
                            "update" => await provider.GetRequiredService<IUpdateDeviceEndpoint>().ExecuteAsync(new UpdateDeviceParameters("1", device)),
                            "patch" => await provider.GetRequiredService<IPatchDeviceEndpoint>().ExecuteAsync(new PatchDeviceParameters("1", device)),
                            "delete" => await provider.GetRequiredService<IDeleteDeviceEndpoint>().ExecuteAsync(new DeleteDeviceParameters("1")),
                            "photo" => await provider.GetRequiredService<IGetDevicePhotoEndpoint>().ExecuteAsync(new GetDevicePhotoParameters("1")),
                            _ => await provider.GetRequiredService<ICreateDeviceEndpoint>().ExecuteAsync(new CreateDeviceParameters(device)),
                        };

                        var (isSuccess, status) = result switch
                        {
                            Atc.Rest.Client.IEndpointResponse r => (r.IsSuccess, r.StatusCode),
                            Atc.Rest.Client.IStreamingEndpointResponse<Device> s => (s.IsSuccess, s.StatusCode),
                            _ => throw new InvalidOperationException(result.GetType().Name),
                        };

                        return isSuccess ? $"ok {(int)status}" : $"fail {(int)status}: {((IEndpointResult)result).Problem?.Detail}";
                    }

                    return operation switch
                    {
                        "list" => await ListAsync(provider.GetRequiredService<IListDevicesEndpoint>()),
                        "get" => Describe(await provider.GetRequiredService<IGetDeviceEndpoint>().ExecuteAsync(new GetDeviceParameters("1")), r => r.IsOk && r.OkContent.Id == "1"),
                        "create" => Describe(await provider.GetRequiredService<ICreateDeviceEndpoint>().ExecuteAsync(new CreateDeviceParameters(device)), r => r.IsCreated && r.CreatedContent.Id == "1"),
                        "update" => Describe(await provider.GetRequiredService<IUpdateDeviceEndpoint>().ExecuteAsync(new UpdateDeviceParameters("1", device)), r => r.IsOk && r.OkContent.Id == "1"),
                        "patch" => Describe(await provider.GetRequiredService<IPatchDeviceEndpoint>().ExecuteAsync(new PatchDeviceParameters("1", device)), r => r.IsOk && r.OkContent.Id == "1"),
                        "copy" => Describe(await provider.GetRequiredService<ICopyDeviceEndpoint>().ExecuteAsync(new CopyDeviceParameters("1")), r => r.IsCreated && r.CreatedContent.Id == "1"),
                        "photo" => Describe(await provider.GetRequiredService<IGetDevicePhotoEndpoint>().ExecuteAsync(new GetDevicePhotoParameters("1")), r => r.IsOk),
                        // Its one declared answer is the 303, which is no success
                        "archive" => Describe(await provider.GetRequiredService<IArchiveDeviceEndpoint>().ExecuteAsync(new ArchiveDeviceParameters("1")), _ => false),
                        _ => Describe(await provider.GetRequiredService<IDeleteDeviceEndpoint>().ExecuteAsync(new DeleteDeviceParameters("1")), r => r.IsNoContent),
                    };
                }
                catch (Exception ex)
                {
                    return "throws " + ex.GetType().Name;
                }
            }

            // A download that answers with a page: whether the file it reads is that page
            public static Task<string> DownloadAsync(string operation)
                => DownloadFromAsync(operation, "200:html");

            public static async Task<string> DownloadFromAsync(string operation, string landing)
            {
                var services = new ServiceCollection();
                services
                    .AddHttpClient(Constants.HttpClientName, c => c.BaseAddress = new Uri("http://api.example/"))
                    .AddHttpMessageHandler(() => new BearerHandler())
                    .ConfigurePrimaryHttpMessageHandler(() => new FollowingHandler(0, landing));
                services.AddErrorBodiesEndpoints();
                using var provider = services.BuildServiceProvider();
                try
                {
                    switch (operation)
                    {
                        case "report-stream":
                            using (var streamed = await provider.GetRequiredService<IStreamDeviceReportEndpoint>().ExecuteAsync(new StreamDeviceReportParameters("1")))
                            {
                                return !streamed.IsSuccess
                                    ? $"fail {(int)streamed.StatusCode}"
                                    : FileText(await new System.IO.StreamReader(streamed.Content!).ReadToEndAsync());
                            }

                        case "export":
                            var export = await provider.GetRequiredService<IExportDeviceEndpoint>().ExecuteAsync(new ExportDeviceParameters("1"));
                            return !export.IsSuccess || !export.IsOk
                                ? $"fail {(int)export.StatusCode}"
                                : FileText(System.Text.Encoding.UTF8.GetString(export.OkContent.Content));
                        case "summary":
                            var summary = await provider.GetRequiredService<IGetDeviceSummaryEndpoint>().ExecuteAsync(new GetDeviceSummaryParameters("1"));
                            return !summary.IsSuccess || !summary.IsOk
                                ? $"fail {(int)summary.StatusCode}"
                                : summary.IsOkFile
                                    ? FileText(System.Text.Encoding.UTF8.GetString(summary.OkFile.Content))
                                    : "no file";
                        default:
                            var report = await provider.GetRequiredService<IGetDeviceReportEndpoint>().ExecuteAsync(new GetDeviceReportParameters("1"));
                            return !report.IsSuccess || !report.IsOk
                                ? $"fail {(int)report.StatusCode}"
                                : FileText(System.Text.Encoding.UTF8.GetString(report.OkContent.Content));
                    }
                }
                catch (Exception ex)
                {
                    return "throws " + ex.GetType().Name;
                }
            }

            private static string FileText(string content)
                => content.Contains("Not the API", StringComparison.Ordinal) ? "page" : "not the page";

            // A HEAD - of the JSON device, of the manual (a page its GET declares) or of the leaflet (a page it declares
            // itself): whether its answer, headers without a body, is a success
            public static async Task<string> HeadAsync(string operation, string landing)
            {
                var services = new ServiceCollection();
                services
                    .AddHttpClient(Constants.HttpClientName, c => c.BaseAddress = new Uri("http://api.example/"))
                    .AddHttpMessageHandler(() => new BearerHandler())
                    .ConfigurePrimaryHttpMessageHandler(() => new FollowingHandler(0, landing));
                services.AddErrorBodiesEndpoints();
                using var provider = services.BuildServiceProvider();
                try
                {
                    switch (operation)
                    {
                        case "device":
                            var device = await provider.GetRequiredService<IHeadDeviceEndpoint>().ExecuteAsync(new HeadDeviceParameters("1"));
                            return device.IsSuccess ? $"ok {(int)device.StatusCode}" : $"fail {(int)device.StatusCode}";
                        case "manual":
                            var manual = await provider.GetRequiredService<IHeadDeviceManualEndpoint>().ExecuteAsync(new HeadDeviceManualParameters("1"));
                            return manual.IsSuccess ? $"ok {(int)manual.StatusCode}" : $"fail {(int)manual.StatusCode}";
                        default:
                            var leaflet = await provider.GetRequiredService<IHeadDeviceLeafletEndpoint>().ExecuteAsync(new HeadDeviceLeafletParameters("1"));
                            return leaflet.IsSuccess ? $"ok {(int)leaflet.StatusCode}" : $"fail {(int)leaflet.StatusCode}";
                    }
                }
                catch (Exception ex)
                {
                    return "throws " + ex.GetType().Name;
                }
            }

            // An operation that answers a 200 with a file and a 202 with a page: whether an answer is a success
            public static async Task<string> InvoiceAsync(string landing)
            {
                var services = new ServiceCollection();
                services
                    .AddHttpClient(Constants.HttpClientName, c => c.BaseAddress = new Uri("http://api.example/"))
                    .AddHttpMessageHandler(() => new BearerHandler())
                    .ConfigurePrimaryHttpMessageHandler(() => new FollowingHandler(0, landing));
                services.AddErrorBodiesEndpoints();
                using var provider = services.BuildServiceProvider();
                try
                {
                    var invoice = await provider.GetRequiredService<IGetDeviceInvoiceEndpoint>().ExecuteAsync(new GetDeviceInvoiceParameters("1"));
                    return invoice.IsSuccess ? $"ok {(int)invoice.StatusCode}" : $"fail {(int)invoice.StatusCode}";
                }
                catch (Exception ex)
                {
                    return "throws " + ex.GetType().Name;
                }
            }

            // An operation that answers with a page: what it makes of the sign-in page a 302 lands on
            public static async Task<string> PageAsync(string operation)
            {
                var services = new ServiceCollection();
                services
                    .AddHttpClient(Constants.HttpClientName, c => c.BaseAddress = new Uri("http://api.example/"))
                    .AddHttpMessageHandler(() => new BearerHandler())
                    .ConfigurePrimaryHttpMessageHandler(() => new FollowingHandler(302, "sign-in"));
                services.AddErrorBodiesEndpoints();
                using var provider = services.BuildServiceProvider();
                try
                {
                    if (operation == "manual")
                    {
                        var manual = await provider.GetRequiredService<IGetDeviceManualEndpoint>().ExecuteAsync(new GetDeviceManualParameters("1"));
                        return !manual.IsSuccess || !manual.IsOk ? $"fail {(int)manual.StatusCode}" : Page(manual.OkContent);
                    }

                    var notes = await provider.GetRequiredService<IGetDeviceNotesEndpoint>().ExecuteAsync(new GetDeviceNotesParameters("1"));
                    return !notes.IsSuccess || !notes.IsOk ? $"fail {(int)notes.StatusCode}" : Page(notes.OkContent);
                }
                catch (Exception ex)
                {
                    return "throws " + ex.GetType().Name;
                }
            }

            private static string Page(string content)
                => content.Contains("Sign in", StringComparison.Ordinal) ? "page" : "not the page";

            private static async Task<string> ListAsync(IListDevicesEndpoint endpoint)
            {
                using var result = await endpoint.ExecuteAsync();
                if (!result.IsSuccess)
                {
                    return $"fail {(int)result.StatusCode}";
                }

                var items = 0;
                try
                {
                    await foreach (var item in result.Content!)
                    {
                        items++;
                    }
                }
                catch (Exception ex)
                {
                    return $"ok {(int)result.StatusCode}, then {ex.GetType().Name} while reading";
                }

                return $"ok {(int)result.StatusCode}{(result.IsOk ? string.Empty : " undeclared")} items={items}";
            }

            private static string Describe<T>(T result, Func<T, bool> declared)
                where T : Atc.Rest.Client.IEndpointResponse
                => !result.IsSuccess
                    ? $"fail {(int)result.StatusCode}"
                    : declared(result)
                        ? $"ok {(int)result.StatusCode}"
                        : $"ok {(int)result.StatusCode} undeclared";
        }
        """";

    private const string TypedResultProbeSource = """"
        namespace ErrorBodies.RuntimeTest;

        public static class RedirectProbe
        {
            public static Task<string> RunAsync(string operation, int redirect, string landing)
                => RunAsync(operation, "http://api.example/", new FollowingHandler(redirect, landing), reason: false);

            // Why the answer is no success: the content of the failed result
            public static Task<string> ReasonAsync(string operation, int redirect, string landing)
                => RunAsync(operation, "http://api.example/", new FollowingHandler(redirect, landing), reason: true);

            // Against a real server, through the handler that follows redirects
            public static Task<string> RealAsync(string operation, string baseAddress)
                => RunAsync(operation, baseAddress, new SocketsHttpHandler(), reason: true);

            // Through a handler that sends a PUT, PATCH or DELETE as a POST (X-HTTP-Method-Override), to the API
            public static Task<string> OverrideAsync(string operation)
                => RunAsync(operation, "http://api.example/", new FollowingHandler(0, "api"), reason: false, overrideMethod: true);

            private static async Task<string> RunAsync(string operation, string baseAddress, HttpMessageHandler primaryHandler, bool reason, bool overrideMethod = false)
            {
                using var http = new HttpClient(new BearerHandler { InnerHandler = overrideMethod ? new MethodOverrideHandler { InnerHandler = primaryHandler } : primaryHandler }) { BaseAddress = new Uri(baseAddress) };
                var client = new ErrorBodiesClient(http);
                var device = new Device("1", "a");
                try
                {
                    return operation switch
                    {
                        "list" => await ListAsync(client, reason),
                        "get" => Describe(await client.GetDeviceAsync(new GetDeviceParameters("1")), reason),
                        "create" => Describe(await client.CreateDeviceAsync(new CreateDeviceParameters(device)), reason),
                        "update" => Describe(await client.UpdateDeviceAsync(new UpdateDeviceParameters("1", device)), reason),
                        "patch" => Describe(await client.PatchDeviceAsync(new PatchDeviceParameters("1", device)), reason),
                        "copy" => Describe(await client.CopyDeviceAsync(new CopyDeviceParameters("1")), reason),
                        "photo" => Describe(await client.GetDevicePhotoAsync(new GetDevicePhotoParameters("1")), reason),
                        "archive" => Describe(await client.ArchiveDeviceAsync(new ArchiveDeviceParameters("1")), reason),
                        _ => Describe(await client.DeleteDeviceAsync(new DeleteDeviceParameters("1")), reason),
                    };
                }
                catch (Exception ex)
                {
                    return "throws " + ex.GetType().Name;
                }
            }

            // A download that answers with a page: whether the file it reads is that page
            public static Task<string> DownloadAsync(string operation)
                => DownloadFromAsync(operation, "200:html");

            public static async Task<string> DownloadFromAsync(string operation, string landing)
            {
                using var http = new HttpClient(new BearerHandler { InnerHandler = new FollowingHandler(0, landing) }) { BaseAddress = new Uri("http://api.example/") };
                var client = new ErrorBodiesClient(http);
                try
                {
                    if (operation == "report-stream")
                    {
                        var streamed = await client.StreamDeviceReportAsync(new StreamDeviceReportParameters("1"));
                        if (!streamed.IsSuccess)
                        {
                            return $"fail {(int)streamed.StatusCode}";
                        }

                        using var file = streamed.SuccessContent!;
                        return FileText(await new System.IO.StreamReader(file.Content).ReadToEndAsync());
                    }

                    if (operation == "summary")
                    {
                        var summary = await client.GetDeviceSummaryAsync(new GetDeviceSummaryParameters("1"));
                        return !summary.IsSuccess
                            ? $"fail {(int)summary.StatusCode}"
                            : summary.SuccessContent?.File is { } summaryFile
                                ? FileText(System.Text.Encoding.UTF8.GetString(summaryFile.Content))
                                : "no file";
                    }

                    var result = operation == "export"
                        ? await client.ExportDeviceAsync(new ExportDeviceParameters("1"))
                        : await client.GetDeviceReportAsync(new GetDeviceReportParameters("1"));
                    return !result.IsSuccess
                        ? $"fail {(int)result.StatusCode}"
                        : FileText(System.Text.Encoding.UTF8.GetString(result.SuccessContent!.Content));
                }
                catch (Exception ex)
                {
                    return "throws " + ex.GetType().Name;
                }
            }

            private static string FileText(string content)
                => content.Contains("Not the API", StringComparison.Ordinal) ? "page" : "not the page";

            // A HEAD - of the JSON device, of the manual (a page its GET declares) or of the leaflet (a page it declares
            // itself): whether its answer, headers without a body, is a success
            public static async Task<string> HeadAsync(string operation, string landing)
            {
                using var http = new HttpClient(new BearerHandler { InnerHandler = new FollowingHandler(0, landing) }) { BaseAddress = new Uri("http://api.example/") };
                var client = new ErrorBodiesClient(http);
                try
                {
                    var answer = operation switch
                    {
                        "device" => await client.HeadDeviceAsync(new HeadDeviceParameters("1")),
                        "manual" => await client.HeadDeviceManualAsync(new HeadDeviceManualParameters("1")),
                        _ => await client.HeadDeviceLeafletAsync(new HeadDeviceLeafletParameters("1")),
                    };
                    return answer.IsSuccess ? $"ok {(int)answer.StatusCode}" : $"fail {(int)answer.StatusCode}";
                }
                catch (Exception ex)
                {
                    return "throws " + ex.GetType().Name;
                }
            }

            // An operation that answers a 200 with a file and a 202 with a page: whether an answer is a success
            public static async Task<string> InvoiceAsync(string landing)
            {
                using var http = new HttpClient(new BearerHandler { InnerHandler = new FollowingHandler(0, landing) }) { BaseAddress = new Uri("http://api.example/") };
                var client = new ErrorBodiesClient(http);
                try
                {
                    var invoice = await client.GetDeviceInvoiceAsync(new GetDeviceInvoiceParameters("1"));
                    return invoice.IsSuccess ? $"ok {(int)invoice.StatusCode}" : $"fail {(int)invoice.StatusCode}";
                }
                catch (Exception ex)
                {
                    return "throws " + ex.GetType().Name;
                }
            }

            // An operation that answers with a page: what it makes of the sign-in page a 302 lands on
            public static async Task<string> PageAsync(string operation)
            {
                using var http = new HttpClient(new BearerHandler { InnerHandler = new FollowingHandler(302, "sign-in") }) { BaseAddress = new Uri("http://api.example/") };
                var client = new ErrorBodiesClient(http);
                try
                {
                    Atc.Rest.Client.IEndpointResponse result = operation == "manual"
                        ? await client.GetDeviceManualAsync(new GetDeviceManualParameters("1"))
                        : await client.GetDeviceNotesAsync(new GetDeviceNotesParameters("1"));
                    return !result.IsSuccess
                        ? $"fail {(int)result.StatusCode}"
                        : result.Content.Contains("Sign in", StringComparison.Ordinal) ? "page" : "not the page";
                }
                catch (Exception ex)
                {
                    return "throws " + ex.GetType().Name;
                }
            }

            private static async Task<string> ListAsync(ErrorBodiesClient client, bool reason)
            {
                using var result = await client.ListDevicesAsync();
                if (!result.IsSuccess)
                {
                    return $"fail {(int)result.StatusCode}{(reason ? ": " + result.ErrorContent : string.Empty)}";
                }

                var items = 0;
                try
                {
                    await foreach (var item in result.Content!)
                    {
                        items++;
                    }
                }
                catch (Exception ex)
                {
                    return $"ok {(int)result.StatusCode}, then {ex.GetType().Name} while reading";
                }

                return $"ok {(int)result.StatusCode} items={items}";
            }

            private static string Describe(Atc.Rest.Client.IEndpointResponse result, bool reason)
                => result.IsSuccess
                    ? $"ok {(int)result.StatusCode}"
                    : $"fail {(int)result.StatusCode}{(reason ? ": " + result.Content : string.Empty)}";
        }
        """";

    /// <summary>
    /// The Throw style: "ok" (" items={n}" for a stream), "fail {status}" for its ApiException, else "throws {exception}"
    /// </summary>
    private const string TypedThrowProbeSource = """"
        namespace ErrorBodies.RuntimeTest;

        public static class RedirectProbe
        {
            public static Task<string> RunAsync(string operation, int redirect, string landing)
                => RunAsync(operation, "http://api.example/", new FollowingHandler(redirect, landing), reason: false);

            // A download that answers with a page: whether the file it reads is that page
            public static Task<string> DownloadAsync(string operation)
                => DownloadFromAsync(operation, "200:html");

            public static async Task<string> DownloadFromAsync(string operation, string landing)
            {
                using var http = new HttpClient(new BearerHandler { InnerHandler = new FollowingHandler(0, landing) }) { BaseAddress = new Uri("http://api.example/") };
                var client = new ErrorBodiesClient(http);
                try
                {
                    switch (operation)
                    {
                        case "report-stream":
                            using (var streamed = await client.StreamDeviceReportAsync(new StreamDeviceReportParameters("1")))
                            {
                                return FileText(await new System.IO.StreamReader(streamed.Content).ReadToEndAsync());
                            }

                        case "export":
                            return FileText(System.Text.Encoding.UTF8.GetString((await client.ExportDeviceAsync(new ExportDeviceParameters("1"))).Content));
                        case "summary":
                            return (await client.GetDeviceSummaryAsync(new GetDeviceSummaryParameters("1"))).File is { } summaryFile
                                ? FileText(System.Text.Encoding.UTF8.GetString(summaryFile.Content))
                                : "no file";
                        default:
                            return FileText(System.Text.Encoding.UTF8.GetString((await client.GetDeviceReportAsync(new GetDeviceReportParameters("1"))).Content));
                    }
                }
                catch (ApiException ex)
                {
                    return $"fail {(int)ex.StatusCode!}";
                }
                catch (Exception ex)
                {
                    return "throws " + ex.GetType().Name;
                }
            }

            private static string FileText(string content)
                => content.Contains("Not the API", StringComparison.Ordinal) ? "page" : "not the page";

            // A HEAD - of the JSON device, of the manual (a page its GET declares) or of the leaflet (a page it declares
            // itself): whether its answer, headers without a body, is a success
            public static async Task<string> HeadAsync(string operation, string landing)
            {
                using var http = new HttpClient(new BearerHandler { InnerHandler = new FollowingHandler(0, landing) }) { BaseAddress = new Uri("http://api.example/") };
                var client = new ErrorBodiesClient(http);
                try
                {
                    switch (operation)
                    {
                        case "device":
                            await client.HeadDeviceAsync(new HeadDeviceParameters("1"));
                            break;
                        case "manual":
                            await client.HeadDeviceManualAsync(new HeadDeviceManualParameters("1"));
                            break;
                        default:
                            await client.HeadDeviceLeafletAsync(new HeadDeviceLeafletParameters("1"));
                            break;
                    }

                    return "ok";
                }
                catch (ApiException ex)
                {
                    return $"fail {(int)ex.StatusCode!}";
                }
                catch (Exception ex)
                {
                    return "throws " + ex.GetType().Name;
                }
            }

            // An operation that answers a 200 with a file and a 202 with a page: whether an answer is a success
            public static async Task<string> InvoiceAsync(string landing)
            {
                using var http = new HttpClient(new BearerHandler { InnerHandler = new FollowingHandler(0, landing) }) { BaseAddress = new Uri("http://api.example/") };
                var client = new ErrorBodiesClient(http);
                try
                {
                    await client.GetDeviceInvoiceAsync(new GetDeviceInvoiceParameters("1"));
                    return "ok";
                }
                catch (ApiException ex)
                {
                    return $"fail {(int)ex.StatusCode!}";
                }
                catch (Exception ex)
                {
                    return "throws " + ex.GetType().Name;
                }
            }

            // An operation that answers with a page: what it makes of the sign-in page a 302 lands on
            public static async Task<string> PageAsync(string operation)
            {
                using var http = new HttpClient(new BearerHandler { InnerHandler = new FollowingHandler(302, "sign-in") }) { BaseAddress = new Uri("http://api.example/") };
                var client = new ErrorBodiesClient(http);
                try
                {
                    var content = operation == "manual"
                        ? await client.GetDeviceManualAsync(new GetDeviceManualParameters("1"))
                        : await client.GetDeviceNotesAsync(new GetDeviceNotesParameters("1"));
                    return content.Contains("Sign in", StringComparison.Ordinal) ? "page" : "not the page";
                }
                catch (ApiException ex)
                {
                    return $"fail {(int)ex.StatusCode!}";
                }
                catch (Exception ex)
                {
                    return "throws " + ex.GetType().Name;
                }
            }

            // Why the answer is no success: the content of the ApiException
            public static Task<string> ReasonAsync(string operation, int redirect, string landing)
                => RunAsync(operation, "http://api.example/", new FollowingHandler(redirect, landing), reason: true);

            // Against a real server, through the handler that follows redirects
            public static Task<string> RealAsync(string operation, string baseAddress)
                => RunAsync(operation, baseAddress, new SocketsHttpHandler(), reason: true);

            // Through a handler that sends a PUT, PATCH or DELETE as a POST (X-HTTP-Method-Override), to the API
            public static Task<string> OverrideAsync(string operation)
                => RunAsync(operation, "http://api.example/", new FollowingHandler(0, "api"), reason: false, overrideMethod: true);

            private static async Task<string> RunAsync(string operation, string baseAddress, HttpMessageHandler primaryHandler, bool reason, bool overrideMethod = false)
            {
                using var http = new HttpClient(new BearerHandler { InnerHandler = overrideMethod ? new MethodOverrideHandler { InnerHandler = primaryHandler } : primaryHandler }) { BaseAddress = new Uri(baseAddress) };
                var client = new ErrorBodiesClient(http);
                var device = new Device("1", "a");
                try
                {
                    switch (operation)
                    {
                        case "patch":
                            return (await client.PatchDeviceAsync(new PatchDeviceParameters("1", device))).Id == "1" ? "ok" : "wrong device";
                        case "copy":
                            return (await client.CopyDeviceAsync(new CopyDeviceParameters("1"))).Id == "1" ? "ok" : "wrong device";
                        case "list":
                            var items = 0;
                            await foreach (var item in client.ListDevicesAsync())
                            {
                                items++;
                            }

                            return $"ok items={items}";
                        case "get":
                            return (await client.GetDeviceAsync(new GetDeviceParameters("1"))).Id == "1" ? "ok" : "wrong device";
                        case "create":
                            return (await client.CreateDeviceAsync(new CreateDeviceParameters(device))).Id == "1" ? "ok" : "wrong device";
                        case "update":
                            return (await client.UpdateDeviceAsync(new UpdateDeviceParameters("1", device))).Id == "1" ? "ok" : "wrong device";
                        case "photo":
                            _ = await client.GetDevicePhotoAsync(new GetDevicePhotoParameters("1"));
                            return "ok";
                        case "archive":
                            await client.ArchiveDeviceAsync(new ArchiveDeviceParameters("1"));
                            return "ok";
                        default:
                            await client.DeleteDeviceAsync(new DeleteDeviceParameters("1"));
                            return "ok";
                    }
                }
                catch (ApiException ex)
                {
                    return $"fail {(int)ex.StatusCode!}{(reason ? ": " + ex.Content : string.Empty)}";
                }
                catch (Exception ex)
                {
                    return "throws " + ex.GetType().Name;
                }
            }
        }
        """";

    private static readonly string[] Operations = ["list", "get", "create", "update", "patch", "delete"];

    /// <summary>
    /// Every method a request is built with or sent as
    /// </summary>
    private static readonly string[] Methods = ["GET", "HEAD", "POST", "PUT", "PATCH", "DELETE", "OPTIONS", "QUERY"];

    private static readonly int[] Redirects = [0, .. ErrorResponseBodyRuntimeTests.RedirectStatusCodes];

    private static readonly string[] Landings = ["api", "401", "sign-in"];

    /// <summary>
    /// Every 2xx a body can come with (204 and 205 carry none)
    /// </summary>
    private static readonly int[] SuccessStatusCodes = [200, 201, 202, 203, 206, 207, 208, 226];

    public static TheoryData<string> Clients
        => new() { "EndpointPerOperation", "TypedClient Result", "TypedClient Throw" };

    [Theory]
    [MemberData(nameof(Clients))]
    public async Task AnswerAfterRedirect_IsSuccessOnlyWhenOperationWasPerformed(
        string client)
    {
        // Arrange
        var probe = Probe(client);
        var mismatches = new List<string>();

        // Act
        foreach (var operation in Operations)
        {
            foreach (var redirect in Redirects)
            {
                foreach (var landing in Landings)
                {
                    var actual = await RunAsync(probe, operation, redirect, landing);
                    var expected = Expected(client, operation, redirect, landing);
                    if (!string.Equals(actual, expected, StringComparison.Ordinal))
                    {
                        mismatches.Add($"{operation} after {(redirect == 0 ? "no redirect" : redirect.ToString(CultureInfo.InvariantCulture))} to {landing}: {actual} - expected {expected}");
                    }
                }
            }
        }

        // Assert
        Assert.True(mismatches.Count == 0, string.Join(Environment.NewLine, mismatches));
    }

    [Theory]
    [MemberData(nameof(Clients))]
    public async Task SuccessStatusWithAPage_IsFailure(string client)
    {
        // Arrange
        var probe = Probe(client);
        var mismatches = new List<string>();

        // Act
        foreach (var operation in new[] { "list", "get" })
        {
            foreach (var status in SuccessStatusCodes)
            {
                foreach (var body in new[] { "html", "json", "jsontext" })
                {
                    var landing = $"{status.ToString(CultureInfo.InvariantCulture)}:{body}";
                    var actual = await RunAsync(probe, operation, redirect: 0, landing);
                    var expected = body == "html"
                        ? Failure(client, status)
                        : Success(client, operation, status, declared: status == 200);
                    if (!string.Equals(actual, expected, StringComparison.Ordinal))
                    {
                        mismatches.Add($"{operation} answered {landing}: {actual} - expected {expected}");
                    }
                }
            }
        }

        // Assert
        Assert.True(mismatches.Count == 0, string.Join(Environment.NewLine, mismatches));
    }

    [Theory]
    [MemberData(nameof(Clients))]
    public async Task FileAfterRedirect_IsSuccessOnlyWhenItIsNoPage(
        string client)
    {
        // Arrange
        var probe = Probe(client);
        var mismatches = new List<string>();

        // Act
        foreach (var redirect in Redirects)
        {
            foreach (var landing in new[] { "api", "401", "sign-in" })
            {
                var actual = await RunAsync(probe, "photo", redirect, landing);
                var expected = landing switch
                {
                    "api" => Success(client, "photo", 200, declared: true),
                    "401" => Failure(client, 401),
                    _ => Failure(client, 200),
                };

                if (!string.Equals(actual, expected, StringComparison.Ordinal))
                {
                    mismatches.Add($"photo after {(redirect == 0 ? "no redirect" : redirect.ToString(CultureInfo.InvariantCulture))} to {landing}: {actual} - expected {expected}");
                }
            }
        }

        // Assert
        Assert.True(mismatches.Count == 0, string.Join(Environment.NewLine, mismatches));
    }

    public static TheoryData<string, string, int, string, string> Reasons
    {
        get
        {
            var data = new TheoryData<string, string, int, string, string>();

            foreach (var client in new[] { "EndpointPerOperation", "TypedClient Result", "TypedClient Throw" })
            {
                data.Add(client, "create", 302, "api", "The POST request was sent on as a GET request to https://api.example/devices when the client followed a redirect: the server did not perform the operation.");
                data.Add(client, "delete", 303, "api", "The DELETE request was sent on as a GET request to https://api.example/devices/1 when the client followed a redirect: the server did not perform the operation.");
                data.Add(client, "get", 0, "200:html", "The 200 answer from http://api.example/devices/1 is text/html, not the application/json the operation answers a 200 with.");
                data.Add(client, "list", 302, "sign-in", "The 200 answer from https://login.example/sign-in is text/html, not the application/json the operation answers a 200 with.");
                data.Add(client, "photo", 302, "sign-in", "The 200 answer from https://login.example/sign-in is text/html, not the application/octet-stream the operation answers a 200 with.");
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Reasons))]
    public async Task UnansweredFailure_SaysWhy(
        string client,
        string operation,
        int redirect,
        string landing,
        string reason)
    {
        // Arrange
        var probe = ProbeType(client).GetMethod("ReasonAsync")!;

        // Act
        var actual = await (Task<string>)probe.Invoke(null, [operation, redirect, landing])!;

        // Assert
        Assert.Equal("fail 200: " + reason, actual);
    }

    /// <summary>
    /// An answer that is not the operation's keeps its status, but is not the operation's success: the result's status flag
    /// of that success is not set (OkContent and the like are not there to read), the same answer straight from the API is
    /// </summary>
    [Theory]
    [InlineData("list", "IsOk")]
    [InlineData("get", "IsOk")]
    [InlineData("create", "IsCreated")]
    [InlineData("update", "IsOk")]
    [InlineData("delete", "IsNoContent")]
    [InlineData("photo", "IsOk")]
    public async Task EndpointPerOperation_UnansweredSuccess_SetsNoSuccessFlag(
        string operation,
        string flag)
    {
        // Arrange
        var probe = ProbeType("EndpointPerOperation").GetMethod("SuccessFlagAsync")!;

        // Act
        var signIn = await (Task<string>)probe.Invoke(null, [operation, 302, "sign-in"])!;
        var api = await (Task<string>)probe.Invoke(null, [operation, 0, "api"])!;

        // Assert
        Assert.Equal("none", signIn);
        Assert.Equal(flag, api);
    }

    /// <summary>
    /// A success that is not the operation's, for an operation with a default error (ProblemDetails): the default error,
    /// whose problem says why
    /// </summary>
    [Fact]
    public async Task EndpointPerOperation_UnansweredSuccess_IsTheDefaultError()
    {
        // Arrange
        var probe = ProbeType("EndpointPerOperation").GetMethod("SuccessFlagAsync")!;

        // Act
        var signIn = await (Task<string>)probe.Invoke(null, ["status", 302, "sign-in"])!;
        var api = await (Task<string>)probe.Invoke(null, ["status", 0, "api"])!;

        // Assert
        Assert.Equal("IsDefaultError: The 200 answer from https://login.example/sign-in is text/html, not the application/json the operation answers a 200 with.", signIn);
        Assert.Equal("IsOk", api);
    }

    /// <summary>
    /// An operation that answers with a page (text/html, or a range that takes it: text/*) reads a page as its answer -
    /// also the sign-in page a redirect lands on
    /// </summary>
    [Theory]
    [MemberData(nameof(Clients))]
    public async Task DeclaredPage_IsTheAnswer(string client)
    {
        // Arrange
        var probe = ProbeType(client).GetMethod("PageAsync")!;

        // Act
        var manual = await (Task<string>)probe.Invoke(null, ["manual"])!;
        var notes = await (Task<string>)probe.Invoke(null, ["notes"])!;

        // Assert
        Assert.Equal("page", manual);
        Assert.Equal("page", notes);
    }

    /// <summary>
    /// A download that declares a page (text/html), or a range that takes one (*/*), reads a page as its file - streamed
    /// or not, and beside a model: the HTML file it declares is no sign-in page
    /// </summary>
    [Theory]
    [MemberData(nameof(Clients))]
    public async Task DeclaredPageDownload_IsTheAnswer(string client)
    {
        // Arrange
        var probe = ProbeType(client).GetMethod("DownloadAsync")!;
        var mismatches = new List<string>();

        // Act
        foreach (var operation in new[] { "report", "report-stream", "export", "summary" })
        {
            var actual = await (Task<string>)probe.Invoke(null, [operation])!;
            if (!string.Equals(actual, "page", StringComparison.Ordinal))
            {
                mismatches.Add($"{operation}: {actual}");
            }
        }

        // Assert
        Assert.True(mismatches.Count == 0, string.Join(Environment.NewLine, mismatches));
    }

    /// <summary>
    /// An operation that declares a redirect of its own (a post/redirect/get) answers where its redirect leads: the
    /// request the client sends on is the one it expects, so the answer is a success - one the operation does not declare
    /// </summary>
    [Theory]
    [MemberData(nameof(Clients))]
    public async Task DeclaredRedirect_AnswersWhereItLeads(string client)
    {
        // Arrange
        var probe = Probe(client);
        var mismatches = new List<string>();

        // Act
        foreach (var redirect in ErrorResponseBodyRuntimeTests.RedirectStatusCodes)
        {
            // A POST goes on as a GET after a 301, 302 or 303 (the API answers 200), and as itself after a 307 or 308 (201)
            var status = redirect is 301 or 302 or 303 ? 200 : 201;
            var actual = await RunAsync(probe, "archive", redirect, "api");
            var expected = Success(client, "archive", status, declared: false);
            if (!string.Equals(actual, expected, StringComparison.Ordinal))
            {
                mismatches.Add($"after {redirect.ToString(CultureInfo.InvariantCulture)}: {actual} - expected {expected}");
            }
        }

        // Assert
        Assert.Empty(mismatches);
    }

    /// <summary>
    /// A request a handler of the client's sends as another method - a PUT, a PATCH or a DELETE sent as a POST with
    /// X-HTTP-Method-Override - is still the operation's: a followed redirect only ever sends a request on as a GET
    /// </summary>
    [Theory]
    [MemberData(nameof(Clients))]
    public async Task MethodOverride_IsTheOperationsRequest(string client)
    {
        // Arrange
        var probe = ProbeType(client).GetMethod("OverrideAsync")!;
        var mismatches = new List<string>();

        // Act
        foreach (var operation in new[] { "update", "patch", "delete" })
        {
            var actual = await (Task<string>)probe.Invoke(null, [operation])!;
            var expected = Success(client, operation, DeclaredStatus(operation), declared: true);
            if (!string.Equals(actual, expected, StringComparison.Ordinal))
            {
                mismatches.Add($"{operation}: {actual} - expected {expected}");
            }
        }

        // Assert
        Assert.Empty(mismatches);
    }

    /// <summary>
    /// The check itself (ApiRequest.Unanswered), for every method an operation's request is built with and every method
    /// it is sent as: it went on as another method only when it went on as a GET - the one method a followed redirect
    /// changes a request to
    /// </summary>
    [Fact]
    public void Unanswered_IsAnotherMethodOnlyWhenSentOnAsAGet()
    {
        // Arrange
        var unanswered = Unanswered();
        var mismatches = new List<string>();

        // Act
        foreach (var built in Methods)
        {
            foreach (var sent in Methods)
            {
                using var response = new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("{}", Encoding.UTF8, "application/json"),
                    RequestMessage = new HttpRequestMessage(new HttpMethod(sent), "https://api.example/devices/1"),
                };

                var reason = (string?)unanswered.Invoke(null, [response, new HttpMethod(built), Answers(("200", "application/json"))]);
                var expected = sent == "GET" && built != "GET";
                if (reason is not null != expected)
                {
                    mismatches.Add($"built {built}, sent {sent}: {reason ?? "the answer"} - expected {(expected ? "not the answer" : "the answer")}");
                }
            }
        }

        // Assert
        Assert.Empty(mismatches);
    }

    /// <summary>
    /// Every success status with a page whose length the response does not tell (read as far as the headers, as a
    /// stream is): not the answer of an operation that answers with JSON - but for 204 and 205, which carry no body,
    /// whatever their Content-Type says
    /// </summary>
    [Fact]
    public void Unanswered_JudgesNoBodilessSuccessAsAPage()
    {
        // Arrange
        var unanswered = Unanswered();
        var mismatches = new List<string>();

        // Act
        for (var status = 200; status < 300; status++)
        {
            using var response = new HttpResponseMessage((HttpStatusCode)status)
            {
                Content = new UnknownLengthContent("text/html"),
                RequestMessage = new HttpRequestMessage(HttpMethod.Get, "https://api.example/devices/1"),
            };

            Assert.Null(response.Content.Headers.ContentLength);
            var reason = (string?)unanswered.Invoke(null, [response, HttpMethod.Get, Answers(("200", "application/json"))]);
            var expected = status is not (204 or 205);
            if (reason is not null != expected)
            {
                mismatches.Add($"{status.ToString(CultureInfo.InvariantCulture)}: {reason ?? "the answer"} - expected {(expected ? "not the answer" : "the answer")}");
            }
        }

        // Assert
        Assert.Empty(mismatches);
    }

    /// <summary>
    /// The check goes by the media types the operation answers the status with - a status it declares without content is
    /// answered with none, and so is one it does not declare. A page with every success status (204 and 205 carry no
    /// body, whatever their Content-Type says)
    /// </summary>
    [Fact]
    public void Unanswered_GoesByTheMediaTypesOfTheStatus()
    {
        // Arrange
        var unanswered = Unanswered();
        var mismatches = new List<string>();
        var cases = new (string Name, (string StatusCode, string MediaType)[] StatusAnswers, Func<int, bool> IsAnswer)[]
        {
            ("a PDF for a 200, a page for a 202", Answers(("200", "application/pdf"), ("202", "text/html")), status => status == 202),
            ("JSON for a 200, a page or a range of one for a 201, a 202 and a 203", Answers(("200", "application/json"), ("201", "text/html"), ("202", "text/*"), ("203", "*/*")), status => status is 201 or 202 or 203),
            ("any media type for a 201", Answers(("201", "*/*")), status => status == 201),
        };

        // Act
        foreach (var (name, answers, isAnswer) in cases)
        {
            for (var status = 200; status < 300; status++)
            {
                using var response = new HttpResponseMessage((HttpStatusCode)status)
                {
                    Content = new StringContent("<!DOCTYPE html><html><body>Not the API</body></html>", Encoding.UTF8, "text/html"),
                    RequestMessage = new HttpRequestMessage(HttpMethod.Get, "https://api.example/devices/1/invoice"),
                };

                var reason = (string?)unanswered.Invoke(null, [response, HttpMethod.Get, answers]);
                var expected = !isAnswer(status) && status is not (204 or 205);
                if (reason is not null != expected)
                {
                    mismatches.Add($"{name}, {status.ToString(CultureInfo.InvariantCulture)}: {reason ?? "the answer"} - expected {(expected ? "not the answer" : "the answer")}");
                }
            }
        }

        // Assert
        Assert.Empty(mismatches);
    }

    /// <summary>
    /// The reason says which media types the operation answers the status with
    /// </summary>
    [Theory]
    [InlineData(200, "The 200 answer from https://api.example/devices/1/invoice is text/html, not the application/pdf the operation answers a 200 with.")]
    [InlineData(203, "The 203 answer from https://api.example/devices/1/invoice is text/html, and the operation does not answer a 203 with content.")]
    public void Unanswered_SaysWhatTheOperationAnswersTheStatusWith(
        int status,
        string expected)
    {
        // Arrange
        var unanswered = Unanswered();
        using var response = new HttpResponseMessage((HttpStatusCode)status)
        {
            Content = new StringContent("<!DOCTYPE html><html><body>Not the API</body></html>", Encoding.UTF8, "text/html"),
            RequestMessage = new HttpRequestMessage(HttpMethod.Get, "https://api.example/devices/1/invoice"),
        };

        // Act
        var reason = (string?)unanswered.Invoke(null, [response, HttpMethod.Get, Answers(("200", "application/pdf"), ("202", "text/html"))]);

        // Assert
        Assert.Equal(expected, reason);
    }

    /// <summary>
    /// The reason names the address without its query, fragment or user info: the signature of a presigned address is a
    /// credential, and a reason ends up in logs
    /// </summary>
    [Fact]
    public void Unanswered_NamesTheAddressWithoutItsQuery()
    {
        // Arrange
        var unanswered = Unanswered();
        const string address = "https://user:secret@files.example:8443/blobs/report.pdf?sv=1&sig=abc#page";
        using var sentOn = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("{}", Encoding.UTF8, "application/json"),
            RequestMessage = new HttpRequestMessage(HttpMethod.Get, address),
        };
        using var page = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("<html></html>", Encoding.UTF8, "text/html"),
            RequestMessage = new HttpRequestMessage(HttpMethod.Get, address),
        };
        using var relativePage = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("<html></html>", Encoding.UTF8, "text/html"),
            RequestMessage = new HttpRequestMessage(HttpMethod.Get, new Uri("sign-in?sig=abc", UriKind.Relative)),
        };

        // Act
        var sentOnReason = (string?)unanswered.Invoke(null, [sentOn, HttpMethod.Post, Answers(("200", "application/json"))]);
        var pageReason = (string?)unanswered.Invoke(null, [page, HttpMethod.Get, Answers(("200", "application/json"))]);
        var relativePageReason = (string?)unanswered.Invoke(null, [relativePage, HttpMethod.Get, Answers(("200", "application/json"))]);

        // Assert
        Assert.Equal("The POST request was sent on as a GET request to https://files.example:8443/blobs/report.pdf when the client followed a redirect: the server did not perform the operation.", sentOnReason);
        Assert.Equal("The 200 answer from https://files.example:8443/blobs/report.pdf is text/html, not the application/json the operation answers a 200 with.", pageReason);
        Assert.Equal("The 200 answer from sign-in is text/html, not the application/json the operation answers a 200 with.", relativePageReason);
    }

    /// <summary>
    /// The answer to a HEAD has no body, but its headers are the page's: a HEAD that a followed redirect took to a
    /// sign-in page is answered with the page's Content-Type - not the operation's answer (an existence check must not
    /// say the device exists). Its length is nothing to go by: a HEAD has no body, and HttpClient makes the length 0 once
    /// the answer is buffered. A 204 and a 205 are no page, and a JSON answer is the operation's.
    /// </summary>
    [Fact]
    public void Unanswered_JudgesTheAnswerToAHeadByItsHeaders()
    {
        // Arrange
        var unanswered = Unanswered();
        var mismatches = new List<string>();

        // Act
        for (var status = 200; status < 300; status++)
        {
            foreach (var (mediaType, length) in new[] { ("text/html", 1234L), ("application/xhtml+xml", 1234L), ("text/html", 0L), ("application/json", 1234L) })
            {
                using var response = new HttpResponseMessage((HttpStatusCode)status)
                {
                    Content = new ByteArrayContent([]),
                    RequestMessage = new HttpRequestMessage(HttpMethod.Head, "https://login.example/sign-in"),
                };
                response.Content.Headers.ContentType = new MediaTypeHeaderValue(mediaType);
                response.Content.Headers.ContentLength = length;

                var reason = (string?)unanswered.Invoke(null, [response, HttpMethod.Head, Answers(("200", "application/json"))]);
                var expected = mediaType != "application/json" && status is not (204 or 205);
                if (reason is not null != expected)
                {
                    mismatches.Add($"{status.ToString(CultureInfo.InvariantCulture)} {mediaType} of {length.ToString(CultureInfo.InvariantCulture)}: {reason ?? "the answer"} - expected {(expected ? "not the answer" : "the answer")}");
                }
            }
        }

        // Assert
        Assert.Empty(mismatches);
    }

    /// <summary>
    /// A real server: the answer .NET gives a HEAD that it followed to a sign-in page keeps the page's Content-Type and
    /// length, so the check sees the page
    /// </summary>
    [Fact]
    public async Task Unanswered_AHeadARealServerRedirectsToASignInPage_IsNoAnswer()
    {
        // Arrange
        var unanswered = Unanswered();
        await using var server = await RedirectingServer.StartAsync();
        using var client = new HttpClient { BaseAddress = server.BaseAddress };

        // Act
        using var request = new HttpRequestMessage(HttpMethod.Head, "devices/2");
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        var reason = (string?)unanswered.Invoke(null, [response, HttpMethod.Head, Answers()]);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal($"The 200 answer from {server.BaseAddress}sign-in is text/html, and the operation does not answer a 200 with content.", reason);
        Assert.Equal(["HEAD /devices/2 authorization=no", "HEAD /sign-in authorization=no"], server.Requests);
    }

    /// <summary>
    /// The answer to a HEAD has no body, and HttpClient makes its length 0 once the answer is buffered - by a handler of
    /// the caller's that reads it - also when the server told none, as a page written as it is made does not. A HEAD is
    /// judged by its Content-Type, not by its length: a HEAD that landed on a sign-in page is no answer, whatever length
    /// it says or is given
    /// </summary>
    [Theory]
    [InlineData("devices/3", false)]
    [InlineData("devices/3", true)]
    [InlineData("devices/4", false)]
    public async Task Unanswered_AHeadThatLandedOnAPage_IsNoAnswerWhateverItsLength(
        string path,
        bool buffered)
    {
        // Arrange
        var unanswered = Unanswered();
        await using var server = await RedirectingServer.StartAsync();
        using var client = new HttpClient { BaseAddress = server.BaseAddress };

        // Act
        using var request = new HttpRequestMessage(HttpMethod.Head, path);
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        if (buffered)
        {
            // What a handler that logs the answer does: its length is 0 from now on
            await response.Content.LoadIntoBufferAsync(TestContext.Current.CancellationToken);
        }

        var reason = (string?)unanswered.Invoke(null, [response, HttpMethod.Head, Answers()]);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.NotNull(reason);
    }

    /// <summary>
    /// An XHTML page for an operation that answers with a model or with a file of any media type: XML is read as the
    /// model, not as the file, so the page is not the operation's answer - a failure, not the page read as the model
    /// </summary>
    [Theory]
    [MemberData(nameof(Clients))]
    public async Task XhtmlPageBesideAModel_IsFailure(string client)
    {
        // Arrange
        var probe = ProbeType(client).GetMethod("DownloadFromAsync")!;

        // Act
        var actual = await (Task<string>)probe.Invoke(null, ["summary", "200:xhtml"])!;

        // Assert
        Assert.Equal("fail 200", actual);
    }

    /// <summary>
    /// A file beside a model is read for a 200 only: a 201 that declares a model or a file of any media type reads the
    /// model, so a page there is no answer - a failure, not the page read as the model
    /// </summary>
    [Theory]
    [MemberData(nameof(Clients))]
    public async Task PageBesideTheModelOfAnotherSuccess_IsFailure(
        string client)
    {
        // Arrange
        var probe = Probe(client);

        // Act
        var page = await RunAsync(probe, "copy", redirect: 0, "201:html");
        var api = await RunAsync(probe, "copy", redirect: 0, "api");

        // Assert
        Assert.Equal(Failure(client, 201), page);
        Assert.Equal(Success(client, "copy", 201, declared: true), api);
    }

    /// <summary>
    /// The answer to a HEAD has the headers of the GET's, without its body. A HEAD whose page the specification
    /// declares - for the GET of its path (a HEAD declares no content), or for the HEAD itself - is answered with the
    /// page's headers, and that is its answer, for the status it is declared for; the HEAD of a JSON device answered with
    /// a page's headers landed somewhere else
    /// </summary>
    [Theory]
    [MemberData(nameof(Clients))]
    public async Task Head_IsAnsweredWithTheHeadersOfItsPage(string client)
    {
        // Arrange
        var probe = ProbeType(client).GetMethod("HeadAsync")!;
        var ok = client == "TypedClient Throw" ? "ok" : "ok 200";
        var mismatches = new List<string>();

        // Act
        foreach (var operation in new[] { "device", "manual", "leaflet" })
        {
            foreach (var status in SuccessStatusCodes)
            {
                var actual = await (Task<string>)probe.Invoke(null, [operation, $"{status.ToString(CultureInfo.InvariantCulture)}:html"])!;
                var expected = operation != "device" && status == 200 ? ok : Failure(client, status);
                if (!string.Equals(actual, expected, StringComparison.Ordinal))
                {
                    mismatches.Add($"HEAD {operation} {status.ToString(CultureInfo.InvariantCulture)} text/html: {actual} - expected {expected}");
                }
            }
        }

        var json = await (Task<string>)probe.Invoke(null, ["device", "200:json"])!;
        if (!string.Equals(json, ok, StringComparison.Ordinal))
        {
            mismatches.Add($"HEAD device 200 application/json: {json} - expected {ok}");
        }

        // Assert
        Assert.Empty(mismatches);
    }

    /// <summary>
    /// A page the operation answers one status with is no answer with another: an operation that answers a 200 with a
    /// PDF and a 202 with a page reads the page for the 202 only - with any other success status (one it declares with
    /// the file, or one it does not declare) the page is a failure, not the page read as the PDF
    /// </summary>
    [Theory]
    [MemberData(nameof(Clients))]
    public async Task PageOfAnotherStatus_IsFailure(string client)
    {
        // Arrange
        var probe = ProbeType(client).GetMethod("InvoiceAsync")!;
        var mismatches = new List<string>();

        // Act
        foreach (var status in SuccessStatusCodes)
        {
            var actual = await (Task<string>)probe.Invoke(null, [$"{status.ToString(CultureInfo.InvariantCulture)}:html"])!;
            var expected = status == 202
                ? client == "TypedClient Throw" ? "ok" : "ok 202"
                : Failure(client, status);
            if (!string.Equals(actual, expected, StringComparison.Ordinal))
            {
                mismatches.Add($"{status.ToString(CultureInfo.InvariantCulture)} text/html: {actual} - expected {expected}");
            }
        }

        // Assert
        Assert.Empty(mismatches);
    }

    /// <summary>
    /// A real server and the handler HttpClient follows redirects with: what the stub handler does is what .NET does - a
    /// POST goes on as a GET after a 302, a PUT stays a PUT after a 307, a GET follows a 301, and none of them keeps the
    /// Authorization header
    /// </summary>
    [Theory]
    [MemberData(nameof(Clients))]
    public async Task RealRedirect_IsFollowedTheWayTheStubFollowsIt(
        string client)
    {
        // Arrange
        var probe = ProbeType(client).GetMethod("RealAsync")!;
        await using var server = await RedirectingServer.StartAsync();
        var baseAddress = server.BaseAddress.ToString();

        // Act
        var create = await (Task<string>)probe.Invoke(null, ["create", baseAddress])!;
        var get = await (Task<string>)probe.Invoke(null, ["get", baseAddress])!;
        var update = await (Task<string>)probe.Invoke(null, ["update", baseAddress])!;

        // Assert
        Assert.Equal($"fail 200: The POST request was sent on as a GET request to {baseAddress}sign-in when the client followed a redirect: the server did not perform the operation.", create);
        Assert.Equal(Success(client, "get", 200, declared: true), get);
        Assert.Equal(Success(client, "update", 200, declared: true), update);
        Assert.Equal(
            [
                "POST /devices authorization=yes",
                "GET /sign-in authorization=no",
                "GET /devices/1 authorization=yes",
                "GET /moved/devices/1 authorization=no",
                "PUT /devices/1 authorization=yes",
                "PUT /moved/devices/1 authorization=no",
            ],
            server.Requests);
    }

    /// <summary>
    /// The result for the answer the request got: the operation's own only when the server got the operation's request
    /// </summary>
    private static string Expected(
        string client,
        string operation,
        int redirect,
        string landing)
    {
        var method = operation switch
        {
            "list" or "get" => "GET",
            "create" => "POST",
            "update" => "PUT",
            "patch" => "PATCH",
            _ => "DELETE",
        };

        var sentAs = (redirect is 301 or 302 && method == "POST") || (redirect == 303 && method != "GET")
            ? "GET"
            : method;

        return landing switch
        {
            "401" => Failure(client, 401),
            "sign-in" => Failure(client, sentAs == "GET" ? 200 : 405),
            _ when sentAs != method => Failure(client, 200),
            _ => Success(client, operation, DeclaredStatus(operation), declared: true),
        };
    }

    private static int DeclaredStatus(string operation)
        => operation switch
        {
            "create" => 201,
            "delete" => 204,
            _ => 200,
        };

    private static string Success(
        string client,
        string operation,
        int status,
        bool declared)
    {
        var items = operation == "list" ? " items=1" : string.Empty;
        return client switch
        {
            "TypedClient Throw" => "ok" + items,
            "TypedClient Result" => $"ok {status.ToString(CultureInfo.InvariantCulture)}{items}",
            _ => $"ok {status.ToString(CultureInfo.InvariantCulture)}{(declared ? string.Empty : " undeclared")}{items}",
        };
    }

    private static string Failure(
        string client,
        int status)
        => $"fail {status.ToString(CultureInfo.InvariantCulture)}";

    private static Task<string> RunAsync(
        MethodInfo probe,
        string operation,
        int redirect,
        string landing)
        => (Task<string>)probe.Invoke(null, [operation, redirect, landing])!;

    private static MethodInfo Probe(string client)
        => ProbeType(client).GetMethod("RunAsync")!;

    /// <summary>
    /// The generated ApiRequest.Unanswered(response, method, mediaTypes)
    /// </summary>
    private static (string StatusCode, string MediaType)[] Answers(
        params (string StatusCode, string MediaType)[] answers)
        => answers;

    private static MethodInfo Unanswered()
        => ProbeType("EndpointPerOperation").Assembly
            .GetType("ErrorBodies.Generated.ApiRequest", throwOnError: true)!
            .GetMethod("Unanswered")!;

    private static Type ProbeType(string client)
    {
        // Standard validation: an operation may answer with more than one success (Strict reports ATC_API_OPR018)
        var (marker, probeSource) = client switch
        {
            "TypedClient Result" => ("""{ "generationMode": "TypedClient", "typedClientResultStyle": "Result", "validateSpecificationStrategy": "Standard" }""", TypedResultProbeSource),
            "TypedClient Throw" => ("""{ "generationMode": "TypedClient", "typedClientResultStyle": "Throw", "validateSpecificationStrategy": "Standard" }""", TypedThrowProbeSource),
            _ => ("""{ "generationMode": "EndpointPerOperation", "validateSpecificationStrategy": "Standard" }""", OperationProbeSource),
        };

        var sources = ErrorResponseBodyRuntimeTests.Generate(new ApiClientGenerator(), ".atc-rest-api-client", marker, includeMinimalApi: false, Yaml);
        sources.Add(("RedirectStubs.cs", WithUsings(sources, StubSource)));
        sources.Add(("RedirectProbe.cs", probeSource));
        return CompilationVerificationHarness
            .EmitAndLoad(sources)
            .GetType("ErrorBodies.RuntimeTest.RedirectProbe", throwOnError: true)!;
    }

    /// <summary>
    /// The probe sees every generated namespace
    /// </summary>
    private static string WithUsings(
        List<(string HintName, string Source)> sources,
        string probe)
        => string.Join(
               Environment.NewLine,
               sources
                   .Select(s => Regex.Match(s.Source, @"^namespace (?<ns>[\w.]+);", RegexOptions.Multiline | RegexOptions.ExplicitCapture, TimeSpan.FromSeconds(1)).Groups["ns"].Value)
                   .Where(ns => ns.Length > 0)
                   .Distinct(StringComparer.Ordinal)
                   .Select(ns => $"global using {ns};")) +
           Environment.NewLine +
           probe;

    /// <summary>
    /// A body whose length is not known before it is read: no Content-Length, as a response read as far as its headers
    /// </summary>
    private sealed class UnknownLengthContent : HttpContent
    {
        public UnknownLengthContent(string mediaType)
            => Headers.ContentType = new MediaTypeHeaderValue(mediaType);

        protected override Task SerializeToStreamAsync(
            Stream stream,
            TransportContext? context)
            => Task.CompletedTask;

        protected override bool TryComputeLength(out long length)
        {
            length = 0;
            return false;
        }
    }

    /// <summary>
    /// A server that redirects as an API behind a sign-in or a move does: POST /devices to a sign-in page (302), GET and
    /// PUT /devices/1 to /moved/devices/1 (301 and 307), and records each request it gets with whether it had an
    /// Authorization header.
    /// </summary>
    private sealed class RedirectingServer : IAsyncDisposable
    {
        private const string DeviceJson = "{\"id\":\"1\",\"name\":\"a\"}";

        private const string SignInPage = "<!DOCTYPE html><html><body><h1>Sign in</h1></body></html>";

        private readonly WebApplication app;
        private readonly ConcurrentQueue<string> requests;

        private RedirectingServer(
            WebApplication app,
            ConcurrentQueue<string> requests)
        {
            this.app = app;
            this.requests = requests;
            BaseAddress = new Uri(app.Urls.First() + "/");
        }

        public Uri BaseAddress { get; }

        public IReadOnlyList<string> Requests
            => [.. requests];

        public static async Task<RedirectingServer> StartAsync()
        {
            var builder = WebApplication.CreateSlimBuilder();
            builder.Logging.ClearProviders();
            var webApp = builder.Build();
            webApp.Urls.Add("http://127.0.0.1:0");

            var received = new ConcurrentQueue<string>();
            webApp.Run(async context =>
            {
                var request = context.Request;
                received.Enqueue($"{request.Method} {request.Path} authorization={(request.Headers.Authorization.Count > 0 ? "yes" : "no")}");

                switch (request.Method, request.Path.Value)
                {
                    case ("POST", "/devices"):
                        context.Response.Redirect("/sign-in");
                        break;
                    case ("HEAD", "/devices/2"):
                        context.Response.Redirect("/sign-in");
                        break;
                    case ("HEAD", "/devices/3"):
                        context.Response.Redirect("/sign-in/streamed");
                        break;
                    case ("HEAD", "/devices/4"):
                        context.Response.Redirect("/sign-in/empty");
                        break;
                    case ("HEAD", "/sign-in/streamed"):
                        // The headers of a page written as it is made: no length
                        context.Response.ContentType = "text/html";
                        await context.Response.StartAsync(context.RequestAborted);
                        break;
                    case ("HEAD", "/sign-in/empty"):
                        context.Response.ContentType = "text/html";
                        context.Response.ContentLength = 0;
                        break;
                    case ("GET", "/sign-in"):
                        context.Response.ContentType = "text/html";
                        await context.Response.WriteAsync(SignInPage, context.RequestAborted);
                        break;
                    case ("HEAD", "/sign-in"):
                        // The page's headers, without the page
                        context.Response.ContentType = "text/html";
                        context.Response.ContentLength = SignInPage.Length;
                        break;
                    case ("GET", "/devices/1"):
                        context.Response.Redirect("/moved/devices/1", permanent: true);
                        break;
                    case ("PUT", "/devices/1"):
                        context.Response.Redirect("/moved/devices/1", permanent: false, preserveMethod: true);
                        break;
                    case ("GET" or "PUT", "/moved/devices/1"):
                        context.Response.ContentType = "application/json";
                        await context.Response.WriteAsync(DeviceJson, context.RequestAborted);
                        break;
                    default:
                        context.Response.StatusCode = StatusCodes.Status404NotFound;
                        break;
                }
            });

            await webApp.StartAsync(TestContext.Current.CancellationToken);
            return new RedirectingServer(webApp, received);
        }

        public async ValueTask DisposeAsync()
        {
            await app.StopAsync(CancellationToken.None);
            await app.DisposeAsync();
        }
    }
}