using CoreService.Application.DTOs;
using CoreService.Domain.Interfaces;

namespace CoreService.Application.Services;

public class TransactionSummaryService : ITransactionSummaryService
{
    private readonly ITransactionRepository _repository;

    public TransactionSummaryService(ITransactionRepository repository)
    {
        _repository = repository;
    }

    public async Task<TransactionSummaryDto> GetSummaryAsync(int? month = null, int? year = null)
    {
        var transactions = await _repository.GetAllAsync();

        if (month.HasValue)
            transactions = transactions.Where(t => t.OccurredOn.Month == month.Value);

        if (year.HasValue)
            transactions = transactions.Where(t => t.OccurredOn.Year == year.Value);

        var filteredList = transactions.ToList();
        var totalSpent = filteredList.Sum(t => t.TotalValue);

        var categories = filteredList
            .GroupBy(t => string.IsNullOrWhiteSpace(t.Category) ? "Geral" : t.Category)
            .Select(group =>
            {
                var categoryTotal = group.Sum(t => t.TotalValue);
                var percentage = totalSpent > 0
                    ? Math.Round((categoryTotal / totalSpent) * 100, 2)
                    : 0;

                return new CategorySummaryDto(
                    Category: group.Key,
                    Total: categoryTotal,
                    Percentage: percentage,
                    TransactionCount: group.Count()
                );
            })
            .OrderByDescending(c => c.Total)
            .ToList();

        return new TransactionSummaryDto(
            TotalSpent: totalSpent,
            TotalTransactions: filteredList.Count,
            Categories: categories
        );
    }
}