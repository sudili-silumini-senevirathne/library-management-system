using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using LibraryManagementEF.Models;

namespace LibraryManagementEF.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {

        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {

        }



        public DbSet<Title> Titles { get; set; } = null!;

        public DbSet<Book> Books { get; set; } = null!;

        public DbSet<Shelf> Shelves { get; set; } = null!;

        public DbSet<Member> Members { get; set; } = null!;

        public DbSet<BorrowRecord> BorrowRecords { get; set; } = null!;




        protected override void OnModelCreating(
            ModelBuilder builder)
        {

            base.OnModelCreating(builder);




            // =====================================
            // Title -> Books
            // One Title has many physical copies
            // =====================================

            builder.Entity<Book>()

                .HasOne(b => b.Title)

                .WithMany(t => t.Books)

                .HasForeignKey(b => b.TitleId)

                .OnDelete(DeleteBehavior.Cascade);


            builder.Entity<Book>()
                .HasOne(b => b.Shelf)
                .WithMany(s => s.Books)
                .HasForeignKey(b => b.ShelfId)
                .OnDelete(DeleteBehavior.Restrict);




            // =====================================
            // Book -> BorrowRecords
            // One Book Copy has many borrow records
            // =====================================

            builder.Entity<BorrowRecord>()

                .HasOne(br => br.Book)

                .WithMany(b => b.BorrowRecords)

                .HasForeignKey(br => br.BookId)

                .OnDelete(DeleteBehavior.Restrict);








            // =====================================
            // Member -> BorrowRecords
            // Member is optional
            // =====================================

            builder.Entity<BorrowRecord>()

                .HasOne(br => br.Member)

                .WithMany(m => m.BorrowRecords)

                .HasForeignKey(br => br.MemberId)

                .IsRequired(false)

                .OnDelete(DeleteBehavior.Restrict);








            // =====================================
            // Unique ISBN
            // =====================================

            builder.Entity<Title>()

                .HasIndex(t => t.ISBN)

                .IsUnique();

        }

    }
}