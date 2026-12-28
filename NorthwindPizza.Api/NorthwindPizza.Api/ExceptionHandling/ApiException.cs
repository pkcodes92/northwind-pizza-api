// <copyright file="ApiException.cs" company="NY Tech">
// ©️ 2026. All Rights Reserved.
// </copyright>

namespace NorthwindPizza.Api.ExceptionHandling;

/// <summary>
/// This class represents the base exception type.
/// </summary>
/// <param name="statusCode">The relevant HTTP status code.</param>
/// <param name="message">The message to be rendered to the caller.</param>
public abstract class ApiException(int statusCode, string message) : Exception(message)
{
    /// <summary>
    /// The relevant HTTP status code.
    /// </summary>
    public int StatusCode { get; } = statusCode;
}
