using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TlsClient.Core.Models.Entities;
using TlsClient.Core.Models.Requests;
using TlsClient.Native;

namespace TlsClient.Core.Tests
{
    public class HeaderTests
    {
        public static readonly string BaseURL = "https://httpbin.io";
        static HeaderTests()
        {
            NativeTestLibrary.Initialize();
        }

        [Fact]
        public void Should_Add_UserAgent_Header()
        {
            var userAgent = "TlsClient.NET 1.0";
            using var tlsClient = new NativeTlsClient(new TlsClientOptions(TlsClientIdentifier.Chrome133, userAgent));
            var request = new Request()
            {
                RequestUrl = BaseURL + "/get"
            };
            var response = tlsClient.Request(request);
            Assert.Contains(userAgent, response.Body);
        }

        [Fact]
        public void Should_Add_UserAgent_Header_Options()
        {
            var userAgent = "TlsClient.NET 1.0";
            var options = new TlsClientOptions()
            {
                TlsClientIdentifier = TlsClientIdentifier.Chrome133,
                DefaultHeaders = new Dictionary<string, List<string>>()
                {
                    { "User-Agent", new List<string> { userAgent } }
                }
            };
            using var tlsClient = new NativeTlsClient(options);
            var request = new Request()
            {
                RequestUrl = BaseURL + "/get"
            };
            var response = tlsClient.Request(request);
            Assert.Contains(userAgent, response.Body);
        }

        [Fact]
        public void Should_Add_UserAgent_Header_Default()
        {
            using var tlsClient = new NativeTlsClient();
            var request = new Request()
            {
                RequestUrl = BaseURL + "/get"
            };
            var response = tlsClient.Request(request);
            Assert.Contains(tlsClient.Options.UserAgent, response.Body);
        }

        [Fact]
        public void Should_Add_UserAgent_After_Ctor()
        {
            var userAgent = "TlsClient.NET 1.0";

            using var tlsClient = new NativeTlsClient();
            tlsClient.DefaultHeaders.Remove("User-Agent");
            tlsClient.DefaultHeaders.Add("User-Agent", new List<string> { userAgent });
            var request = new Request()
            {
                RequestUrl = BaseURL + "/get"
            };
            var response = tlsClient.Request(request);
            Assert.Contains(userAgent, response.Body);
        }

    }
}
