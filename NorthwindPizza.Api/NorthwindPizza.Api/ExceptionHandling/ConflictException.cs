namespace NorthwindPizza.Api.ExceptionHandling
{
    public class ConflictException(string message) : ApiException(StatusCodes.Status409Conflict, message)
    {
    }
}
