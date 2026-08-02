using EnterpriseDeveloperPortal.Application.Administration.Dtos;
using MediatR;

namespace EnterpriseDeveloperPortal.Application.Administration.Queries.GetAllSettings;

/// <summary>
/// Query that returns all non-deleted system configuration settings.
/// Both regular settings and feature flags (keys prefixed <c>"FeatureFlag:"</c>) are included;
/// callers are responsible for filtering by key prefix as required.
/// </summary>
public record GetAllSettingsQuery : IRequest<IReadOnlyList<SettingDto>>;
