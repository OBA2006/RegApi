using RegApi.Services;
using System.Text;

namespace RegApi.Middleware
{
    public class EncryptionMiddleware
    {
        private readonly RequestDelegate _next;

        public EncryptionMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context, IApiCryptoService cryptoService)
        {
            // SKIP encryption for Swagger UI & Public endpoints
            if (context.Request.Path.Value.Contains("/swagger") ||
    context.Request.Path.Value.Contains("/api/Auth/audit-logs") ||
    context.Request.Path.Value.Contains("/api/Auth/login")) // ADD THIS LINE
            {
                await _next(context);
                return;
            }

            // ==========================================
            // PART A: DECRYPT INCOMING REQUEST
            // ==========================================
            context.Request.EnableBuffering();

            using (var reader = new StreamReader(context.Request.Body, Encoding.UTF8, leaveOpen: true))
            {
                var encryptedBody = await reader.ReadToEndAsync();

                // Swagger sometimes wraps raw strings in quotes. Let's strip them!
                encryptedBody = encryptedBody.Trim('"');

                if (!string.IsNullOrEmpty(encryptedBody) && !encryptedBody.StartsWith("{"))
                {
                    // Turn Gibberish -> JSON
                    var decryptedJson = cryptoService.Decrypt(encryptedBody);
                    var stream = new MemoryStream(Encoding.UTF8.GetBytes(decryptedJson));

                    context.Request.Body = stream;
                    context.Request.ContentLength = stream.Length;
                }
                else
                {
                    // Reset stream position if we didn't read it
                    context.Request.Body.Position = 0;
                }
            }

            // ==========================================
            // PART B: ENCRYPT OUTGOING RESPONSE
            // ==========================================
            var originalBodyStream = context.Response.Body;

            using (var newBodyStream = new MemoryStream())
            {
                context.Response.Body = newBodyStream;

                try
                {
                    // Let the Controller run
                    await _next(context);

                    // If successful, restore stream and encrypt
                    context.Response.Body = originalBodyStream;
                    newBodyStream.Seek(0, SeekOrigin.Begin);

                    var jsonResponse = await new StreamReader(newBodyStream).ReadToEndAsync();

                    if (!string.IsNullOrEmpty(jsonResponse))
                    {
                        var encryptedResponse = cryptoService.Encrypt(jsonResponse);
                        var responseBytes = Encoding.UTF8.GetBytes(encryptedResponse);

                        context.Response.ContentType = "text/plain";
                        context.Response.ContentLength = responseBytes.Length;

                        await originalBodyStream.WriteAsync(responseBytes, 0, responseBytes.Length);
                    }
                }
                finally
                {
                    // SAFETY NET: If the API crashes, ALWAYS restore the original stream 
                    // so the GlobalExceptionMiddleware can write the JSON error message to the user!
                    context.Response.Body = originalBodyStream;
                }
            }
        }
    }
}