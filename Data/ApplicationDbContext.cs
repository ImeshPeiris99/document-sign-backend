// Data/ApplicationDbContext.cs
using Microsoft.EntityFrameworkCore;
using DocumentSignAPI.Models;

namespace DocumentSignAPI.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }

        public DbSet<Patient> Patients { get; set; }
        public DbSet<PdfDocument> PdfDocuments { get; set; }
    }
}
