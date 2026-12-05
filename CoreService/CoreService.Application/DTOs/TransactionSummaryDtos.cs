namespace CoreService.Application.DTOs;

public record CategorySummaryDto(
    string Category,
    decimal Total,
    decimal Percentage,
    int TransactionCount
);

public record TransactionSummaryDto(
    decimal TotalSpent,
    int TotalTransactions,
    List<CategorySummaryDto> Categories
);