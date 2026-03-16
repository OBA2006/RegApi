namespace RegApi.Exceptions;
public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message) { }
}