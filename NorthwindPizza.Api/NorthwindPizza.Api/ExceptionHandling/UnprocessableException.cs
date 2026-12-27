namespace NorthwindPizza.Api.ExceptionHandling
{
    public class UnprocessableException(string message) : ApiException(StatusCodes.Status422UnprocessableEntity, message)
    {
    }
}
