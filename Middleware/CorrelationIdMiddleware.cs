using Serilog.Context;

namespace RegApi.Middleware
{
    public class CorrelationIdMiddleware
    {
        private readonly RequestDelegate _next;
        private const string CorrelationIdHeader = "X-Correlation-Id";

        public CorrelationIdMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // 1. Check if the request already has an ID (from Frontend or Gateway)
            string correlationId = context.Request.Headers[CorrelationIdHeader].FirstOrDefault();

            // 2. If not, generate a new one
            if (string.IsNullOrEmpty(correlationId))
            {
                correlationId = Guid.NewGuid().ToString();
            }

            // 3. Add it to the Response Headers (so the client can see it)
            context.Response.Headers.TryAdd(CorrelationIdHeader, correlationId);

            // 4. Store it in HttpContext so other parts of the app (like AuditMiddleware) can use it
            context.Items["CorrelationId"] = correlationId;

            // 5. PUSH to Serilog Context
            // This ensures every log written inside this scope has the CorrelationId attached automatically!
            using (LogContext.PushProperty("CorrelationId", correlationId))
            {
                await _next(context);
            }
        }
    }
}