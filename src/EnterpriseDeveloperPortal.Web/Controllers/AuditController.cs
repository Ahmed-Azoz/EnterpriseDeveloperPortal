using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EnterpriseDeveloperPortal.Application.Auditing.Queries.GetAuditById;
using EnterpriseDeveloperPortal.Application.Auditing.Queries.GetAudits;
using EnterpriseDeveloperPortal.Application.Projects.Queries.GetAllProjects;
using EnterpriseDeveloperPortal.Domain.Entities;

namespace EnterpriseDeveloperPortal.Web.Controllers;

[Authorize]
public class AuditController : Controller
{
    private readonly IMediator _mediator;

    public AuditController(IMediator mediator)
    {
        _mediator = mediator;
    }

    public async Task<IActionResult> Index()
    {
        var projects = await _mediator.Send(new GetAllProjectsQuery());
        ViewBag.Projects = projects;
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> Query(DateTime? from, DateTime? to, Guid? userId, Guid? projectId)
    {
        var list = await _mediator.Send(new GetAuditsQuery(from, to, userId));
        if (projectId.HasValue)
            list = list.Where(a =>
                a.ResourceType == "Project" &&
                a.ResourceIdentifier == projectId.Value.ToString())
                .ToList().AsReadOnly();
        return Json(list);
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id)
    {
        var dto = await _mediator.Send(new GetAuditByIdQuery(id));
        if (dto is null) return NotFound();

        // Map DTO → domain entity so the existing _AuditDetails partial view keeps its @model.
        var record = new AuditRecord
        {
            Id                  = dto.Id,
            EventType           = Enum.TryParse<AuditEventType>(dto.EventType, out var et) ? et : AuditEventType.Administration,
            Timestamp           = dto.Timestamp,
            UserId              = dto.UserId,
            UserName            = dto.UserName,
            ResourceType        = dto.ResourceType,
            ResourceIdentifier  = dto.ResourceIdentifier,
            Action              = dto.Action,
            OldValuesJson       = dto.OldValuesJson,
            NewValuesJson       = dto.NewValuesJson,
            DeletedSnapshotJson = dto.DeletedSnapshotJson,
            ExecutionTimeMs     = dto.ExecutionTimeMs,
            Browser             = dto.Browser,
            IpAddress           = dto.IpAddress,
            CorrelationId       = dto.CorrelationId,
            Endpoint            = dto.Endpoint,
            ReplayData          = dto.ReplayData
        };

        return PartialView("_AuditDetails", record);
    }

    [HttpGet]
    public async Task<IActionResult> Replay(Guid id)
    {
        var dto = await _mediator.Send(new GetAuditByIdQuery(id));
        if (dto is null) return NotFound();
        return Json(new
        {
            canReplay = dto.EventType == "Select" || dto.EventType == "ApiCall",
            data      = dto.ReplayData
        });
    }
}
