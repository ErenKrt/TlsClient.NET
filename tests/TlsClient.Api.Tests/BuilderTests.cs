using FluentAssertions;
using System.Net;
using System.Text.Json;
using TlsClient.Core.Builders;
using TlsClient.Core.Helpers;
using TlsClient.Core.Models.Entities;
using TlsClient.Core.Models.Requests;
using TlsClient.Api.Extensions;

namespace TlsClient.Api.Tests
{
    public class BuilderTests
    {

        [Fact]
        public void Should_Build_Client()
        {
            using var tlsClient = new TlsClientBuilder()
                .WithIdentifier(TlsClientIdentifier.Chrome133)
                .WithTimeout(TimeSpan.FromSeconds(10))
                .WithCustomCookieJar()
                .WithInsecureSkipVerify()
                .WithHeader("show", "must go on")
                .WithDebug()
                .WithCatchPanics()
                .WithRandomTLSExtensionOrder()
                .WithUserAgent("TlsClient.NET 1.0")
                .WithApi(new Uri("http://127.0.0.1:8080"), "my-auth-key-1")
                .Build();

            var request = new Request()
            {
                RequestUrl = "https://httpbin.io/headers",
            };
            var response = tlsClient.Request(request);
            response.Status.Should().Be(HttpStatusCode.OK);
            response.Body.Should().Contain("TlsClient.NET 1.0");
            response.Body.Should().Contain("must go on");
        }

        [Fact]
        public void Should_Configure_Disable_Session_Tickets()
        {
            var tlsClient = new TlsClientBuilder()
                .WithIdentifier(TlsClientIdentifier.Chrome133)
                .WithDisableSessionTickets()
                .WithApi(new Uri("http://127.0.0.1:8080"), "my-auth-key-1")
                .Build();

            var disabledRequest = new RequestBuilder()
                .WithDisableSessionTickets()
                .Build();
            var enabledRequest = new RequestBuilder()
                .WithDisableSessionTickets(false)
                .Build();

            tlsClient.Options.DisableSessionTickets.Should().BeTrue();
            disabledRequest.DisableSessionTickets.Should().BeTrue();
            enabledRequest.DisableSessionTickets.Should().BeFalse();

            tlsClient.HttpClient.Dispose();
        }

        [Fact]
        public void Should_Serialize_Trust_Anchors_Payload()
        {
            var request = new Request()
            {
                CustomTlsClient = new CustomTlsClient
                {
                    TrustAnchorsPayload = "test-trust-anchors"
                }
            };

            var payload = request.ToJson();

            payload.Should().Contain("\"trustAnchorsPayload\": \"test-trust-anchors\"");
        }

        [Fact]
        public void Should_Serialize_Transport_Durations_In_Nanoseconds()
        {
            var request = new Request
            {
                TransportOptions = new TransportOptions
                {
                    IdleConnTimeout = TimeSpan.FromSeconds(2),
                    ReadIdleTimeout = TimeSpan.FromTicks(1),
                    PingTimeout = TimeSpan.FromMilliseconds(1500),
                    ResponseHeaderTimeout = TimeSpan.Zero
                }
            };

            var payload = request.ToJson();
            using var json = JsonDocument.Parse(payload);
            var options = json.RootElement.GetProperty("transportOptions");
            options.GetProperty("idleConnTimeout").GetInt64().Should().Be(2_000_000_000);
            options.GetProperty("readIdleTimeout").GetInt64().Should().Be(100);
            options.GetProperty("pingTimeout").GetInt64().Should().Be(1_500_000_000);
            options.GetProperty("responseHeaderTimeout").GetInt64().Should().Be(0);
            payload.FromJson<Request>().TransportOptions!.PingTimeout.Should().Be(TimeSpan.FromMilliseconds(1500));

            var legacy = "{\"idleConnTimeout\":\"00:00:02\"}".FromJson<TransportOptions>();
            legacy.IdleConnTimeout.Should().Be(TimeSpan.FromSeconds(2));
            legacy.ReadIdleTimeout.Should().BeNull();
        }

        [Fact]
        public void Should_Serialize_Custom_Profile_Settings()
        {
            var request = new Request
            {
                CustomTlsClient = new CustomTlsClient
                {
                    H3Settings = new() { ["MAX_FIELD_SECTION_SIZE"] = 1UL << 40 },
                    H3SettingsOrder = new() { "MAX_FIELD_SECTION_SIZE" },
                    H3PseudoHeaderOrder = new() { ":authority", ":method" },
                    H3PriorityParam = 3,
                    H3SendGreaseFrames = true,
                    StreamId = 5,
                    AllowHttp = true
                }
            };

            using var json = JsonDocument.Parse(request.ToJson());
            var profile = json.RootElement.GetProperty("customTlsClient");
            profile.GetProperty("h3Settings").GetProperty("MAX_FIELD_SECTION_SIZE").GetUInt64().Should().Be(1UL << 40);
            profile.GetProperty("h3SettingsOrder")[0].GetString().Should().Be("MAX_FIELD_SECTION_SIZE");
            profile.GetProperty("h3PseudoHeaderOrder")[0].GetString().Should().Be(":authority");
            profile.GetProperty("h3PriorityParam").GetUInt32().Should().Be(3);
            profile.GetProperty("h3SendGreaseFrames").GetBoolean().Should().BeTrue();
            profile.GetProperty("streamId").GetUInt32().Should().Be(5);
            profile.GetProperty("allowHttp").GetBoolean().Should().BeTrue();
        }

        [Fact]
        public void Should_Keep_Transport_And_Connect_Options_When_Selecting_Api()
        {
            var transportOptions = new TransportOptions { ResponseHeaderTimeout = TimeSpan.FromSeconds(1) };
            var tlsClient = new TlsClientBuilder()
                .WithIdentifier(TlsClientIdentifier.Chrome133)
                .WithTransportOptions(transportOptions)
                .WithConnectHeader("X-First", "first")
                .WithConnectHeaderOrder(new() { "X-Second", "X-First" })
                .WithApi(new Uri("http://127.0.0.1:8080"), "my-auth-key-1")
                .Build();

            using var httpClient = tlsClient.HttpClient;
            tlsClient.Options.TransportOptions.Should().BeSameAs(transportOptions);
            tlsClient.Options.ConnectHeaders!["X-First"].Should().Equal("first");
            tlsClient.Options.ConnectHeaders["Header-Order:"].Should().Equal("X-Second", "X-First");
        }
    }
}
