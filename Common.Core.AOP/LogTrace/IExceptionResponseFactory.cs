using System;
using System.Threading.Tasks;

namespace Common.Core.AOP.LogTrace
{
    public interface IExceptionResponseFactory
    {
        Task<object?> CreateExceptionResponse(Type returnType, string traceId, Exception exception);
    }
}
