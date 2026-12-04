namespace CoreService.Application.DTOs;

public record TransactionItemResponseDto(
    string Name,
    string Category,
    decimal Price
);

public record TransactionResponseDto(
    Guid Id,
    string? MerchantName,
    decimal TotalValue,
    string Category,
    DateTime OccurredOn,
    List<TransactionItemResponseDto> Items
);

public record CreateTransactionRequestDto(
    string MerchantName,
    decimal TotalValue,
    string Category,
    DateTime? OccurredOn
);