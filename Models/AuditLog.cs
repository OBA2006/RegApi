using System.ComponentModel.DataAnnotations;

namespace RegApi.Models
{
    public class AuditLog
    {
        [Key]
        public int Id { get; set; }
        public string? UserId { get; set; }        // Who? (Null if login failed/anonymous)
        public string Action { get; set; } = "";   // POST, GET
        public string Endpoint { get; set; } = ""; // /api/auth/login
        public string? RequestPayload { get; set; } // The JSON sent (login data)
        public int ResponseStatus { get; set; }    // 200 (Success) vs 401 (Failed)
        public string? IpAddress { get; set; }
        public string? UserAgent { get; set; }
        public long DurationMs { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string? CorrelationId { get; set; }
    }
}