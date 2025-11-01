using AlertGateway.Api.v1.Data;
using AlertGateway.Api.v1.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace AlertGateway.Api.v1.Endpoints;

/// <summary>
/// Endpoints for project management
/// </summary>
public static class ProjectEndpoints
{
    /// <summary>
    /// Maps project-related endpoints to the route builder
    /// </summary>
    public static IEndpointRouteBuilder MapProjectEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/projects", CreateProjectAsync)
            .Produces<ProjectDto>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status400BadRequest)
            .WithTags("Projects");

        app.MapGet("/projects", GetProjectsAsync)
            .Produces<IEnumerable<ProjectDto>>(StatusCodes.Status200OK)
            .WithTags("Projects");

        return app;
    }

    private static async Task<IResult> CreateProjectAsync(
        AlertsDb db,
        Project input,
        CancellationToken ct)
    {
        db.Projects.Add(input);
        await db.SaveChangesAsync(ct);

        var dto = new ProjectDto(input.Id, input.ProjectId, input.Name, input.Enabled);
        return Results.Created($"/projects/{input.Id}", dto);
    }

    private static async Task<IResult> GetProjectsAsync(
        AlertsDb db,
        CancellationToken ct)
    {
        var projects = await db.Projects
            .AsNoTracking()
            .Select(p => new ProjectDto(p.Id, p.ProjectId, p.Name, p.Enabled))
            .ToListAsync(ct);

        return Results.Ok(projects);
    }
}

internal sealed record ProjectDto(int Id, string ProjectId, string Name, bool Enabled);
