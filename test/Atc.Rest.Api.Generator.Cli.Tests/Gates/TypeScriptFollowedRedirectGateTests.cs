// ReSharper disable StringLiteralTypo
namespace Atc.Rest.Api.Generator.Cli.Tests.Gates;

/// <summary>
/// Runtime gate for what the generated clients (Fetch and Axios) make of the answer they get after they followed a
/// redirect, called through their generated operations against a Node http server. A sign-in in front of an API sends
/// every request to its page (303: as a GET), and the page is no operation's answer: a <c>parseError</c> whose error
/// names the page - for a JSON model, a file download, an operation without a body, a POST, a PUT and a DELETE alike.
/// A redirect alone is no failure: an API that moved (307: the same method and body) answers every operation. An
/// operation that declares HTML reads the page, and a range only the pages in it (<c>text/*</c> takes HTML, not XHTML).
/// Beside a 200's model, a file of any media type takes the HTML page as the file - a Blob, as any file there - and
/// XHTML is read as the model, so it is no answer. A page is read for a status the operation answers with one, and no
/// other. A 204 or a 205 carries no body, whatever its Content-Type says. The
/// error names the address without its query (a presigned address's signature is a credential).
/// Self-skips without a Node toolchain, but fails under CI where Node is provisioned.
/// </summary>
[Trait("Category", "TypeScriptToolchain")]
public sealed class TypeScriptFollowedRedirectGateTests
{
    [Fact]
    public void GeneratedClients_AfterAFollowedRedirect_APageIsNoSuccess()
    {
        if (!NodeToolchain.IsAvailable(out var skipReason))
        {
            if (IsContinuousIntegration())
            {
                Assert.Fail(skipReason + " (running under CI where the gate is required)");
            }

            Assert.Skip(skipReason);
        }

        var doc = OpenApiDocumentHelper.TryParseYaml(SpecYaml, "Redirects.yaml", out var document)
            ? document
            : null;
        Assert.NotNull(doc);

        var workDir = Path.Combine(Path.GetTempPath(), "atc-followed-redirect", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workDir);

        try
        {
            GenerateClient(doc, Path.Combine(workDir, "fetch"), TypeScriptHttpClient.Fetch);
            GenerateClient(doc, Path.Combine(workDir, "axios"), TypeScriptHttpClient.Axios);

            File.WriteAllText(Path.Combine(workDir, "package.json"), PackageJson);
            File.WriteAllText(Path.Combine(workDir, "harness.mts"), Harness);

            NodeWorkspace.Link(workDir);

            var run = NodeToolchain.RunNpx(
                "tsx harness.mts",
                workDir,
                TimeSpan.FromMinutes(3));

            Assert.True(
                run.ExitCode == 0,
                $"Generated client followed-redirect gate failed (exit {run.ExitCode}):\n{run.Output}");
        }
        finally
        {
            TryDeleteDirectory(workDir);
        }
    }

    private const string SpecYaml = """
        openapi: 3.1.0
        info:
          title: Redirects
          version: 1.0.0
        paths:
          /devices:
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
          /devices/{id}/sheet:
            parameters:
              - name: id
                in: path
                required: true
                schema:
                  type: string
            get:
              operationId: getDeviceSheet
              responses:
                '200':
                  description: OK
                  content:
                    application/xhtml+xml:
                      schema:
                        type: string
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
          /help:
            get:
              operationId: getHelp
              responses:
                '200':
                  description: OK
                  content:
                    text/html:
                      schema:
                        type: string
            head:
              operationId: headHelp
              responses:
                '200':
                  description: The help is there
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

    private const string PackageJson = """
        {
          "name": "followed-redirect-gate",
          "version": "0.0.0",
          "private": true,
          "type": "module",
          "dependencies": {
            "axios": "^1.7.0"
          },
          "devDependencies": {
            "@types/node": "^22.0.0",
            "tsx": "^4.19.0",
            "typescript": "^5.6.0"
          }
        }
        """;

    /// <summary>
    /// A sign-in in front of the API (/signin/*: 303 to its page, as a GET), an API that moved (/moved/*: 307 to
    /// /api/*, the same method and body), and the API (/api/*).
    /// </summary>
    private const string Harness = """
        import { createServer, type IncomingMessage, type ServerResponse } from 'node:http';
        import type { AddressInfo } from 'node:net';
        import { ApiClient as FetchApiClient } from './fetch/client/ApiClient';
        import { DevicesClient as FetchDevicesClient } from './fetch/client/DevicesClient';
        import { HelpClient as FetchHelpClient } from './fetch/client/HelpClient';
        import { ApiClient as AxiosApiClient } from './axios/client/ApiClient';
        import { DevicesClient as AxiosDevicesClient } from './axios/client/DevicesClient';
        import { HelpClient as AxiosHelpClient } from './axios/client/HelpClient';

        const device = '{"id":"1","name":"a"}';

        function answer(req: IncomingMessage, res: ServerResponse): void {
          const url = req.url ?? '';
          if (url.startsWith('/signin/')) {
            res.writeHead(303, { Location: '/sign-in' });
            res.end();
            return;
          }

          // /signed/*: 303 to the sign-in page at an address with a signature in its query
          if (url.startsWith('/signed/')) {
            res.writeHead(303, { Location: '/sign-in?sv=1&sig=secret' });
            res.end();
            return;
          }

          if (url.startsWith('/sign-in?')) {
            res.writeHead(200, { 'Content-Type': 'text/html; charset=utf-8' });
            res.end('<!DOCTYPE html><html><body><h1>Sign in</h1></body></html>');
            return;
          }

          // /page/{status}/*: a page with that success status; /jsontext/*: the API's JSON sent as text/plain
          const page = /^\/page\/(\d{3})\//.exec(url);
          if (page) {
            res.writeHead(Number(page[1]), { 'Content-Type': 'text/html; charset=utf-8' });
            res.end('<html><body>Not the API</body></html>');
            return;
          }

          // /xhtml/*: a 200 XHTML page
          if (url.startsWith('/xhtml/')) {
            res.writeHead(200, { 'Content-Type': 'application/xhtml+xml; charset=utf-8' });
            res.end('<?xml version="1.0"?><html xmlns="http://www.w3.org/1999/xhtml"><body>Not the API</body></html>');
            return;
          }

          // /bodiless/{status}/*: that status, said to be text/html, without a body; /chunked/{status}/*: a page with that
          // status whose length the response does not tell
          const bodiless = /^\/bodiless\/(\d{3})\//.exec(url);
          if (bodiless) {
            res.writeHead(Number(bodiless[1]), { 'Content-Type': 'text/html; charset=utf-8' });
            res.end();
            return;
          }

          // /empty/{status}/*: that status, said to be text/html, with a length of 0
          const empty = /^\/empty\/(\d{3})\//.exec(url);
          if (empty) {
            res.writeHead(Number(empty[1]), { 'Content-Type': 'text/html; charset=utf-8', 'Content-Length': '0' });
            res.end();
            return;
          }

          const chunked = /^\/chunked\/(\d{3})\//.exec(url);
          if (chunked) {
            res.writeHead(Number(chunked[1]), { 'Content-Type': 'text/html; charset=utf-8', 'Transfer-Encoding': 'chunked' });
            res.write('<html><body>Not the API</body></html>');
            res.end();
            return;
          }

          if (url.startsWith('/jsontext/')) {
            res.writeHead(200, { 'Content-Type': 'text/plain; charset=utf-8' });
            res.end(device);
            return;
          }

          if (url.startsWith('/moved/')) {
            res.writeHead(307, { Location: '/api/' + url.substring('/moved/'.length) });
            res.end();
            return;
          }

          switch (req.method + ' ' + url) {
            case 'GET /sign-in':
              res.writeHead(200, { 'Content-Type': 'text/html; charset=utf-8' });
              res.end('<!DOCTYPE html><html><body><h1>Sign in</h1></body></html>');
              return;
            case 'GET /api/devices/1':
            case 'PUT /api/devices/1':
              res.writeHead(200, { 'Content-Type': 'application/json' });
              res.end(device);
              return;
            case 'POST /api/devices':
              res.writeHead(201, { 'Content-Type': 'application/json' });
              res.end(device);
              return;
            case 'DELETE /api/devices/1':
              res.writeHead(204);
              res.end();
              return;
            case 'GET /api/devices/1/photo':
              // A photo in its own media type, not the application/octet-stream the operation declares
              res.writeHead(200, { 'Content-Type': 'image/png' });
              res.end(Buffer.from([0x89, 0x50, 0x4e, 0x47]));
              return;
            case 'GET /api/help':
              res.writeHead(200, { 'Content-Type': 'text/html; charset=utf-8' });
              res.end('<html><body>Help</body></html>');
              return;
            default:
              res.writeHead(404);
              res.end();
          }
        }

        // A request's body is read before it is answered, so a redirect never cuts a request off mid-body
        const server = createServer((req, res) => {
          req.on('data', () => undefined);
          req.on('end', () => answer(req, res));
        });

        const failures: string[] = [];
        function check(name: string, result: any, cond: boolean): void {
          if (!cond) {
            const data = result?.data;
            const shape = data === undefined ? 'undefined' : typeof Blob !== 'undefined' && data instanceof Blob ? 'Blob(' + data.size + ')' : JSON.stringify(data);
            failures.push(name + ': got status ' + String(result?.status) + ', data ' + shape + ', error ' + String(result?.error?.message));
          }
        }

        // The page is no answer: a parseError that names it
        function isPage(result: any, mediaType = 'text/html'): boolean {
          return result?.status === 'parseError' && String(result?.error?.message).includes(mediaType);
        }

        async function main(): Promise<void> {
          await new Promise<void>((resolve) => server.listen(0, '127.0.0.1', resolve));
          const origin = 'http://127.0.0.1:' + (server.address() as AddressInfo).port;
          const body = { id: '1', name: 'a' };

          for (const [label, ApiClient, DevicesClient, HelpClient] of [
            ['fetch', FetchApiClient, FetchDevicesClient, FetchHelpClient],
            ['axios', AxiosApiClient, AxiosDevicesClient, AxiosHelpClient],
          ] as const) {
            // Behind a sign-in: every request ends on the page
            const signIn: any = new (DevicesClient as any)(new (ApiClient as any)(origin + '/signin'));
            const get = await signIn.getDevice('1');
            check(label + ' GET of a model to the sign-in page -> parseError', get, isPage(get));
            const create = await signIn.createDevice(body);
            check(label + ' POST (sent on as a GET) to the sign-in page -> parseError', create, isPage(create));
            const update = await signIn.updateDevice('1', body);
            check(label + ' PUT (sent on as a GET) to the sign-in page -> parseError', update, isPage(update));
            const remove = await signIn.deleteDevice('1');
            check(label + ' DELETE without a body (sent on as a GET) to the sign-in page -> parseError', remove, isPage(remove));
            const photo = await signIn.getDevicePhoto('1');
            check(label + ' file download to the sign-in page -> parseError, not the page as the file', photo, isPage(photo));
            const signInHelp: any = new (HelpClient as any)(new (ApiClient as any)(origin + '/signin'));
            const help = await signInHelp.getHelp();
            check(label + ' an operation that declares HTML reads the page', help, help.status === 'ok' && String(help.data).includes('Sign in'));
            let thrown: any;
            try {
              for await (const _ of (new (ApiClient as any)(origin + '/signin')).requestStream('get', '/devices/1')) {
                // The page has no items
              }
            } catch (e) {
              thrown = e;
            }
            check(label + ' a stream to the sign-in page -> throws ApiError, not an empty stream', { status: thrown?.name, error: thrown }, thrown?.name === 'ApiError' && String(thrown?.message).includes('text/html'));

            // The error names the address without its query: a presigned address's signature is a credential
            const signed: any = new (DevicesClient as any)(new (ApiClient as any)(origin + '/signed'));
            const signedGet = await signed.getDevice('1');
            check(label + ' a sign-in page at an address with a query -> parseError that names the address without it', signedGet, isPage(signedGet) && String(signedGet.error?.message).includes(' from ' + origin + '/sign-in is ') && !String(signedGet.error?.message).includes('sig='));

            // A page is no answer with any success status; JSON sent as text/plain is
            const pages200: any = new (DevicesClient as any)(new (ApiClient as any)(origin + '/page/200'));
            const jsonText200: any = new (DevicesClient as any)(new (ApiClient as any)(origin + '/jsontext'));
            for (const status of [200, 201, 202, 203, 206, 207, 208, 226]) {
              const pages: any = new (DevicesClient as any)(new (ApiClient as any)(origin + '/page/' + status));
              const pageGet = await pages.getDevice('1');
              check(label + ' ' + status + ' text/html for a model -> parseError', pageGet, isPage(pageGet));
              const pageDelete = await pages.deleteDevice('1');
              check(label + ' ' + status + ' text/html for an operation without a body -> parseError', pageDelete, isPage(pageDelete));
              const pagePhoto = await pages.getDevicePhoto('1');
              check(label + ' ' + status + ' text/html for a file -> parseError', pagePhoto, isPage(pagePhoto));
            }

            // Beside a 200's model, a file of any media type takes the HTML page as the file; XHTML is read as the model
            // there (an XML body), so it is no answer
            const xhtml: any = new (DevicesClient as any)(new (ApiClient as any)(origin + '/xhtml'));
            const xhtmlSummary = await xhtml.getDeviceSummary('1');
            check(label + ' 200 application/xhtml+xml beside a model and a file of any media type -> parseError', xhtmlSummary, isPage(xhtmlSummary, 'application/xhtml+xml'));
            const htmlSummary = await pages200.getDeviceSummary('1');
            check(label + ' 200 text/html beside a model and a file of any media type -> ok, the page as the file', htmlSummary, htmlSummary.status === 'ok' && htmlSummary.data instanceof Blob);
            const textSummary = await jsonText200.getDeviceSummary('1');
            check(label + ' 200 text/plain beside a model and a file of any media type -> ok, the file', textSummary, textSummary.status === 'ok' && textSummary.data instanceof Blob);

            // A range takes only the pages in it: text/* takes HTML, not XHTML; XHTML takes no HTML
            const xhtmlNotes = await xhtml.getDeviceNotes('1');
            check(label + ' 200 application/xhtml+xml for text/* -> parseError', xhtmlNotes, isPage(xhtmlNotes, 'application/xhtml+xml'));
            const htmlNotes = await pages200.getDeviceNotes('1');
            check(label + ' 200 text/html for text/* -> ok, the page', htmlNotes, htmlNotes.status === 'ok' && String(htmlNotes.data).includes('Not the API'));
            const htmlSheet = await pages200.getDeviceSheet('1');
            check(label + ' 200 text/html for application/xhtml+xml -> parseError', htmlSheet, isPage(htmlSheet));
            const xhtmlSheet = await xhtml.getDeviceSheet('1');
            check(label + ' 200 application/xhtml+xml for application/xhtml+xml -> ok, the page', xhtmlSheet, xhtmlSheet.status === 'ok' && String(xhtmlSheet.data).includes('Not the API'));

            // A file beside a model is read for a 200 only: beside a 201's model, a range takes no page
            const copies: any = new (DevicesClient as any)(new (ApiClient as any)(origin + '/page/201'));
            const pageCopy = await copies.copyDevice('1');
            check(label + ' 201 text/html beside a model and a file of any media type -> parseError', pageCopy, isPage(pageCopy));

            // A page is read for the status the operation answers with one - with any other status (one it answers with
            // the file, one it does not declare) the page is no answer
            for (const status of [200, 201, 202, 203, 206, 207, 208, 226]) {
              const pages: any = new (DevicesClient as any)(new (ApiClient as any)(origin + '/page/' + status));
              const invoice = await pages.getDeviceInvoice('1');
              check(label + ' ' + status + ' text/html for a 200 PDF and a 202 page -> ' + (status === 202 ? 'the page' : 'parseError'), invoice, status === 202 ? invoice.status !== 'parseError' && !isPage(invoice) : isPage(invoice));
            }

            // The answer to a HEAD has the headers of the GET's, without its body: a page the GET of its path declares (or
            // the HEAD itself) is its answer for the status declared; the HEAD of a JSON device answered with a page's
            // headers landed somewhere else
            for (const status of [200, 201, 202, 203, 206, 207, 208, 226]) {
              const pages: any = new (DevicesClient as any)(new (ApiClient as any)(origin + '/page/' + status));
              const pageHelp: any = new (HelpClient as any)(new (ApiClient as any)(origin + '/page/' + status));
              const headHelp = await pageHelp.headHelp();
              check(label + ' HEAD ' + status + ' text/html where the GET answers a 200 page -> ' + (status === 200 ? 'its answer' : 'parseError'), headHelp, status === 200 ? headHelp.status !== 'parseError' && !isPage(headHelp) : isPage(headHelp));
              const headLeaflet = await pages.headDeviceLeaflet('1');
              check(label + ' HEAD ' + status + ' text/html where the HEAD declares a 200 page -> ' + (status === 200 ? 'its answer' : 'parseError'), headLeaflet, status === 200 ? headLeaflet.status !== 'parseError' && !isPage(headLeaflet) : isPage(headLeaflet));
              const headDevice = await pages.headDevice('1');
              check(label + ' HEAD ' + status + ' text/html for a JSON device -> parseError', headDevice, isPage(headDevice));
            }

            // A HEAD has no body, so its length is nothing to go by: an empty page's headers are a page's. For any other
            // method a body of length 0 is no page
            const empty: any = new (DevicesClient as any)(new (ApiClient as any)(origin + '/empty/200'));
            const emptyHead = await empty.headDevice('1');
            check(label + ' HEAD 200 text/html of length 0 for a JSON device -> parseError', emptyHead, isPage(emptyHead));
            const emptyDelete = await empty.deleteDevice('1');
            check(label + ' DELETE 200 text/html of length 0 -> no page', emptyDelete, !isPage(emptyDelete));

            // 204 and 205 carry no body, whatever their Content-Type says: no page
            for (const status of [204, 205]) {
              const bodiless: any = new (DevicesClient as any)(new (ApiClient as any)(origin + '/bodiless/' + status));
              const bodilessDelete = await bodiless.deleteDevice('1');
              check(label + ' ' + status + ' text/html without a body for an operation without a body -> no page', bodilessDelete, status === 204 ? bodilessDelete.status === 'noContent' || bodilessDelete.status === 'ok' : !isPage(bodilessDelete));
            }

            // A page whose length the response does not tell is a page with any other success status
            for (const status of [200, 201, 202, 203, 206, 207, 208, 226]) {
              const chunked: any = new (DevicesClient as any)(new (ApiClient as any)(origin + '/chunked/' + status));
              const chunkedDelete = await chunked.deleteDevice('1');
              check(label + ' ' + status + ' text/html of unknown length for an operation without a body -> parseError', chunkedDelete, isPage(chunkedDelete));
            }

            const jsonText: any = new (DevicesClient as any)(new (ApiClient as any)(origin + '/jsontext'));
            const jsonTextGet = await jsonText.getDevice('1');
            check(label + ' 200 JSON sent as text/plain -> ok, the model', jsonTextGet, jsonTextGet.status === 'ok' && jsonTextGet.data?.id === '1');

            // An API that moved: every operation is answered
            const moved: any = new (DevicesClient as any)(new (ApiClient as any)(origin + '/moved'));
            const movedGet = await moved.getDevice('1');
            check(label + ' GET after a 307 -> ok', movedGet, movedGet.status === 'ok' && movedGet.data?.id === '1');
            const movedCreate = await moved.createDevice(body);
            check(label + ' POST after a 307 -> created', movedCreate, movedCreate.status === 'created' && movedCreate.data?.id === '1');
            const movedUpdate = await moved.updateDevice('1', body);
            check(label + ' PUT after a 307 -> ok', movedUpdate, movedUpdate.status === 'ok' && movedUpdate.data?.id === '1');
            const movedDelete = await moved.deleteDevice('1');
            check(label + ' DELETE after a 307 -> a success without a body', movedDelete, movedDelete.status === 'noContent' || movedDelete.status === 'ok');
            const movedPhoto = await moved.getDevicePhoto('1');
            check(label + ' file download after a 307 -> ok, a file of its own media type', movedPhoto, movedPhoto.status === 'ok' && movedPhoto.data instanceof Blob && movedPhoto.data.size === 4);
            const movedHelp: any = new (HelpClient as any)(new (ApiClient as any)(origin + '/moved'));
            const help2 = await movedHelp.getHelp();
            check(label + ' an operation that declares HTML after a 307 -> ok', help2, help2.status === 'ok' && String(help2.data).includes('Help'));
          }

          let exitCode = 0;
          if (failures.length > 0) {
            console.error('FOLLOWED REDIRECT FAILURES:\n' + failures.join('\n'));
            exitCode = 1;
          } else {
            console.log('ALL FOLLOWED REDIRECT CHECKS PASSED');
          }

          // The kept-alive client connections are closed and the loop drains; process.exit while libuv is still
          // closing handles trips an assertion in Node on Windows, so it is only the fallback.
          process.exitCode = exitCode;
          server.closeAllConnections();
          server.close();
          setTimeout(() => process.exit(exitCode), 2000).unref();
        }

        main().catch((e) => {
          console.error('HARNESS ERROR', e);
          process.exit(2);
        });
        """;

    private static void GenerateClient(
        OpenApiDocument doc,
        string outputPath,
        TypeScriptHttpClient httpClient)
    {
        Directory.CreateDirectory(outputPath);
        var config = new TypeScriptClientConfig
        {
            HttpClient = httpClient,
            HooksStyle = TypeScriptHooksStyle.None,
            GenerateFileHeaders = true,
            Scaffold = false,
        };

        TypeScriptClientGenerationService.Generate(doc, outputPath, config);
    }

    private static bool IsContinuousIntegration()
        => string.Equals(Environment.GetEnvironmentVariable("GITHUB_ACTIONS"), "true", StringComparison.OrdinalIgnoreCase)
        || string.Equals(Environment.GetEnvironmentVariable("CI"), "true", StringComparison.OrdinalIgnoreCase);

    private static void TryDeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }
        catch (IOException)
        {
            // Best-effort cleanup.
        }
        catch (UnauthorizedAccessException)
        {
            // Best-effort cleanup.
        }
    }
}