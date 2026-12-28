// <copyright file="ConflictException.cs" company="NY Tech">
// ©️ 2026. All Rights Reserved.
// </copyright>

namespace NorthwindPizza.Api.ExceptionHandling;

/// <summary>
/// This class represents the exception when there is a conflict of information.
/// </summary>
/// <param name="message">The relevant message to render to the caller.</param>
public class ConflictException(string message)
    : ApiException(StatusCodes.Status409Conflict, message)
{
}
