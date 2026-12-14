using Microsoft.EntityFrameworkCore;
using Plandayim.Domain.BusinessApplications;
using Plandayim.Domain.Businesses;
using Plandayim.Domain.Categories;
using Plandayim.Domain.Locations;
using Plandayim.Domain.Users;

namespace Plandayim.Infrastructure.Persistence;

public class PlandayimDbContext : DbContext
{
    public PlandayimDbContext(DbContextOptions<PlandayimDbContext> options)
        : base(options)
    {
    }

    public DbSet<Business> Businesses => Set<Business>();
    public DbSet<BusinessImage> BusinessImages => Set<BusinessImage>();
    public DbSet<BusinessCategory> BusinessCategories => Set<BusinessCategory>();
    public DbSet<BusinessInteraction> BusinessInteractions
    => Set<BusinessInteraction>();
    public DbSet<BusinessApplication> BusinessApplications
    => Set<BusinessApplication>();
    public DbSet<BusinessServiceArea> BusinessServiceAreas => Set<BusinessServiceArea>();

    public DbSet<BusinessCampaign> BusinessCampaigns => Set<BusinessCampaign>();

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<City> Cities => Set<City>();

    public DbSet<District> Districts => Set<District>();

    public DbSet<User> Users => Set<User>();

    public DbSet<UserToken> UserTokens => Set<UserToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(PlandayimDbContext).Assembly);

        base.OnModelCreating(modelBuilder);
    }
}