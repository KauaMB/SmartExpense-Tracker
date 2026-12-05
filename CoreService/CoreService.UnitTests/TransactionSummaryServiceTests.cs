using CoreService.Application.Services;
using CoreService.Domain.Entities;
using CoreService.Domain.Interfaces;
using NSubstitute;

namespace CoreService.UnitTests;

public class TransactionSummaryServiceTests
{
    private readonly ITransactionRepository _repository;
    private readonly TransactionSummaryService _sut; // System Under Test

    public TransactionSummaryServiceTests()
    {
        _repository = Substitute.For<ITransactionRepository>();
        _sut = new TransactionSummaryService(_repository);
    }

    [Fact]
    public async Task GetSummaryAsync_ShouldGroupByCategoryAndCalculatePercentagesCorrectly()
    {
        // Arrange
        var transactions = new List<Transaction>
        {
            new() { Id = Guid.NewGuid(), Category = "Alimentação", TotalValue = 100m, OccurredOn = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc) },
            new() { Id = Guid.NewGuid(), Category = "Alimentação", TotalValue = 50m, OccurredOn = new DateTime(2026, 12, 5, 0, 0, 0, DateTimeKind.Utc) },
            new() { Id = Guid.NewGuid(), Category = "Transporte", TotalValue = 50m, OccurredOn = new DateTime(2026, 12, 3, 0, 0, 0, DateTimeKind.Utc) }
        };

        _repository.GetAllAsync().Returns(transactions); 

        // Act
        var result = await _sut.GetSummaryAsync();

        // Assert
        Assert.Equal(200m, result.TotalSpent);
        Assert.Equal(3, result.TotalTransactions);
        Assert.Equal(2, result.Categories.Count);

        // Deve vir ordenado da categoria que mais gastou para a menor
        Assert.Equal("Alimentação", result.Categories[0].Category);
        Assert.Equal(150m, result.Categories[0].Total);
        Assert.Equal(75m, result.Categories[0].Percentage);
        Assert.Equal(2, result.Categories[0].TransactionCount);

        Assert.Equal("Transporte", result.Categories[1].Category);
        Assert.Equal(50m, result.Categories[1].Total);
        Assert.Equal(25m, result.Categories[1].Percentage);
        Assert.Equal(1, result.Categories[1].TransactionCount);
    }

    [Fact]
    public async Task GetSummaryAsync_WhenFilteredByMonthAndYear_ShouldReturnOnlyMatchingTransactions()
    {
        // Arrange
        var transactions = new List<Transaction>
        {
            new() { Id = Guid.NewGuid(), Category = "Mercado", TotalValue = 100m, OccurredOn = new DateTime(2026, 12, 5, 0, 0, 0, DateTimeKind.Utc) },
            new() { Id = Guid.NewGuid(), Category = "Mercado", TotalValue = 300m, OccurredOn = new DateTime(2026, 11, 20, 0, 0, 0, DateTimeKind.Utc) },
            new() { Id = Guid.NewGuid(), Category = "Mercado", TotalValue = 500m, OccurredOn = new DateTime(2025, 12, 5, 0, 0, 0, DateTimeKind.Utc) }
        };

        _repository.GetAllAsync().Returns(transactions);

        // Act
        var result = await _sut.GetSummaryAsync(month: 12, year: 2026);

        // Assert
        Assert.Equal(100m, result.TotalSpent);
        Assert.Equal(1, result.TotalTransactions);
        Assert.Single(result.Categories);
    }

    [Fact]
    public async Task GetSummaryAsync_WhenNoTransactionsExist_ShouldReturnZerosWithoutDividingByZero()
    {
        // Arrange
        _repository.GetAllAsync().Returns(Enumerable.Empty<Transaction>());

        // Act
        var result = await _sut.GetSummaryAsync(month: 12, year: 2026);

        // Assert
        Assert.Equal(0m, result.TotalSpent);
        Assert.Equal(0, result.TotalTransactions);
        Assert.Empty(result.Categories);
    }

    [Fact]
    public async Task GetSummaryAsync_WhenCategoryIsEmpty_ShouldFallbackToGeral()
    {
        // Arrange
        var transactions = new List<Transaction>
        {
            new() { Id = Guid.NewGuid(), Category = "   ", TotalValue = 80m, OccurredOn = new DateTime(2026, 12, 5, 0, 0, 0, DateTimeKind.Utc) }
        };

        _repository.GetAllAsync().Returns(transactions);

        // Act
        var result = await _sut.GetSummaryAsync();

        // Assert
        Assert.Single(result.Categories);
        Assert.Equal("Geral", result.Categories[0].Category);
    }
}