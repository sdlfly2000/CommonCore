using System;

namespace Common.Core.AOP.LogTrace
{
    public interface IExceptionResponseFactory
    {
        object? CreateExceptionResponse(Type returnType, string traceId, Exception exception);
    }
}
