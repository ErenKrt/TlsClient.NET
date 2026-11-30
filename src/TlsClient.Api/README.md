# TlsClient.Api

TlsClient.Api is the .NET client for the [tls-client-api](https://github.com/bogdanfinn/tls-client-api) forwarding service. Your app sends the request and TLS profile to the service. The service opens the connection to the destination and returns the result.

## Quick start

1. Start a `tls-client-api` service or use an existing one. For a local setup, download the executable for your platform and `config.dist.yml` from [the service releases](https://github.com/bogdanfinn/tls-client-api/releases). Save the configuration as `config.yml` next to the executable, configure `api_auth_keys`, and launch the executable from that directory. The sample configuration uses port `8080`.
2. Install the .NET client.

```bash
dotnet add package TlsClient.Api
```

3. Pass the service URL and one of its configured API keys to `WithApi`. Replace `your-configured-api-key` with your local test key.

```csharp
using System;
using TlsClient.Api.Extensions;
using TlsClient.Core.Builders;
using TlsClient.Core.Models.Entities;
using TlsClient.Core.Models.Requests;

await using var client = new TlsClientBuilder()
    .WithIdentifier(TlsClientIdentifier.Chrome133)
    .WithTimeout(TimeSpan.FromSeconds(15))
    .WithApi(new Uri("http://127.0.0.1:8080"), "your-configured-api-key")
    .Build();

var response = await client.RequestAsync(new Request
{
    RequestUrl = "https://example.com/"
});

Console.WriteLine($"{(int)response.Status} {response.Status}");
Console.WriteLine(response.Body);
```

You can also load either value from application configuration, such as environment variables. Use HTTPS for a remote service.

## Usage examples

Each snippet uses the `client` from Quick start. Add `using System.Net.Http;` for the form and multipart examples, `using System.Collections.Generic;` for the form, and `using System.Text;` for multipart.

### Send and read session cookies

`WithCookies` adds to `RequestCookies`. Set `Expires = null` for a session cookie. The service stores the cookie in the session associated with the client.

```csharp
const string cookiesUrl = "https://httpbin.io/cookies";

var cookieRequest = new RequestBuilder()
    .WithUrl(cookiesUrl)
    .WithCookies(new() { new TlsClientCookie("theme", "dark") { Expires = null } })
    .Build();

await client.RequestAsync(cookieRequest);
var nextResponse = await client.RequestAsync(new Request { RequestUrl = cookiesUrl });
Console.WriteLine(nextResponse.Body);

var storedCookies = await client.GetCookiesAsync(cookiesUrl);
foreach (var cookie in storedCookies.Cookies ?? new())
    Console.WriteLine(cookie.Name);
```

Reuse the same client to keep the cookie session. Dispose it with `await using` to release the session and HTTP client. [Cookie tests](https://github.com/ErenKrt/TlsClient.NET/blob/master/tests/TlsClient.Api.Tests/CookieTests.cs)

### Control request header order

Set headers and their order on the outbound request. The API key belongs to the connection between your app and the forwarding service.

```csharp
var headerResponse = await client.RequestAsync(new Request
{
    RequestUrl = "https://httpbin.io/headers",
    Headers = new()
    {
        ["Accept"] = "application/json",
        ["Accept-Language"] = "en-US,en;q=0.9"
    },
    HeaderOrder = new() { "accept-language", "accept" }
});

Console.WriteLine(headerResponse.Body);
```

The endpoint echoes the header values. Inspect the received request on a server you control to verify their wire order.

### Post a URL-encoded form

Use `FormUrlEncodedContent` to escape field names and values, then pass its text and content type to `RequestBuilder`.

```csharp
using var form = new FormUrlEncodedContent(new Dictionary<string, string>
{
    ["name"] = "Ada Lovelace",
    ["language"] = "C#"
});

var formRequest = new RequestBuilder()
    .WithUrl("https://httpbin.io/post")
    .WithMethod(HttpMethod.Post)
    .WithHeader("Content-Type", "application/x-www-form-urlencoded")
    .WithBody(await form.ReadAsStringAsync())
    .Build();

var formResponse = await client.RequestAsync(formRequest);
Console.WriteLine(formResponse.Body);
```

### Upload a file as multipart form data

Pass the multipart body as bytes and copy its generated content type, including the boundary. The byte overload of `WithBody` prepares the request for binary transport.

```csharp
using var multipart = new MultipartFormDataContent();
multipart.Add(new ByteArrayContent(Encoding.UTF8.GetBytes("Sample file content")), "file", "sample.txt");

var uploadRequest = new RequestBuilder()
    .WithUrl("https://httpbin.io/post")
    .WithMethod(HttpMethod.Post)
    .WithHeader("Content-Type", multipart.Headers.ContentType!.ToString())
    .WithBody(await multipart.ReadAsByteArrayAsync())
    .Build();

var uploadResponse = await client.RequestAsync(uploadRequest);
Console.WriteLine(uploadResponse.Body);
```

Replace the sample byte array with file bytes to upload an existing file. [Body tests](https://github.com/ErenKrt/TlsClient.NET/blob/master/tests/TlsClient.Api.Tests/BodyTests.cs)

## Service behavior

- Use the service base URL, such as `http://127.0.0.1:8080`. The client sends requests to `/api/forward` with the `x-api-key` header.
- `WithTimeout` sets the outbound request timeout in the service. Pass a cancellation token to `RequestAsync` to limit how long your .NET app waits for the service.
- `StreamOutputPath` writes to the service's filesystem. If `Status` is `0`, inspect `Body` for the failure message.

See the [project overview](https://github.com/ErenKrt/TlsClient.NET) and [API integration tests](https://github.com/ErenKrt/TlsClient.NET/tree/master/tests/TlsClient.Api.Tests) for more examples.
