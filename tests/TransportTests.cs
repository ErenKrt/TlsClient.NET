using System.Net;
using System.Net.Sockets;
using FluentAssertions;
using TlsClient.Core;
using TlsClient.Core.Builders;
using TlsClient.Core.Models.Entities;
using TlsClient.Core.Models.Requests;
#if TLS_CLIENT_API_TESTS
using TlsClient.Api.Extensions;
#else
using TlsClient.Native.Extensions;
#endif

namespace TlsClient.Tests;

// Reference: https://github.com/bogdanfinn/tls-client/releases/tag/v1.18.1
public class TransportTests
{
    private static BaseTlsClient BuildClient(TlsClientBuilder builder)
    {
#if TLS_CLIENT_API_TESTS
        return builder.WithApi(new Uri("http://127.0.0.1:8080"), "my-auth-key-1").Build();
#else
        NativeTestLibrary.Initialize();
        return builder.Build();
#endif
    }

    [Fact]
    public async Task Should_Time_Out_Waiting_For_Response_Headers()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await using var client = BuildClient(new TlsClientBuilder()
            .WithIdentifier(TlsClientIdentifier.Chrome133)
            .WithTimeout(TimeSpan.FromSeconds(3))
            .WithTransportOptions(new TransportOptions { ResponseHeaderTimeout = TimeSpan.FromMilliseconds(200) }));

        var responseTask = client.RequestAsync(new Request { RequestUrl = $"http://{listener.LocalEndpoint}/" });
        using var connection = await listener.AcceptTcpClientAsync(deadline.Token);
        var response = await responseTask.WaitAsync(deadline.Token);

        response.Body.Should().ContainEquivalentOf("timeout awaiting response headers");
    }

    [Fact]
    public async Task Should_Send_Connect_Headers_In_Configured_Order()
    {
        using var proxy = new TcpListener(IPAddress.Loopback, 0);
        proxy.Start();
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await using var client = BuildClient(new TlsClientBuilder()
            .WithIdentifier(TlsClientIdentifier.Chrome133)
            .WithTimeout(TimeSpan.FromSeconds(3))
            .WithProxyUrl($"http://{proxy.LocalEndpoint}")
            .WithConnectHeader("X-First", "first")
            .WithConnectHeader("X-Second", "second")
            .WithConnectHeaderOrder(new() { "X-SECOND", "X-FIRST" }));

        var responseTask = client.RequestAsync(new Request { RequestUrl = "https://localhost/" });
        using var connection = await proxy.AcceptTcpClientAsync(deadline.Token);
        using var stream = connection.GetStream();
        var lines = await ReadRequestHeaders(stream, deadline.Token);

        await stream.WriteAsync("HTTP/1.1 502 Bad Gateway\r\nContent-Length: 0\r\n\r\n"u8.ToArray(), deadline.Token);
        await responseTask.WaitAsync(deadline.Token);

        lines[0].Should().StartWith("CONNECT ");
        lines.Where(line => line.StartsWith("X-", StringComparison.OrdinalIgnoreCase))
            .Should().Equal("X-Second: second", "X-First: first");
        lines.Should().NotContain(line => line.StartsWith("Header-Order:", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Should_Override_Host()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await using var client = BuildClient(new TlsClientBuilder()
            .WithIdentifier(TlsClientIdentifier.Chrome133)
            .WithTimeout(TimeSpan.FromSeconds(3)));
        const string host = "override.example";

        var responseTask = client.RequestAsync(new Request
        {
            RequestUrl = $"http://{listener.LocalEndpoint}/",
            RequestHostOverride = host
        });

        using var connection = await listener.AcceptTcpClientAsync(deadline.Token);
        using var stream = connection.GetStream();
        var lines = await ReadRequestHeaders(stream, deadline.Token);
        await stream.WriteAsync("HTTP/1.1 200 OK\r\nContent-Length: 0\r\n\r\n"u8.ToArray(), deadline.Token);
        var response = await responseTask.WaitAsync(deadline.Token);

        response.Status.Should().Be(HttpStatusCode.OK);
        Assert.Contains($"Host: {host}", lines, StringComparer.OrdinalIgnoreCase);
    }

    private static async Task<List<string>> ReadRequestHeaders(NetworkStream stream, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(stream, leaveOpen: true);
        var lines = new List<string>();
        while (await reader.ReadLineAsync(cancellationToken) is { Length: > 0 } line)
            lines.Add(line);

        return lines;
    }
}
