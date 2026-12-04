using System.Diagnostics;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;

namespace Market.API.Middleware;

/// <summary>
/// Logs every HTTP request with its response: path, method, final status code, user, duration and bodies.
/// It runs before the exception handler (see Program.cs), so a request rejected with 400, 404 or 409
/// is logged with that status. Passwords and tokens in the bodies are masked.
/// </summary>
public sealed partial class RequestResponseLoggingMiddleware(
    RequestDelegate next,
    ILogger<RequestResponseLoggingMiddleware> logger)
{
    private const int SlowRequestThresholdMs = 400;

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        var request = context.Request;

        // Only JSON bodies of POST and PUT are logged; uploaded files (multipart) are not.
        string? requestBody = null;
        if (request.Method is "POST" or "PUT" && request.ContentType?.StartsWith("application/json") == true)
        {
            request.EnableBuffering();
            using var reader = new StreamReader(request.Body, Encoding.UTF8, leaveOpen: true);
            requestBody = await reader.ReadToEndAsync();
            request.Body.Position = 0;
        }

        // The response is written into a buffer first, so it can be logged and then sent.
        var originalBodyStream = context.Response.Body;
        await using var responseBody = new MemoryStream();
        context.Response.Body = responseBody;

        try
        {
            await next(context);
        }
        finally
        {
            stopwatch.Stop();

            responseBody.Seek(0, SeekOrigin.Begin);
            var isText = context.Response.ContentType?.StartsWith("application/json") == true;
            var responseText = isText ? await new StreamReader(responseBody).ReadToEndAsync() : null;
            responseBody.Seek(0, SeekOrigin.Begin);

            var user = context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "anonymous";

            var logMessage = new StringBuilder()
                .AppendLine("HTTP Request/Response Log:")
                .AppendLine($"  Path: {request.Path}{request.QueryString}")
                .AppendLine($"  Method: {request.Method}")
                .AppendLine($"  Status: {context.Response.StatusCode}")
                .AppendLine($"  User: {user}")
                .AppendLine($"  Duration: {stopwatch.ElapsedMilliseconds} ms");

            if (!string.IsNullOrWhiteSpace(requestBody))
                logMessage.AppendLine($"  Request Body: {MaskSecrets(requestBody)}");

            if (!string.IsNullOrWhiteSpace(responseText))
                logMessage.AppendLine($"  Response Body: {MaskSecrets(responseText)}");

            var elapsed = stopwatch.ElapsedMilliseconds;
            if (elapsed > SlowRequestThresholdMs)
            {
                logger.LogWarning("[SLOW REQUEST] {Path} took {Elapsed} ms", request.Path, elapsed);

                // A failed write to the slow-request file must not break the response.
                try
                {
                    var logDir = Path.Combine(AppContext.BaseDirectory, "Logs");
                    Directory.CreateDirectory(logDir);
                    var logPath = Path.Combine(logDir, "slow-requests.log");
                    await File.AppendAllTextAsync(logPath, $"{DateTime.UtcNow:u} | {request.Path} | {elapsed} ms{Environment.NewLine}");
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Failed writing slow-request log.");
                }
            }

            logger.LogInformation("{Log}", logMessage.ToString());

            // Send the buffered response (also the JSON error message) to the client.
            context.Response.Body = originalBodyStream;
            await responseBody.CopyToAsync(originalBodyStream);
        }
    }

    /// <summary>Replaces the values of password and token fields with "***".</summary>
    public static string MaskSecrets(string json) => SecretField().Replace(json, "$1\"***\"");

    [GeneratedRegex("(\"(?:password|confirmPassword|currentPassword|newPassword|accessToken|refreshToken)\"\\s*:\\s*)\"(?:[^\"\\\\]|\\\\.)*\"", RegexOptions.IgnoreCase)]
    private static partial Regex SecretField();
}
