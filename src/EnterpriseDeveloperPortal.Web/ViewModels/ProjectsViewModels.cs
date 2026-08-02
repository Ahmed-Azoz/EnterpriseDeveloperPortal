using System.ComponentModel.DataAnnotations;

namespace EnterpriseDeveloperPortal.Web.ViewModels;

public class ProjectEditViewModel
{
    public Guid Id { get; set; }

    [Required]
    [StringLength(200)]
    public string Name { get; set; } = null!;

    [StringLength(2000)]
    public string? Description { get; set; }

    public Guid CategoryId { get; set; }

    public List<CategoryOption> Categories { get; set; } = new();
}

public class CategoryOption
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;
}

public class CategoryCreateViewModel
{
    [Required]
    [StringLength(200)]
    public string Name { get; set; } = null!;

    [StringLength(1000)]
    public string? Description { get; set; }
}

public class ProjectDetailsViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public List<IntegrationViewModel> Integrations { get; set; } = new();
}

public class IntegrationViewModel
{
    public Guid Id { get; set; }
    public string IntegrationType { get; set; } = null!;
    public string? ConfigurationJson { get; set; }
}
