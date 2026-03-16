namespace RegApi.Models;

public class ApiErrorResponse
{
    
    public required string TraceId { get; set; }
    public required string ErrorCode { get; set; }
    public required string Message { get; set; }
    public DateTime Timestamp { get; set; }
}