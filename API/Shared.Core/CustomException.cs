using System;
using System.Collections.Generic;
using System.Net;
using Microsoft.AspNetCore.Mvc;

namespace Shared.Core;

public class CustomException(
    string message,
    List<string>? errors = default,
    HttpStatusCode statusCode = HttpStatusCode.InternalServerError)
    : Exception(message)
{
    public List<string>? ErrorMessages { get; } = errors ?? new List<string> { message };

    public HttpStatusCode StatusCode { get; } = statusCode;
}

public class CustomProblemDetails : ProblemDetails
{
    public bool IsError => true;
}