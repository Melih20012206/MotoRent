using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MotoRent.Web.Models;

namespace MotoRent.Web.Data;

public class ApplicationDbContext : IdentityDbContext
{
    public const string DateOfBirthProperty = "DateOfBirth";

    public const string FirstNameProperty = "FirstName";

    public const string LastNameProperty = "LastName";

    public const string PublishingBlockedProperty = "IsPublishingBlocked";

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<RentalListing> RentalListings => Set<RentalListing>();

    public DbSet<RentalCategory> RentalCategories => Set<RentalCategory>();

    public DbSet<RentalRequest> RentalRequests => Set<RentalRequest>();

    public DbSet<FavoriteListing> FavoriteListings => Set<FavoriteListing>();

    public DbSet<RentalListingImage> RentalListingImages => Set<RentalListingImage>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<IdentityUser>()
            .Property<bool>(PublishingBlockedProperty)
            .HasDefaultValue(false);

        builder.Entity<IdentityUser>()
            .Property<DateOnly?>(DateOfBirthProperty)
            .HasColumnType("date")
            .IsConcurrencyToken();

        builder.Entity<IdentityUser>()
            .Property<string?>(FirstNameProperty)
            .HasMaxLength(60);

        builder.Entity<IdentityUser>()
            .Property<string?>(LastNameProperty)
            .HasMaxLength(60);

        builder.Entity<RentalCategory>(category =>
        {
            category.HasKey(item => item.Id);
            category.Property(item => item.Id).ValueGeneratedNever();
            category.Property(item => item.Name).IsRequired().HasMaxLength(60);

            category.HasData(
                new RentalCategory { Id = MotorcycleCategory.Sport, Name = "Пистов / Спортен" },
                new RentalCategory { Id = MotorcycleCategory.Naked, Name = "Нейкед" },
                new RentalCategory { Id = MotorcycleCategory.Touring, Name = "Турър" },
                new RentalCategory { Id = MotorcycleCategory.Adventure, Name = "Адвенчър" },
                new RentalCategory { Id = MotorcycleCategory.Enduro, Name = "Ендуро" },
                new RentalCategory { Id = MotorcycleCategory.Cruiser, Name = "Круизър / Чопър" },
                new RentalCategory { Id = MotorcycleCategory.Scooter, Name = "Скутер" },
                new RentalCategory { Id = MotorcycleCategory.Other, Name = "Друг" });
        });

        builder.Entity<RentalListing>(listing =>
        {
            listing.HasOne<RentalCategory>()
                .WithMany()
                .HasForeignKey(item => item.Category)
                .OnDelete(DeleteBehavior.Restrict);

            listing.Property(item => item.DailyPrice)
                .HasPrecision(10, 2);

            listing.HasOne(item => item.Owner)
                .WithMany()
                .HasForeignKey(item => item.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);

            listing.ToTable(table => table.HasCheckConstraint(
                "CK_RentalListings_DailyPrice",
                "[DailyPrice] BETWEEN 1 AND 10000"));
        });

        builder.Entity<RentalRequest>(request =>
        {
            request.HasOne(item => item.RentalListing)
                .WithMany()
                .HasForeignKey(item => item.RentalListingId)
                .OnDelete(DeleteBehavior.Restrict);

            request.HasOne(item => item.Renter)
                .WithMany()
                .HasForeignKey(item => item.RenterId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<FavoriteListing>(favorite =>
        {
            favorite.HasKey(item => new { item.UserId, item.RentalListingId });

            favorite.HasOne(item => item.User)
                .WithMany()
                .HasForeignKey(item => item.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            favorite.HasOne(item => item.RentalListing)
                .WithMany()
                .HasForeignKey(item => item.RentalListingId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<RentalListingImage>(image =>
        {
            image.HasOne(item => item.RentalListing)
                .WithMany()
                .HasForeignKey(item => item.RentalListingId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}