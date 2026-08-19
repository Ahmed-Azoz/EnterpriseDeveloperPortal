using MediatR;
using EnterpriseDeveloperPortal.Domain.Entities;
using EnterpriseDeveloperPortal.SharedKernel.Results;

namespace EnterpriseDeveloperPortal.Application.Permissions.Commands.UpdatePermission;

/// <summary>
/// Command that updates an existing fine-grained access-control permission entry.
/// Returns a failed <see cref="Result"/> with a 404-style error if the permission does not exist.
/// </summary>
/// <param name="Id">The primary key of the permission to update.</param>
/// <param name="ProjectId">Optional project scope. Pass <see langword="null"/> for system-wide permissions.</param>
/// <param name="ResourceId">Optional FK to a discovered Resource.</param>
/// <param name="ResourceType">The type of resource being protected (e.g. <c>"Table"</c>).</param>
/// <param name="ResourceIdentifier">The specific resource instance (e.g. database or table name).</param>
/// <param name="Action">The permitted action (e.g. <c>"SELECT"</c>, <c>"UPDATE"</c>).</param>
/// <param name="Effect">Allow or Deny.</param>
/// <param name="Priority">Conflict-resolution priority. Higher wins.</param>
/// <param name="Description">An optional human-readable description.</param>
public record UpdatePermissionCommand(
    Guid Id,
    Guid? ProjectId,
    string ResourceType,
    string ResourceIdentifier,
    string Action,
    string? Description,
    Guid? ResourceId = null,
    PermissionEffect Effect = PermissionEffect.Allow,
    int Priority = 0,
    Guid? SubjectUserId = null) : IRequest<Result>;
