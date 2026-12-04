using CoreService.Domain.Entities;
using CoreService.Domain.Interfaces;
using CoreService.Infrastructure.Consumers;
using FinancialApp.Shared.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using NSubstitute;

namespace CoreService.UnitTests;

public class ReceiptProcessedConsumerTests
{
    [Fact]
    public async Task Consume_QuandoTransacaoNaoExiste_NaoDeveChamarUpdateAsync()
    {
        // 1. ARRANGE (Preparação)
        var repositoryMock = Substitute.For<ITransactionRepository>();
        var loggerMock = Substitute.For<ILogger<ReceiptProcessedConsumer>>();
        var contextMock = Substitute.For<ConsumeContext<ReceiptProcessedEvent>>();

        var transactionId = Guid.NewGuid();
        var evento = new ReceiptProcessedEvent(
            transactionId,
            150.00m,
            "Supermercado Teste",
            DateTime.UtcNow,
            new List<TransactionItemDto>
            {
                new("Arroz 5kg", "Alimentação", 30.00m)
            }
        );

        contextMock.Message.Returns(evento);
        repositoryMock.GetByIdAsync(transactionId).Returns((Transaction?)null);

        var consumer = new ReceiptProcessedConsumer(repositoryMock, loggerMock);

        // 2. ACT (Ação)
        await consumer.Consume(contextMock);

        // 3. ASSERT (Verificação)
        await repositoryMock.DidNotReceive().UpdateAsync(Arg.Any<Transaction>());
    }

    [Fact]
    public async Task Consume_QuandoTransacaoExiste_DeveAtualizarValoresEAdicionarItens()
    {
        // 1. ARRANGE
        var repositoryMock = Substitute.For<ITransactionRepository>();
        var loggerMock = Substitute.For<ILogger<ReceiptProcessedConsumer>>();
        var contextMock = Substitute.For<ConsumeContext<ReceiptProcessedEvent>>();

        var transactionId = Guid.NewGuid();
        var transacaoExistente = new Transaction
        {
            Id = transactionId,
            Items = new List<TransactionItem>()
        };

        var evento = new ReceiptProcessedEvent(
            transactionId,
            45.50m,
            "Padaria Central",
            new DateTime(2026, 12, 3),
            new List<TransactionItemDto>
            {
                new("Pão Francês", "Alimentação", 15.50m),
                new("Café", "Alimentação", 30.00m)
            }
        );

        contextMock.Message.Returns(evento);
        repositoryMock.GetByIdAsync(transactionId).Returns(transacaoExistente);

        var consumer = new ReceiptProcessedConsumer(repositoryMock, loggerMock);

        // 2. ACT
        await consumer.Consume(contextMock);

        // 3. ASSERT
        Assert.Equal("Padaria Central", transacaoExistente.MerchantName);
        Assert.Equal(45.50m, transacaoExistente.TotalValue);
        Assert.Equal(2, transacaoExistente.Items.Count);

        await repositoryMock.Received(1).UpdateAsync(transacaoExistente);
    }
}