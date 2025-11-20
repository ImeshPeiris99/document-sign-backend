using Microsoft.EntityFrameworkCore;
using DocumentSignAPI.Models;

namespace DocumentSignAPI.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }

        // 🆕 ADD DOCTORS DBSet
        public DbSet<Patient> Patients { get; set; }
        public DbSet<Doctor> Doctors { get; set; }  // 🆕 NEW LINE
        public DbSet<PdfDocument> PdfDocuments { get; set; }
    }
}