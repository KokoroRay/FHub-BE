using Content.Application.DTOs.Workflows;
using Content.Application.Features.Queries.Workflows;
using Content.Domain.Entities;

namespace Content.Application.Interfaces;

/// <summary>
/// Repository contract for Workflow aggregate persistence.
/// </summary>
public interface IWorkflowRepository
{
    /// <summary>Adds a new Workflow (with its steps) to the change tracker.</summary>
    void Add(Workflow workflow);

    /// <summary>
    /// Finds a non-deleted workflow by id, eagerly loading its steps and tags.
    /// Returns null if not found or soft-deleted.
    /// </summary>
    Task<Workflow?> FindAsync(long id, CancellationToken ct);

    /// <summary>Persists changes for the given workflow (insert or update).</summary>
    Task SaveAsync(Workflow workflow, CancellationToken ct);

    /// <summary>Returns a paged, filtered list of workflows.</summary>
    Task<WorkflowPage> ListAsync(GetWorkflowsListQuery query, CancellationToken ct);
}
