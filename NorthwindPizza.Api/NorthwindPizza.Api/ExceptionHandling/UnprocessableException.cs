// <copyright file="UnprocessableException.cs" company="NY Tech">
// ©️ 2026. All Rights Reserved.
// </copyright>

namespace NorthwindPizza.Api.ExceptionHandling;

/// <summary>
/// This class represents the exception for when there is an operation that cannot be completed.
/// </summary>
/// <param name="message">The relevant message that is being rendered to the caller.</param>
public class UnprocessableException(string message)
    : ApiException(StatusCodes.Status422UnprocessableEntity, message)
{
}
