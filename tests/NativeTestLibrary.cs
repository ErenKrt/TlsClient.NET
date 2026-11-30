using TlsClient.Native;

// Reference: https://github.com/bogdanfinn/tls-client/releases/expanded_assets/v1.18.1
internal static class NativeTestLibrary
{
    private static readonly Lazy<bool> Loaded = new(() =>
    {
        var path = Environment.GetEnvironmentVariable("TLS_CLIENT_TEST_LIBRARY");
        if (string.IsNullOrWhiteSpace(path))
            throw new InvalidOperationException("Set TLS_CLIENT_TEST_LIBRARY to the tls-client v1.18.1 shared library.");

        NativeTlsClient.Initialize(path);
        return true;
    });

    public static void Initialize() => _ = Loaded.Value;
}
