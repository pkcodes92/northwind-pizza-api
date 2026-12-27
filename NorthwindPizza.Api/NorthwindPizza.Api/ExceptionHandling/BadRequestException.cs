namespace NorthwindPizza.Api.ExceptionHandling
{
    public class BadRequestException(string message) : ApiException(StatusCodes.Status400BadRequest, message)
    {
    }
}
