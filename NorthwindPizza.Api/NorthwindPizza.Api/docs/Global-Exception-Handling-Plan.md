# 🌐 Global Exception Handling Implementation Plan

> **Implementation status:** 🟡 Code changes implemented; build verification in progress. Update tracker after validation.

## 🎯 Goal

Standardize API error handling through the registered `GlobalExceptionHandler`, include a useful request trace identifier in every applicable `ErrorResponse`, and keep internal exception details out of client responses.

## 🔍 Current state

- `Program.cs` registers `GlobalExceptionHandler` and now activates it with `app.UseExceptionHandler()`; the duplicate inline error response branch has been removed.
- `GlobalExceptionHandler` maps `ApiException` status codes/messages, logs the request trace identifier for both expected and unexpected failures, and includes it in the JSON response. Unexpected exceptions still receive a generic message.
- `ApiException` and the derived exception classes exist under `ExceptionHandling`; ensure their messages are appropriate for returning to API clients.
- `ErrorResponse` now uses System.Text.Json property-name metadata and includes `TraceId`.
- Direct controller-created `ErrorResponse` values now set the trace ID from the current `HttpContext`.

## 🛠️ Implementation steps

1. **🧱 Establish the ApiException hierarchy**
   - Identify the expected application exception types and their status-code mappings (currently intended: not found 404, bad request 400, conflict 409, unprocessable entity 422; unexpected exceptions 500).
	  - Add an abstract `ApiException : Exception` base class carrying the HTTP status code. Make each supported API exception inherit from `ApiException` and assign its status code in that specific derived type.
   - Only put messages intended to be safe for clients in `ApiException` instances. Unexpected non-`ApiException` failures must keep the generic 500 response; do not expose their exception message or stack trace.
   - Keep unknown exceptions mapped to a generic 500 response and log the exception server-side.

	  Example hierarchy for the exception types currently named by the handler (put each class in its own file under `ExceptionHandling`, or adapt existing files):

   ```csharp
	  using Microsoft.AspNetCore.Http;

   namespace NorthwindPizza.Api.ExceptionHandling;

	  public abstract class ApiException(string message, int statusCode) : Exception(message)
   {
		  public int StatusCode { get; } = statusCode;
   }

	  public sealed class NotFoundException(string message)
	   : ApiException(message, StatusCodes.Status404NotFound)
   {
   }

	  public sealed class BadRequestException(string message)
	   : ApiException(message, StatusCodes.Status400BadRequest)
   {
   }

	  public sealed class ConflictException(string message)
	   : ApiException(message, StatusCodes.Status409Conflict)
   {
   }

   public sealed class UnprocessableException(string message)
	   : ApiException(message, StatusCodes.Status422UnprocessableEntity)
   {
   }
   ```

	  These declarations use C# primary constructors supported by the project's .NET 10 target. If an exception category is not needed, omit its derived type rather than adding an unused mapping.

2. **🔌 Use one registered global handler**
   - Keep `builder.Services.AddExceptionHandler<GlobalExceptionHandler>()` in service registration.
   - Replace the inline exception-handler branch in `Program.cs` with the middleware activation that invokes registered exception handlers (`app.UseExceptionHandler()`); remove the duplicate inline response implementation.
   - Place the exception middleware before application middleware and endpoint execution whose failures it should handle. Preserve the existing HTTPS, CORS, authorization, and controller behavior otherwise.
   - Retain `IExceptionHandler.TryHandleAsync` as the single place for exception-to-status mapping, logging, and exception-response writing. Continue passing its cancellation token to the JSON writer and return `true` only after handling the exception.

   In `Program.cs`, retain the service registration and place the middleware near the start of the pipeline, immediately after `builder.Build()`. Remove the inline handler block:

   ```csharp
   var app = builder.Build();

   app.UseExceptionHandler();

   app.UseHttpsRedirection();
   app.UseCors("AllowAngularClient");
   ```

   Keep the existing endpoint mapping and authorization middleware in their appropriate positions after this section; this snippet illustrates only the exception middleware placement.

3. **🧾 Extend the response and define the trace-ID contract**
   - Add a `TraceId` string property to `ErrorResponse`, serialized as `traceId` using System.Text.Json-compatible metadata (for example, `JsonPropertyName`). Keep the existing `statusCode` and `message` fields stable.
   - Populate the field from `httpContext.TraceIdentifier` and use that same value in structured logs. This is the request identifier already used by the handler; it avoids returning a different identifier from the one operators can find in logs.
   - If the API specifically needs a distributed tracing identifier instead, make that an explicit contract decision: use the current `Activity` trace ID consistently and define a fallback to `HttpContext.TraceIdentifier`. Do not blindly echo an unvalidated client-supplied correlation header.
   - Set the response status from the mapped status code, return JSON, and never include stack traces or internal exception details in the response.

   For the current `WriteAsJsonAsync` serialization path, replace the Newtonsoft.Json attributes with System.Text.Json attributes and add the trace property:

   ```csharp
   using System.Text.Json.Serialization;

   public class ErrorResponse
   {
	   [JsonPropertyName("statusCode")]
	   public int StatusCode { get; set; }

	   [JsonPropertyName("message")]
	   public string Message { get; set; } = string.Empty;

	   [JsonPropertyName("traceId")]
	   public string TraceId { get; set; } = string.Empty;
   }
   ```

	  In `GlobalExceptionHandler.TryHandleAsync`, map any `ApiException` using its status code and safe client message; unexpected exceptions use the generic 500. Use the same trace value in the log and payload. The following is the replacement for the method's mapping/logging/response body; retain the method signature and class constructor already present:

   ```csharp
   var (statusCode, message) = exception switch
   {
		  ApiException apiException => (apiException.StatusCode, apiException.Message),
	   _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred."),
   };

   var traceId = httpContext.TraceIdentifier;

   if (statusCode >= StatusCodes.Status500InternalServerError)
   {
	   this.logger.LogError(
		   exception,
		   "An unexpected error occurred. TraceId: {TraceId}",
		   traceId);
   }
   else
   {
	   this.logger.LogWarning(
		   "Request failed with status {StatusCode}. TraceId: {TraceId}",
		   statusCode,
		   traceId);
   }

   var response = new ErrorResponse
   {
	   StatusCode = statusCode,
	   Message = message,
	   TraceId = traceId,
   };

   httpContext.Response.StatusCode = statusCode;
   await httpContext.Response.WriteAsJsonAsync(response, cancellationToken);

   return true;
   ```

4. **🎯 Align non-exception error responses**
   - Review controller actions that construct `ErrorResponse` directly. Decide whether all error payloads must have a trace ID; if so, populate it consistently for these paths too, preferably through a small shared response-construction helper rather than duplicated request-ID logic.
   - Preserve intentional controller status codes and behavior; this step is response-contract alignment, not a requirement to convert every error result into a thrown exception.
   - Confirm generated OpenAPI response schemas reflect the extended `ErrorResponse` model wherever it is declared.

   If the decision is that every `ErrorResponse` includes a trace ID, add the following property to each controller-created response initializer (the controller base class exposes `HttpContext`):

   ```csharp
   return this.StatusCode(StatusCodes.Status404NotFound, new ErrorResponse
   {
	   StatusCode = StatusCodes.Status404NotFound,
	   Message = message,
	   TraceId = this.HttpContext.TraceIdentifier,
   });
   ```

   Apply the same assignment to every direct `ErrorResponse` initializer, while preserving each action's existing status and message. A shared factory can be considered if it fits existing project conventions and avoids repeated initialization without changing controller behavior.

5. **🧪 Verify behavior**
   - Build the API project and run its relevant tests.
   - Add or update tests to verify each supported exception mapping and status, response content type, and presence of the same trace ID in the response and structured logs where practical.
   - Verify an unknown exception returns a generic 500 without leaking its message or stack trace.
   - Verify the serialized JSON field names remain `statusCode`, `message`, and `traceId`, including for controller-created error responses covered by the contract.
   - Exercise middleware ordering so failures from downstream middleware and controller execution are handled, and confirm the existing CORS, authorization, and endpoint behavior remains intact.

## 📊 Status tracker

**Status key:** ⬜ Not started · 🟡 In progress · ✅ Done

| # | Change to implement | Status | Verification |
|---|---|---|---|
| 1 | Add `ApiException : Exception` with a status code; derive supported API exception types from it and remove unused types/mappings. | ✅ Done | Existing derived classes use the intended HTTP status codes; build verification pending. |
| 2 | Extend `ErrorResponse` with `TraceId` and use System.Text.Json-compatible field names. | ✅ Done | Build and serialized JSON verification pending. |
| 3 | Map `ApiException` in `GlobalExceptionHandler`; log and return one canonical `HttpContext.TraceIdentifier`, keeping unknown exceptions generic. | ✅ Done | Build and runtime behavior verification pending. |
| 4 | Remove the inline `Program.cs` exception branch and activate the registered handler early with `app.UseExceptionHandler()`. | ✅ Done | Build and downstream exception behavior verification pending. |
| 5 | Apply the agreed trace-ID contract to controller-created `ErrorResponse` instances. | ✅ Done | Build and controller response verification pending. |
| 6 | Update/add focused tests and check OpenAPI response schemas. | 🟡 In progress | No test project is present in the solution; perform available build/OpenAPI verification. |

## 📁 Files expected to change when this plan is implemented

- `NorthwindPizza.Api/Program.cs`
- `NorthwindPizza.Api/ExceptionHandling/GlobalExceptionHandler.cs`
- `NorthwindPizza.Api/ExceptionHandling/ApiException.cs` and derived exception classes
- `NorthwindPizza.Api.DTO/Response/ErrorResponse.cs`
- Relevant controller response construction and tests, if the trace-ID contract applies to those responses
