using ArxOne.MrAdvice.Advice;
using Elastic.Apm;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using System;
using System.Diagnostics;
using System.Threading.Tasks;

namespace Common.Core.AOP.LogTrace
{
    /// <summary>
    /// Log Trace Attribute to log method execution time and trace id, and will catch exceptions and return a response with the exception message.
    /// Depends on IRequestContext to get the TraceId.
    /// Depends on ILogger to log the information.
    /// Depends on the ReturnType to create a response instance in case of exception, which should have a constructor with (string message, bool success).
    /// </summary>
    public class LogTraceAttribute : Attribute, IMethodAsyncAdvice
    {
        public Type ReturnType { get; set; }

        public LogTraceAttribute(Type returnType)
        {
            ReturnType = returnType;
        }

        /// <summary>
        /// Depends on IRequestContext to get the TraceId and logs the execution time of the method.
        /// </summary>
        /// <param name="context"></param>
        /// <returns></returns>
        public async Task Advise(MethodAsyncAdviceContext context)
        {
            var stopWatch = Stopwatch.StartNew();

            var serviceProvider = context.GetMemberServiceProvider();

            var requestContext = serviceProvider?.GetRequiredService<IRequestContext>();

            var logger = serviceProvider?.GetRequiredService<ILogger>();

            var apmTransaction = Agent.Tracer.CurrentTransaction;

            logger?.Information($"Trace Id: {{TraceId}}, Transaction Id: {{APMTransactionId}} Executing {{MetricExecutionTarget}}", requestContext?.TraceId, apmTransaction?.Id, context.Target);

            try
            {
                await context.ProceedAsync().ConfigureAwait(false);
                logger?.Information($"Trace Id: {{TraceId}}, Transaction Id: {{APMTransactionId}} Executed successfully {{MetricExecutionTargetSuccess}} in {{MetricExecutionTimeInMs}} ms.", requestContext?.TraceId, apmTransaction?.Id, context.Target, stopWatch.ElapsedMilliseconds);
            }
            catch (Exception ex)
            {
                logger?.Error(ex, $"Trace Id: {{TraceId}}, Transaction Id: {{APMTransactionId}} Executed fail {{MetricExecutionTargetFailure}}.", requestContext?.TraceId, apmTransaction?.Id, context.Target);

                if (ReturnType is null)
                {
                    throw;
                }

                var response = Activator.CreateInstance(ReturnType, 
                            requestContext?.TraceId != null
                                ? Guid.Parse(requestContext.TraceId)
                                : Guid.Empty,
                            false, ex.Message);
                context.ReturnValue = Task.FromResult(response);
            }
            finally
            {
                stopWatch.Stop();
            }
        }
    }
}