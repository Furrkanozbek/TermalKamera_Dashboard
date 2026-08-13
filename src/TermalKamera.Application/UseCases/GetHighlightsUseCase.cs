using TermalKamera.Application.DTOs;
using TermalKamera.Application.Interfaces;
using TermalKamera.Domain.Entities;

namespace TermalKamera.Application.UseCases;

public class GetHighlightsUseCase
{
    private readonly IThermalRecordRepository _repository;

    public GetHighlightsUseCase(IThermalRecordRepository repository) => _repository = repository;

    public async Task<List<ThermalRecord>> ExecuteAsync(int topN = 20, CancellationToken ct = default)
        => await _repository.GetHighlightsAsync(topN, ct);
}
