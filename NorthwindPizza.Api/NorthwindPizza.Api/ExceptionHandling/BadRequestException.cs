// <copyright file="BadRequestException.cs" company="NY Tech">
// ©️ 2026. All Rights Reserved.
// </copyright>

namespace NorthwindPizza.Api.ExceptionHandling;

/// <summary>
/// This class represents the exception for the bad request error.
/// </summary>
/// <param name="message">The relevant message to render to the caller.</param>
public class BadRequestException(string message)
    : ApiException(StatusCodes.Status400BadRequest, message)
{
}
