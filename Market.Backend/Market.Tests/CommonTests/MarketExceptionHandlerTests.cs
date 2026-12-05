using System.Text.Json;
using Market.Application.Common.Exceptions;
using Market.Infrastructure.Common;
using Market.Shared.Dtos;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;

namespace Market.Tests.CommonTests;

public class MarketExceptionHandlerTests
{
    private sealed class TestEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Testing";
        public string ApplicationName { get; set; } = "Market.Tests";
        public string ContentRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private static async Task<(int Status, ErrorDto Error)> Handle(Exception ex)
    {
        var handler = new MarketExceptionHandler(NullLogger<MarketExceptionHandler>.Instance, new TestEnvironment());
        var ctx = new DefaultHttpContext();
        ctx.Response.Body = new MemoryStream();

        await handler.TryHandleAsync(ctx, ex, default);

        ctx.Response.Body.Position = 0;
        var error = await JsonSerializer.DeserializeAsync<ErrorDto>(ctx.Response.Body, JsonSerializerOptions.Web);
        return (ctx.Response.StatusCode, error!);
    }

    [Fact]
    public async Task ConcurrentChange_Returns409WithTryAgainMessage()
    {
        var (status, error) = await Handle(new DbUpdateConcurrencyException("0 rows affected"));

        Assert.Equal(StatusCodes.Status409Conflict, status);
        Assert.Equal("concurrency", error.Code);
        Assert.Contains("pokušajte ponovo", error.Message);
    }

    [Fact]
    public async Task WrongCredentials_Return401()
    {
        var (status, error) = await Handle(new MarketUnauthorizedException("Pogrešan email ili lozinka."));

        Assert.Equal(StatusCodes.Status401Unauthorized, status);
        Assert.Equal("unauthorized", error.Code);
    }

    [Fact]
    public async Task UnexpectedError_Returns500WithoutDetails()
    {
        var (status, error) = await Handle(new InvalidOperationException("secret detail"));

        Assert.Equal(StatusCodes.Status500InternalServerError, status);
        Assert.Equal("internal.error", error.Code);
        Assert.Null(error.Details); // the stack trace is shown only in Development
    }
}
