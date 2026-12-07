using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NoorPlatform.Infrastructure.Data;
using Xunit;

namespace NoorPlatform.Tests.Integration;

/// <summary>
/// خلف الوكيل العكسي: حدّ محاولات الدخول يُحسب لكل زائر حقيقي (X-Forwarded-For) لا للمركز كله،
/// وترويسة X-Forwarded-For من مصدر غير موثوق تُتجاهل فلا يمكن التحايل بها على الحد.
/// </summary>
public class ReverseProxyTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string TestRemoteIpHeader = "X-Test-Remote-Ip";
    private const int LoginLimitPerMinute = 10;
    private readonly WebApplicationFactory<Program> _factory;

    static ReverseProxyTests()
    {
        Environment.SetEnvironmentVariable("Jwt__Key", "ThisIsAVerySecureAndLongMockKeyForTestingPurposes12345!");
    }

    public ReverseProxyTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ReverseProxy:KnownNetworks:0", "10.0.0.0/8");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<NoorDbContext>>();
                services.RemoveAll<NoorDbContext>();
                services.AddDbContext<NoorDbContext>(o => o.UseInMemoryDatabase("NoorTestDb_ReverseProxy"));
                // خادم الاختبار لا يملك عنوان اتصال: نحدده من ترويسة اختبار قبل أي وسيط آخر
                services.AddSingleton<IStartupFilter, FakeRemoteIpStartupFilter>();
            });
        });
    }

    private sealed class FakeRemoteIpStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((ctx, nextMw) =>
            {
                if (ctx.Request.Headers.TryGetValue(TestRemoteIpHeader, out var ip))
                    ctx.Connection.RemoteIpAddress = IPAddress.Parse(ip!);
                return nextMw(ctx);
            });
            next(app);
        };
    }

    private async Task<HttpStatusCode> LoginAttemptAsync(HttpClient client, string remoteIp, string forwardedFor)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new { phone = "0910000000", password = "Wrong123!" })
        };
        req.Headers.Add(TestRemoteIpHeader, remoteIp);
        req.Headers.Add("X-Forwarded-For", forwardedFor);
        return (await client.SendAsync(req)).StatusCode;
    }

    [Fact]
    public async Task TrustedProxy_DifferentVisitors_EachGetTheirOwnLoginLimit()
    {
        var client = _factory.CreateClient();
        var statuses = new List<HttpStatusCode>();
        for (var i = 1; i <= LoginLimitPerMinute + 5; i++)
            statuses.Add(await LoginAttemptAsync(client, "10.1.1.1", $"198.51.100.{i}"));

        statuses.Should().NotContain(HttpStatusCode.TooManyRequests);
    }

    [Fact]
    public async Task TrustedProxy_SameVisitor_IsLimited()
    {
        var client = _factory.CreateClient();
        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i <= LoginLimitPerMinute; i++)
            statuses.Add(await LoginAttemptAsync(client, "10.1.1.1", "198.51.100.200"));

        statuses.Take(LoginLimitPerMinute).Should().NotContain(HttpStatusCode.TooManyRequests);
        statuses.Last().Should().Be(HttpStatusCode.TooManyRequests);
    }

    [Fact]
    public async Task UntrustedSource_CannotSpoofForwardedFor_ToEscapeLimit()
    {
        var client = _factory.CreateClient();
        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i <= LoginLimitPerMinute; i++)
            statuses.Add(await LoginAttemptAsync(client, "203.0.113.7", $"192.0.2.{i + 1}"));

        statuses.Last().Should().Be(HttpStatusCode.TooManyRequests);
    }
}
