// -----------------------------------------------------------------------
// <copyright file="CrawlerInflightLimitSpecs.cs">
//      Copyright (C) 2025 - 2026 Aaron Stannard <https://aaronstannard.com/>
// </copyright>
// -----------------------------------------------------------------------

using System.Collections.Concurrent;
using Akka.Actor;
using Akka.TestKit.Xunit2;
using LinkValidator.Actors;
using LinkValidator.Util;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Xunit.Abstractions;

namespace LinkValidator.Tests;

/// <summary>
/// A retried request has to count against the crawler's in-flight limit, the same as a new one.
/// </summary>
public class CrawlerInflightLimitSpecs : TestKit
{
    private const int Port = 8087;

    public CrawlerInflightLimitSpecs(ITestOutputHelper output) : base(output: output)
    {
    }

    [Fact]
    public async Task RetriedRequestsShouldNotExceedMaxInflightRequests()
    {
        // arrange: /rate-limited answers 429 once, then 200; /slow takes long enough
        // that the retry comes due while it's still in flight
        var server = new ConcurrencyTrackingServer();
        using var host = server.Build(Port);
        await host.StartAsync();

        var baseUrl = new AbsoluteUri(new Uri($"http://127.0.0.1:{Port}/"));
        var config = new CrawlConfiguration(baseUrl, MaxInflightRequests: 1, RequestTimeout: TimeSpan.FromSeconds(5),
            MaxExternalRetries: 3, DefaultExternalRetryDelay: TimeSpan.FromMilliseconds(100));

        var coordinator = CreateTestProbe();
        var crawler = Sys.ActorOf(Props.Create(() => new CrawlerActor(config, coordinator.Ref)));

        // act
        crawler.Tell(new CrawlUrl(Url("/rate-limited"), LinkType.External));
        crawler.Tell(new CrawlUrl(Url("/slow-1"), LinkType.External));
        crawler.Tell(new CrawlUrl(Url("/slow-2"), LinkType.External));

        // assert: the 429, the successful retry, and both slow pages all come back...
        var results = new List<ICrawlResult>();
        for (var i = 0; i < 4; i++)
            results.Add(await coordinator.ExpectMsgAsync<ICrawlResult>(TimeSpan.FromSeconds(10)));

        Assert.Contains(results.OfType<ExternalLinkRetryScheduled>(), r => r.Url == Url("/rate-limited"));
        Assert.Equal(
            new[] { "/rate-limited", "/slow-1", "/slow-2" },
            results.OfType<ExternalLinkCrawled>().Select(r => r.Url.Value.AbsolutePath).Order());

        // ...and the server never saw more than one request at a time
        Assert.Equal(1, server.PeakConcurrentRequests);

        await host.StopAsync();
        return;

        AbsoluteUri Url(string path) => new(new Uri($"http://127.0.0.1:{Port}{path}"));
    }

    private sealed class ConcurrencyTrackingServer
    {
        private readonly ConcurrentDictionary<string, int> _attempts = new();
        private int _current;
        private int _peak;

        public int PeakConcurrentRequests => Volatile.Read(ref _peak);

        public IWebHost Build(int port) => new WebHostBuilder()
            .UseKestrel()
            .UseUrls($"http://127.0.0.1:{port}")
            .Configure(app => app.Run(Handle))
            .Build();

        private async Task Handle(HttpContext context)
        {
            var now = Interlocked.Increment(ref _current);
            int peak;
            while (now > (peak = Volatile.Read(ref _peak)) && Interlocked.CompareExchange(ref _peak, now, peak) != peak)
            {
            }

            try
            {
                var path = context.Request.Path.Value ?? "/";
                var attempt = _attempts.AddOrUpdate(path, 1, (_, n) => n + 1);

                if (path == "/rate-limited" && attempt == 1)
                {
                    context.Response.StatusCode = 429;
                    return;
                }

                if (path.StartsWith("/slow"))
                    await Task.Delay(TimeSpan.FromMilliseconds(600));

                context.Response.StatusCode = 200;
            }
            finally
            {
                Interlocked.Decrement(ref _current);
            }
        }
    }
}
