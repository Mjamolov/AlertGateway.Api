using System.ComponentModel.DataAnnotations;

namespace AlertGateway.Api.v1.Data.Entities;

public class Project
{
    public int Id { get; set; }

    [Required] public string ProjectId { get; set; } = default!;
    [Required] public string Name { get; set; } = default!;
    [Required] public string ApiKey { get; set; } = default!;
    public bool Enabled { get; set; } = true;
}