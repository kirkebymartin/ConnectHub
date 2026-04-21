using Microsoft.AspNetCore.Identity;

namespace ConnectHub.Database.Entities;

public class AppUser : IdentityUser<Guid>
{
    public string? DisplayName { get; set; }
    public Guid? MunicipalityId { get; set; }
    public Municipality? Municipality { get; set; }
}

public class AppRole : IdentityRole<Guid>
{
    public AppRole() { }
    public AppRole(string name) : base(name) { }
}
