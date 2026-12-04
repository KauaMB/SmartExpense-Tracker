using CoreService.Domain.Entities;
using CoreService.Domain.Interfaces;
using FinancialApp.Shared.Events;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace CoreService.Infrastructure.Consumers;

public class ReceiptProcessedConsumer : IConsumer<ReceiptProcessedEvent>
{
    private readonly ITransactionRepository _repository;
    private readonly ILogger<ReceiptProcessedConsumer> _logger;

    public ReceiptProcessedConsumer(ITransactionRepository repository, ILogger<ReceiptProcessedConsumer> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<ReceiptProcessedEvent> context)
    {
        var message = context.Message;
        _logger.LogInformation("A processar recibo para a Transação {TransactionId}...", message.TransactionId);

        // 1. Buscar a transação original na base de dados
        var transaction = await _repository.GetByIdAsync(message.TransactionId);
        var isNewTransaction = transaction == null;

        if (isNewTransaction)
        {
            _logger.LogInformation("Transação {TransactionId} não encontrada. Criando nova transação automaticamente.", message.TransactionId);

            transaction = new Transaction
            {
                Id = message.TransactionId == Guid.Empty ? Guid.NewGuid() : message.TransactionId,
                Date = DateTime.UtcNow,
                Category = message.Items?.FirstOrDefault()?.Category ?? "Geral"
            };
        }

        // 2. Atualizar os dados de cabeçalho da fatura
        transaction!.TotalValue = message.ExtractedTotal;
        transaction.MerchantName = message.MerchantName;

        if (message.ExtractedDate.HasValue)
        {
            var extractedDate = message.ExtractedDate.Value;
            transaction.OccurredOn = extractedDate.Kind == DateTimeKind.Unspecified
                ? DateTime.SpecifyKind(extractedDate, DateTimeKind.Utc)
                : extractedDate.ToUniversalTime();
        }

        // 3. Iterar sobre a lista de itens recebida
        if (message.Items != null && message.Items.Any())
        {
            foreach (var itemDto in message.Items)
            {
                var transactionItem = new TransactionItem
                {
                    Name = itemDto.Name,
                    Category = itemDto.Category,
                    Price = itemDto.Price,
                    TransactionId = transaction.Id
                };

                transaction.Items.Add(transactionItem);
            }
        }

        // 4. Salvar na base de dados (Insert se for nova, Update se já existia)
        if (isNewTransaction)
        {
            await _repository.AddAsync(transaction);
        }
        else
        {
            await _repository.UpdateAsync(transaction);
        }

        _logger.LogInformation(
            "Transação {TransactionId} salva com sucesso! {ItemCount} produtos categorizados e guardados.",
            transaction.Id,
            message.Items?.Count ?? 0
        );
    }
}