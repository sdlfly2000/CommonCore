using ArxOne.MrAdvice.Advice;
using Elastic.Apm;
using Elastic.Apm.Api;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Common.Core.AOP.LogTrace
{
    /// <summary>
    /// For observable span, it will log the execution time of the method and trace id, 
    /// and will catch exceptions and return a response with the exception message.
    /// </summary>
    public class SpanAttribute : Attribute, IMethodAsyncAdvice
    {
        private readonly string _actionName;

        public SpanAttribute(string actionName)
        {
            _actionName = actionName;
        }

        /// <summary>
        /// Depends on IRequestContext to get the TraceId and logs the execution time of the method.
        /// </summary>
        /// <param name="context"></param>
        /// <returns></returns>
        public async Task Advise(MethodAsyncAdviceContext context)
        {
            var targetCancellationToken = context.Arguments.SingleOrDefault(a => a.GetType() == typeof(CancellationToken));

            var cancellationToken = targetCancellationToken != null
                                        ? (CancellationToken)targetCancellationToken
                                        : CancellationToken.None;

            IExecutionSegment parent = (IExecutionSegment)Agent.Tracer.CurrentSpan ?? Agent.Tracer.CurrentTransaction;

            await parent.CaptureSpan(_actionName, ApiConstants.TypeApp, async span =>
            {
                try
                {
                    await context.ProceedAsync().ConfigureAwait(false);
                }
                catch(Exception ex)
                {
                    span.CaptureException(ex);
                }
            });
        }
    }
}