using System;
using System.Text.Json.Serialization;
using TlsClient.Core.Converters;

namespace TlsClient.Core.Models.Entities
{
    // Reference: https://github.com/bogdanfinn/tls-client/blob/v1.18.1/cffi_src/types.go
    public class TransportOptions
    {
        [JsonConverter(typeof(GoDurationConverter))]
        public TimeSpan? IdleConnTimeout { get; set; }

        /// <summary>Idle interval before sending an HTTP/2 PING. Zero disables PING checks.</summary>
        [JsonConverter(typeof(GoDurationConverter))]
        public TimeSpan? ReadIdleTimeout { get; set; }

        /// <summary>Time to wait for an HTTP/2 PING acknowledgment. Zero uses the 15-second default.</summary>
        [JsonConverter(typeof(GoDurationConverter))]
        public TimeSpan? PingTimeout { get; set; }

        /// <summary>Time to wait for HTTP/1.1 or HTTP/2 response headers. Zero disables this timeout.</summary>
        [JsonConverter(typeof(GoDurationConverter))]
        public TimeSpan? ResponseHeaderTimeout { get; set; }
        public int MaxIdleConns { get; set; }
        public int MaxIdleConnsPerHost { get; set; }
        public int MaxConnsPerHost { get; set; }
        public long MaxResponseHeaderBytes { get; set; }
        public int WriteBufferSize { get; set; }
        public int ReadBufferSize { get; set; }
        public bool DisableKeepAlives { get; set; }
        public bool DisableCompression { get; set; }
    }
}
