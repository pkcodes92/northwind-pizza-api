// <copyright file="NotFoundException.cs" company="NY Tech">
// ©️ 2026. All Rights Reserved.
// </copyright>

namespace NorthwindPizza.Api.ExceptionHandling;

/// <summary>
/// This class represents the exception for the 404 error.
/// </summary>
/// <param name="message">The relevant message to render to the caller.</param>
public class NotFoundException(string message)
    : ApiException(StatusCodes.Status404NotFound, message)
{
}
