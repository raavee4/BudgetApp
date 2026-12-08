using BudgetApp.Models;

using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BudgetApp.Data;

/// <summary>
/// Entity Framework database context for the BudgetApp domain.
/// </summary>
public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AppDbContext"/> class.
    /// </summary>
    /// <param name="options">Database context options.</param>
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    { }

    /// <summary>
    /// Gets the user profile entities.
    /// </summary>
    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();

    /// <summary>
    /// Gets the refresh token entities.
    /// </summary>
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    /// <summary>
    /// Gets the statement entities.
    /// </summary>
    public DbSet<Statement> Statements => Set<Statement>();

    /// <summary>
    /// Gets the financial transaction entities.
    /// </summary>
    public DbSet<FinancialTransaction> FinancialTransactions => Set<FinancialTransaction>();

    /// <summary>
    /// Gets the category entities.
    /// </summary>
    public DbSet<Category> Categories => Set<Category>();

    /// <summary>
    /// Gets the recurring expense entities.
    /// </summary>
    public DbSet<RecurringExpense> RecurringExpenses => Set<RecurringExpense>();

    /// <summary>
    /// Gets the saving goal entities.
    /// </summary>
    public DbSet<SavingGoal> SavingGoals => Set<SavingGoal>();

    /// <summary>
    /// Gets the budget alert entities.
    /// </summary>
    public DbSet<BudgetAlerts> BudgetAlerts => Set<BudgetAlerts>();

    /// <summary>
    /// Configures entity relationships and constraints.
    /// </summary>
    /// <param name="builder">The model builder instance.</param>
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<UserProfile>(entity =>
        {
            entity.Property(x => x.UserId)
                .IsRequired();
            entity.HasOne(up => up.User)
                .WithOne()
                .HasForeignKey<UserProfile>(up => up.UserId);

            entity.HasIndex(up => up.UserId)
                .IsUnique();
        });
        builder.Entity<Statement>()
            .HasOne(s => s.User)
            .WithMany()
            .HasForeignKey(s => s.UserId);

        builder.Entity<FinancialTransaction>()
            .HasOne(t => t.User)
            .WithMany()
            .HasForeignKey(t => t.UserId);

        builder.Entity<FinancialTransaction>()
            .HasOne(t => t.Statement)
            .WithMany(s => s.FinancialTransactions)
            .HasForeignKey(t => t.StatementId);

        builder.Entity<FinancialTransaction>()
            .HasOne(t => t.Category)
            .WithMany()
            .HasForeignKey(t => t.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<SavingGoal>()
            .HasOne(sg => sg.User)
            .WithMany()
            .HasForeignKey(sg => sg.UserId);

        builder.Entity<RecurringExpense>()
            .HasOne(re => re.ApplicationUser)
            .WithMany()
            .HasForeignKey(re => re.UserId);

        builder.Entity<RecurringExpense>()
            .HasOne(re => re.Category)
            .WithMany()
            .HasForeignKey(re => re.CategoryId);

        builder.Entity<BudgetAlerts>()
            .HasOne(ba => ba.ApplicationUser)
            .WithMany()
            .HasForeignKey(ba => ba.UserId);
    }
}
