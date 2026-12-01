using LojaVirtual.Services;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Xunit;

namespace LojaVirtual.Tests;

public sealed class MelhorEnvioAccessTokenProviderTests
{
    [Fact]
    public async Task Development_sandbox_prefers_configured_direct_token_over_persisted_oauth_token()
    {
        var store = new FakeTokenStore(new MelhorEnvioToken("oauth-token", "refresh-token", DateTimeOffset.UtcNow.AddDays(1)));
        var options = Options.Create(new ShippingOptions
        {
            BaseUrl = "https://sandbox.melhorenvio.com.br",
            AccessToken = "direct-token"
        });
        var environment = new FakeHostEnvironment { EnvironmentName = Environments.Development };
        var provider = new MelhorEnvioAccessTokenProvider(new HttpClient(), store, options, environment);

        var token = await provider.GetAsync();

        Assert.Equal("direct-token", token);
        Assert.Equal(0, store.Reads);
    }

    private sealed class FakeTokenStore(MelhorEnvioToken? token) : IMelhorEnvioTokenStore
    {
        public int Reads { get; private set; }
        public Task<MelhorEnvioToken?> GetAsync(CancellationToken cancellationToken = default)
        {
            Reads++;
            return Task.FromResult(token);
        }
        public Task SaveAsync(MelhorEnvioToken value, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
