using System.Diagnostics;
using System.Text;
using RegApi.Data;
using RegApi.Models;

namespace RegApi.Middleware
{
    public class AuditMiddleware
    {
        private readonly RequestDelegate _next;

        public AuditMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context, IServiceProvider serviceProvider)
        {
            var stopwatch = Stopwatch.StartNew();

            // 1. Prepare to read the body
            context.Request.EnableBuffering();
            string requestBody = await ReadRequestBody(context.Request);

            // 2. Call the next middleware (The Controller)
            await _next(context);

            stopwatch.Stop();

            // 3. Log the result
            using (var scope = serviceProvider.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                // ➤ GET THE ENCRYPTION SERVICE
                var encryptionService = scope.ServiceProvider.GetRequiredService<RegApi.Services.IEncryptionService>();

                // ➤ ENCRYPT THE PAYLOAD
                string sensitivePayload = SanitizePayload(requestBody);
                string encryptedPayload = encryptionService.Encrypt(sensitivePayload);

                // ... inside InvokeAsync loop ...

                var auditLog = new AuditLog
                {
                    UserId = context.User?.Identity?.Name ?? "Anonymous",
                    Action = context.Request.Method,
                    Endpoint = context.Request.Path,
                    RequestPayload = encryptedPayload,
                    ResponseStatus = context.Response.StatusCode,

                    // ➤ CAPTURE THE ID:
                    CorrelationId = context.Items["CorrelationId"]?.ToString(),

                    IpAddress = context.Connection.RemoteIpAddress?.ToString(),
                    UserAgent = context.Request.Headers["User-Agent"].ToString(),
                    DurationMs = stopwatch.ElapsedMilliseconds,
                    CreatedAt = DateTime.UtcNow
                };

                // ... save to DB ...

                dbContext.AuditLogs.Add(auditLog);
                await dbContext.SaveChangesAsync();
            }
        }

        private async Task<string> ReadRequestBody(HttpRequest request)
        {
            request.Body.Position = 0;
            using var reader = new StreamReader(request.Body, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, bufferSize: 1024, leaveOpen: true);
            var body = await reader.ReadToEndAsync();
            request.Body.Position = 0;
            return body;
        }

        private string SanitizePayload(string payload)
        {
            // Simple security: If the body contains "password", truncate it.
            // In a real app, you would parse the JSON and mask the field properly.
            if (payload.Contains("password", StringComparison.OrdinalIgnoreCase))
            {
                return "[SENSITIVE DATA HIDDEN]";
            }
            return payload.Length > 500 ? payload.Substring(0, 500) + "..." : payload;
        }
    }
}