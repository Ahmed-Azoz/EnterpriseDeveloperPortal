using MediatR;
using EnterpriseDeveloperPortal.Application.Permissions.Dtos;
using EnterpriseDeveloperPortal.Domain.Entities;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Permissions.Commands.CreatePermission;

/// <summary>
/// Command that creates a new fine-grained access-control permission entry.
/// Returns a <see cref="Result{T}"/> carrying the created <see cref="PermissionDto"/> on success.
/// </summary>
/// <param name="ProjectId">Optional project scope. Pass <see langword="null"/> for system-wide permissions.</param>
/// <param name="ResourceId">Optional FK to a discovered Resource. Preferred over the legacy Resource*/ pair for new permissions.</param>
/// <param name="ResourceType">The type of resource being protected (e.g. <c>"Table"</c>).</param>
/// <param name="ResourceIdentifier">The specific resource instance (e.g. database or table name).</param>
/// <param name="Action">The permitted action (e.g. <c>"SELECT"</c>, <c>"UPDATE"</c>).</param>
/// <param name="Effect">Allow or Deny. Defaults to Allow.</param>
/// <param name="Priority">Conflict-resolution priority. Higher wins.</param>
/// <param name="Description">An optional human-readable description.</param>
public record CreatePermissionCommand(
    Guid? ProjectId,
    string ResourceType,
    string ResourceIdentifier,
    string Action,
    string? Description,
    Guid? ResourceId = null,
    PermissionEffect Effect = PermissionEffect.Allow,
    int Priority = 0,
    Guid? SubjectUserId = null) : IRequest<Result<PermissionDto>>;
