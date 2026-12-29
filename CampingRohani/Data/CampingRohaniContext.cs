using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using CampingRohani.Model;

namespace CampingRohani.Data
{
    // IdentityDbContext adds the ASP.NET Core Identity tables (AspNetUsers, AspNetRoles, ...)
    // for staff accounts to the same database.
    public class CampingRohaniContext : IdentityDbContext<AppUser>
    {
        public DbSet<Camp> Camps { get; set; }
        public DbSet<ContactPerson> ContactPersons { get; set; }
        public DbSet<Participant> Participants { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<Region> Regions { get; set; }
        public DbSet<Registration> Registrations { get; set; }
        public DbSet<RegistrationContactPerson> RegistrationContactPersons { get; set; }
        public DbSet<RegistrationCounter> RegistrationCounters { get; set; }
        public DbSet<PaymentCounter> PaymentCounters { get; set; }
        public DbSet<ParticipantCounter> ParticipantCounters { get; set; }
        public DbSet<TransportSection> TransportSections { get; set; }
        public DbSet<Venue> Venues { get; set; }
        public DbSet<AdminAuditLog> AdminAuditLogs { get; set; }

        public CampingRohaniContext(DbContextOptions<CampingRohaniContext> options)
            : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Camp>().ToTable("Camps");
            modelBuilder.Entity<ContactPerson>().ToTable("ContactPersons");
            modelBuilder.Entity<Participant>().ToTable("Participants");
            modelBuilder.Entity<Payment>().ToTable("Payments");
            modelBuilder.Entity<Region>().ToTable("Regions");
            modelBuilder.Entity<Registration>().ToTable("Registrations");
            modelBuilder.Entity<RegistrationContactPerson>().ToTable("RegistrationContactPersons");
            modelBuilder.Entity<RegistrationCounter>().ToTable("RegistrationCounters");
            modelBuilder.Entity<PaymentCounter>().ToTable("PaymentCounters");
            modelBuilder.Entity<ParticipantCounter>().ToTable("ParticipantCounters");
            modelBuilder.Entity<TransportSection>().ToTable("TransportSections");
            modelBuilder.Entity<Venue>().ToTable("Venues");
            modelBuilder.Entity<AdminAuditLog>().ToTable("AdminAuditLogs");

            // ===== VENUE =====
            modelBuilder.Entity<Venue>()
                .HasIndex(v => v.Code)
                .IsUnique();

            modelBuilder.Entity<Venue>()
                .HasMany(v => v.Camps)
                .WithOne(c => c.Venue)
                .HasForeignKey(c => c.VenueId)
                .OnDelete(DeleteBehavior.NoAction);

            // ===== STAFF ACCOUNTS =====
            modelBuilder.Entity<AppUser>()
                .HasOne(u => u.Venue)
                .WithMany()
                .HasForeignKey(u => u.VenueId)
                .OnDelete(DeleteBehavior.NoAction);

            // ===== AUDIT LOG =====
            modelBuilder.Entity<AdminAuditLog>()
                .Property(a => a.Amount)
                .HasPrecision(18, 2);
            modelBuilder.Entity<AdminAuditLog>()
                .HasIndex(a => new { a.EntityType, a.EntityId });
            modelBuilder.Entity<AdminAuditLog>()
                .HasIndex(a => a.CreatedTime);

            // Verification queue filters by status
            modelBuilder.Entity<Payment>()
                .HasIndex(p => p.Status);

            // Composite key: one payment sequence per camp per day
            modelBuilder.Entity<PaymentCounter>()
                .HasKey(pc => new { pc.CampId, pc.CounterDate });

            // ===== CAMP =====
            modelBuilder.Entity<Camp>()
                .HasIndex(c => c.CampCode)
                .IsUnique();

            // One-to-many: Camp -> Regions
            modelBuilder.Entity<Camp>()
                .HasMany(c => c.Regions)
                .WithOne(r => r.Camp)
                .HasForeignKey(r => r.CampId)
                .OnDelete(DeleteBehavior.NoAction);

            // One-to-many: Camp -> Registrations
            modelBuilder.Entity<Camp>()
                .HasMany(c => c.Registrations)
                .WithOne(r => r.Camp)
                .HasForeignKey(r => r.CampId)
                .OnDelete(DeleteBehavior.NoAction);

            // One-to-many: Camp -> TransportSections
            modelBuilder.Entity<Camp>()
                .HasMany(c => c.TransportSections)
                .WithOne(t => t.Camp)
                .HasForeignKey(t => t.CampId)
                .OnDelete(DeleteBehavior.NoAction);

            // ===== REGION =====
            modelBuilder.Entity<Region>()
                .Property(r => r.RegionId)
                .ValueGeneratedNever();

            // One-to-many: Region -> ContactPersons
            modelBuilder.Entity<Region>()
                .HasMany(r => r.ContactPersons)
                .WithOne(cp => cp.Region)
                .HasForeignKey(cp => cp.RegionId)
                .OnDelete(DeleteBehavior.NoAction);

            // ===== CONTACT PERSON =====
            // One-to-many: ContactPerson -> RegistrationContactPersons (junction)
            modelBuilder.Entity<ContactPerson>()
                .HasMany(cp => cp.AssignedRegistrations)
                .WithOne(rcp => rcp.ContactPerson)
                .HasForeignKey(rcp => rcp.ContactPersonId)
                .OnDelete(DeleteBehavior.Restrict);

            // One-to-many: ContactPerson -> Payments
            modelBuilder.Entity<ContactPerson>()
                .HasMany(cp => cp.Payments)
                .WithOne(p => p.ContactPerson)
                .HasForeignKey(p => p.ContactPersonId)
                .OnDelete(DeleteBehavior.NoAction);

            // ===== PARTICIPANT =====
            // Many-to-one: Participant -> Region
            modelBuilder.Entity<Participant>()
                .HasOne(p => p.Region)
                .WithMany()
                .HasForeignKey(p => p.RegionId)
                .OnDelete(DeleteBehavior.NoAction);

            // Many-to-one: Participant -> TransportSection
            modelBuilder.Entity<Participant>()
                .HasOne(p => p.TransportSection)
                .WithMany(t => t.Participants)
                .HasForeignKey(p => p.TransportSectionId)
                .OnDelete(DeleteBehavior.NoAction);

            // One-to-many: Participant -> Registrations
            modelBuilder.Entity<Participant>()
                .HasMany(p => p.Registrations)
                .WithOne(r => r.Participant)
                .HasForeignKey(r => r.ParticipantId)
                .OnDelete(DeleteBehavior.NoAction);

            // ===== REGISTRATION =====
            // One registration per participant per camp (BR-11)
            modelBuilder.Entity<Registration>()
                .HasIndex(r => new { r.ParticipantId, r.CampId })
                .IsUnique();

            // One-to-many: Registration -> Payments
            modelBuilder.Entity<Registration>()
                .HasMany(r => r.Payments)
                .WithOne(p => p.Registration)
                .HasForeignKey(p => p.RegistrationId)
                .OnDelete(DeleteBehavior.NoAction);

            // One-to-many: Registration -> RegistrationContactPersons (junction)
            modelBuilder.Entity<Registration>()
                .HasMany(r => r.ContactPersonAssignments)
                .WithOne(rcp => rcp.Registration)
                .HasForeignKey(rcp => rcp.RegistrationId)
                .OnDelete(DeleteBehavior.Cascade);

            // ===== PAYMENT =====
            modelBuilder.Entity<Payment>()
                .Property(p => p.Amount)
                .HasPrecision(18, 2);

            // ===== TRANSPORT SECTION =====
            modelBuilder.Entity<TransportSection>()
                .Property(t => t.Cost).HasPrecision(18, 2);
            modelBuilder.Entity<TransportSection>()
                .Property(t => t.MarkupPercent).HasPrecision(18, 2);
            modelBuilder.Entity<TransportSection>()
                .Property(t => t.Price).HasPrecision(18, 2);

            // ===== REGISTRATION_CONTACT_PERSON (Junction Table) =====
            modelBuilder.Entity<RegistrationContactPerson>()
                .HasIndex(rcp => new { rcp.RegistrationId, rcp.ContactPersonId })
                .IsUnique();

            base.OnModelCreating(modelBuilder);
        }
    }
}
