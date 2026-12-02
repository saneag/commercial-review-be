using Intercon.Application.Abstractions;
using Intercon.Application.PerformanceLogsManagement.GetPerformanceLogs;
using MediatR;

namespace Intercon.Application.Behaviors;

public class PerformancePipelineBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse?>
    where TRequest : notnull
{
    public PerformancePipelineBehavior(IPerformanceLogRepository performanceLogRepository)
    {
        _performanceLogRepository = performanceLogRepository;
    }

    private readonly IPerformanceLogRepository _performanceLogRepository;

    public async Task<TResponse?> Handle(TRequest request, RequestHandlerDelegate<TResponse?> next, CancellationToken cancellationToken)
    {
        TResponse? result = default;
        var startTime = DateTime.UtcNow;
        try
        {
            result = await next();
            var endTime = DateTime.UtcNow;

            if (request is not GetPerformanceLogsQuery)
                await LogAsync(typeof(TRequest).Name, true, startTime, endTime);
        }
        catch (Exception e)
        {
            if (request is not GetPerformanceLogsQuery)
                await LogAsync(typeof(TRequest).Name, false, startTime, DateTime.UtcNow);
            throw;
        }

        return result;
    }

    // Awaited so the log insert can't overlap the next operation on the shared DbContext.
    private async Task LogAsync(string requestName, bool isSuccess, DateTime startTime, DateTime endTime)
    {
        try
        {
            await _performanceLogRepository.AddLogAsync(
                requestName, isSuccess, startTime, endTime, CancellationToken.None);
        }
        catch
        {
            // Performance logging must never fail the request.
        }
    }
}