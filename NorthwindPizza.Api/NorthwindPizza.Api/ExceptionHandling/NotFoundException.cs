namespace NorthwindPizza.Api.ExceptionHandling;

public class NotFoundException(string message) : ApiException(StatusCodes.Status404NotFound, message)
{
}
