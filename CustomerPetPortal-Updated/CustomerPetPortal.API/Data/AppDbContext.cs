using CustomerPetPortal.API.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CustomerPetPortal.API.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<Quote> Quotes => Set<Quote>();
    public DbSet<QuoteCoverage> QuoteCoverages => Set<QuoteCoverage>();
    public DbSet<Policy> Policies => Set<Policy>();
    public DbSet<PolicyCoverage> PolicyCoverages => Set<PolicyCoverage>();
    public DbSet<PolicyRenewal> PolicyRenewals => Set<PolicyRenewal>();
    public DbSet<PolicyTransaction> PolicyTransactions => Set<PolicyTransaction>();
    public DbSet<Claim> Claims => Set<Claim>();
    public DbSet<ClaimItem> ClaimItems => Set<ClaimItem>();
    public DbSet<ClaimDecision> ClaimDecisions => Set<ClaimDecision>();
    public DbSet<ClaimDocument> ClaimDocuments => Set<ClaimDocument>();

    public DbSet<CustomerPolicyView> CustomerPolicies => Set<CustomerPolicyView>();
    public DbSet<CustomerClaimView> CustomerClaims => Set<CustomerClaimView>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.ToTable("Users");
            entity.HasKey(e => e.AppUserId);
            entity.Property(e => e.AppUserId).UseIdentityAlwaysColumn();
            entity.HasIndex(e => e.UserName).IsUnique();
        });

        modelBuilder.Entity<Customer>(entity =>
        {
            entity.ToTable("Customers");
            entity.HasKey(e => e.CustomerId);
            entity.Property(e => e.CustomerId).UseIdentityAlwaysColumn();
            entity.HasIndex(e => e.Email).IsUnique();
        });

        modelBuilder.Entity<Pet>(entity =>
        {
            entity.ToTable("Pets");
            entity.HasKey(e => e.PetId);
            entity.Property(e => e.PetId).UseIdentityAlwaysColumn();
            entity.Property(e => e.Weight).HasColumnType("numeric");
            entity.HasOne(e => e.Customer)
                .WithMany(c => c.Pets)
                .HasForeignKey(e => e.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Quote>(entity =>
        {
            entity.ToTable("Quotes");
            entity.HasKey(e => e.QuoteId);
            entity.Property(e => e.QuoteId).UseIdentityAlwaysColumn();
            entity.HasIndex(e => e.QuoteNumber).IsUnique();
            entity.Property(e => e.Status).HasConversion<int>();
            entity.Property(e => e.BasePremium).HasColumnType("numeric");
            entity.Property(e => e.AgeAdjustment).HasColumnType("numeric");
            entity.Property(e => e.WellnessAmount).HasColumnType("numeric");
            entity.Property(e => e.DiscountAmount).HasColumnType("numeric");
            entity.Property(e => e.FinalPremium).HasColumnType("numeric");
            entity.Property(e => e.AnnualPremium).HasColumnType("numeric");
            entity.Property(e => e.AnnualLimit).HasColumnType("numeric");
            entity.Property(e => e.Deductible).HasColumnType("numeric");
            entity.Property(e => e.ReimbursementPct).HasColumnType("numeric");
            entity.HasOne(e => e.Customer)
                .WithMany(c => c.Quotes)
                .HasForeignKey(e => e.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.Pet)
                .WithMany(p => p.Quotes)
                .HasForeignKey(e => e.PetId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<QuoteCoverage>(entity =>
        {
            entity.ToTable("QuoteCoverages");
            entity.HasKey(e => e.QuoteCoverageId);
            entity.Property(e => e.QuoteCoverageId).UseIdentityAlwaysColumn();
            entity.HasIndex(e => e.QuoteId).IsUnique();
            entity.Property(e => e.AnnualLimit).HasColumnType("numeric");
            entity.Property(e => e.Deductible).HasColumnType("numeric");
            entity.Property(e => e.ReimbursementPct).HasColumnType("numeric");
            entity.HasOne(e => e.Quote)
                .WithOne(q => q.Coverage)
                .HasForeignKey<QuoteCoverage>(e => e.QuoteId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Policy>(entity =>
        {
            entity.ToTable("Policies");
            entity.HasKey(e => e.PolicyId);
            entity.Property(e => e.PolicyId).UseIdentityAlwaysColumn();
            entity.Property(e => e.Premium).HasColumnType("numeric");
            entity.Property(e => e.AnnualLimit).HasColumnType("numeric");
            entity.Property(e => e.Deductible).HasColumnType("numeric");
            entity.Property(e => e.ReimbursementPercentage).HasColumnType("numeric");
            entity.HasOne(e => e.Quote)
                .WithOne(q => q.Policy)
                .HasForeignKey<Policy>(e => e.QuoteId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.Customer)
                .WithMany(c => c.Policies)
                .HasForeignKey(e => e.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.Pet)
                .WithMany(p => p.Policies)
                .HasForeignKey(e => e.PetId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PolicyCoverage>(entity =>
        {
            entity.ToTable("PolicyCoverages");
            entity.HasKey(e => e.PolicyCoverageId);
            entity.Property(e => e.PolicyCoverageId).UseIdentityAlwaysColumn();
            entity.Property(e => e.AnnualLimit).HasColumnType("numeric");
            entity.Property(e => e.Deductible).HasColumnType("numeric");
            entity.Property(e => e.ReimbursementPct).HasColumnType("numeric");
            entity.HasOne(e => e.Policy)
                .WithMany(p => p.Coverages)
                .HasForeignKey(e => e.PolicyId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PolicyRenewal>(entity =>
        {
            entity.ToTable("PolicyRenewals");
            entity.HasKey(e => e.RenewalId);
            entity.Property(e => e.RenewalId).UseIdentityAlwaysColumn();
            entity.Property(e => e.PreviousPremium).HasColumnType("numeric");
            entity.Property(e => e.NewPremium).HasColumnType("numeric");
            entity.HasOne(e => e.Policy)
                .WithMany(p => p.Renewals)
                .HasForeignKey(e => e.PolicyId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PolicyTransaction>(entity =>
        {
            entity.ToTable("PolicyTransactions");
            entity.HasKey(e => e.TransactionId);
            entity.Property(e => e.TransactionId).UseIdentityAlwaysColumn();
            entity.HasOne(e => e.Policy)
                .WithMany(p => p.Transactions)
                .HasForeignKey(e => e.PolicyId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Claim>(entity =>
        {
            entity.ToTable("Claims");
            entity.HasKey(e => e.ClaimId);
            entity.Property(e => e.ClaimId).UseIdentityAlwaysColumn();
            entity.HasIndex(e => e.ClaimNumber).IsUnique();
            entity.HasIndex(e => new { e.PolicyId, e.InvoiceNumber }).IsUnique();
            entity.Property(e => e.ClaimedAmount).HasColumnType("numeric");
            entity.Property(e => e.ApprovedAmount).HasColumnType("numeric");
            entity.HasOne(e => e.Policy)
                .WithMany(p => p.Claims)
                .HasForeignKey(e => e.PolicyId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ClaimItem>(entity =>
        {
            entity.ToTable("ClaimItems");
            entity.HasKey(e => e.ClaimItemId);
            entity.Property(e => e.ClaimItemId).UseIdentityAlwaysColumn();
            entity.Property(e => e.Amount).HasColumnType("numeric");
            entity.HasOne(e => e.Claim)
                .WithMany(c => c.Items)
                .HasForeignKey(e => e.ClaimId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ClaimDecision>(entity =>
        {
            entity.ToTable("ClaimDecisions");
            entity.HasKey(e => e.DecisionId);
            entity.Property(e => e.DecisionId).UseIdentityAlwaysColumn();
            entity.Property(e => e.ApprovedAmount).HasColumnType("numeric");
            entity.HasOne(e => e.Claim)
                .WithMany(c => c.Decisions)
                .HasForeignKey(e => e.ClaimId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ClaimDocument>(entity =>
        {
            entity.ToTable("ClaimDocuments");
            entity.HasKey(e => e.DocumentId);
            entity.Property(e => e.DocumentId).UseIdentityAlwaysColumn();
            entity.HasOne(e => e.Claim)
                .WithMany(c => c.Documents)
                .HasForeignKey(e => e.ClaimId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CustomerPolicyView>(entity =>
        {
            entity.ToTable("CustomerPolicies");
            entity.HasKey(e => e.PolicyId);
            entity.Property(e => e.PolicyId).UseIdentityAlwaysColumn();
            entity.Property(e => e.Premium).HasColumnType("numeric");
        });

        modelBuilder.Entity<CustomerClaimView>(entity =>
        {
            entity.ToTable("CustomerClaims");
            entity.HasKey(e => e.ClaimId);
            entity.Property(e => e.ClaimId).UseIdentityAlwaysColumn();
            entity.Property(e => e.ClaimedAmount).HasColumnType("numeric");
            entity.Property(e => e.ApprovedAmount).HasColumnType("numeric");
        });
    }
}
