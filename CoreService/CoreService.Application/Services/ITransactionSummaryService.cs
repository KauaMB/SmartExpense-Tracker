using CoreService.Application.DTOs;

namespace CoreService.Application.Services;

public interface ITransactionSummaryService
{
    Task<TransactionSummaryDto> GetSummaryAsync(int? month = null, int? year = null);
}