using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

namespace Module.Infrastructure.Middleware
{
    public class RequestLoggingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<RequestLoggingMiddleware> _logger;

        public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // Start timing
            var stopwatch = Stopwatch.StartNew();
            
            // Capture request details
            var requestMethod = context.Request.Method;
            var requestPath = context.Request.Path;
            var requestQuery = context.Request.QueryString;
            var userAgent = context.Request.Headers.UserAgent.ToString();
            var clientIp = context.Connection.RemoteIpAddress?.ToString();
            
            _logger.LogInformation("Request started: {Method} {Path}{Query} from {ClientIp} ({UserAgent})",
                requestMethod, requestPath, requestQuery, clientIp, userAgent);

            try
            {
                // Enable buffering so we can read the response later
                context.Response.Body = GetResponseBuffer(context.Response.Body, out var originalBody);
                
                // Continue down the middleware pipeline
                await _next(context);
                
                // Log the response
                stopwatch.Stop();
                var statusCode = context.Response.StatusCode;
                var elapsedMs = stopwatch.ElapsedMilliseconds;
                
                _logger.LogInformation("Request completed: {StatusCode} in {ElapsedMs}ms - {Method} {Path}{Query}",
                    statusCode, elapsedMs, requestMethod, requestPath, requestQuery);

                // Copy the buffer to the original stream and release the buffer
                await CopyResponseAndReleaseBuffer(context.Response.Body, originalBody);
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                _logger.LogError(ex, "Request failed: {Method} {Path}{Query} after {ElapsedMs}ms",
                    requestMethod, requestPath, requestQuery, stopwatch.ElapsedMilliseconds);
                throw;
            }
        }

        private Stream GetResponseBuffer(Stream originalBody, out Stream workStream)
        {
            workStream = originalBody;
            return new MemoryStream();
        }

        private async Task CopyResponseAndReleaseBuffer(Stream responseBuffer, Stream originalBody)
        {
            responseBuffer.Seek(0, SeekOrigin.Begin);
            await responseBuffer.CopyToAsync(originalBody);
        }
    }
}
