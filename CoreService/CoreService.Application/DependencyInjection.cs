using CoreService.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CoreService.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ITransactionSummaryService, TransactionSummaryService>();
        return services;
    }
}