using CoreService.Application.DTOs;
using CoreService.Application.Services;
using CoreService.Domain.Entities;
using CoreService.Domain.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CoreService.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TransactionsController : ControllerBase
{
    private readonly ITransactionRepository _repository;
    private readonly ITransactionSummaryService _summaryService;

    public TransactionsController(
        ITransactionRepository repository,
        ITransactionSummaryService summaryService)
    {
        _repository = repository;
        _summaryService = summaryService;
    }

    // GET: api/transactions/summary?month=12&year=2026
    [HttpGet("summary")]
    public async Task<ActionResult<TransactionSummaryDto>> GetSummary(
        [FromQuery] int? month,
        [FromQuery] int? year)
    {
        if (month is < 1 or > 12)
            return BadRequest(new { message = "O mês deve estar entre 1 e 12." });

        var summary = await _summaryService.GetSummaryAsync(month, year);
        return Ok(summary);
    }

    // GET: api/transactions
    [HttpGet]
    public async Task<ActionResult<IEnumerable<TransactionResponseDto>>> GetAll()
    {
        var transactions = await _repository.GetAllAsync();

        var response = transactions.Select(t => MapToResponse(t));

        return Ok(response);
    }

    // GET: api/transactions/{id}
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TransactionResponseDto>> GetById(Guid id)
    {
        var transaction = await _repository.GetByIdAsync(id);

        if (transaction is null)
            return NotFound(new { message = "Transação não encontrada." });

        return Ok(MapToResponse(transaction));
    }

    // POST: api/transactions (para gastos manuais sem foto de cupom)
    [HttpPost]
    public async Task<ActionResult<TransactionResponseDto>> Create([FromBody] CreateTransactionRequestDto request)
    {
        var occurredOn = request.OccurredOn.HasValue
            ? (request.OccurredOn.Value.Kind == DateTimeKind.Unspecified
                ? DateTime.SpecifyKind(request.OccurredOn.Value, DateTimeKind.Utc)
                : request.OccurredOn.Value.ToUniversalTime())
            : DateTime.UtcNow;

        var transaction = new Transaction
        {
            Id = Guid.NewGuid(),
            MerchantName = request.MerchantName,
            TotalValue = request.TotalValue,
            Category = string.IsNullOrWhiteSpace(request.Category) ? "Geral" : request.Category,
            Date = DateTime.UtcNow,
            OccurredOn = occurredOn
        };

        await _repository.AddAsync(transaction);

        var response = MapToResponse(transaction);
        return CreatedAtAction(nameof(GetById), new { id = transaction.Id }, response);
    }

    // DELETE: api/transactions/{id}
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var transaction = await _repository.GetByIdAsync(id);

        if (transaction is null)
            return NotFound(new { message = "Transação não encontrada." });

        await _repository.DeleteAsync(transaction);
        return NoContent();
    }

    private static TransactionResponseDto MapToResponse(Transaction t) =>
        new(
            t.Id,
            t.MerchantName,
            t.TotalValue,
            t.Category,
            t.OccurredOn,
            t.Items.Select(i => new TransactionItemResponseDto(i.Name, i.Category, i.Price)).ToList()
        );
}