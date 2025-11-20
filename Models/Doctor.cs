using System;
using System.ComponentModel.DataAnnotations;

namespace DocumentSignAPI.Models
{
    public class Doctor
    {
        public int Id { get; set; }

        [Required]
        public Guid Uuid { get; set; }

        [Required]
        public string Name { get; set; }

        [Required]
        public string Pin { get; set; }  // PIN instead of birthday

        [Required]
        public int PdfTypeId { get; set; }

        // Timestamps for tracking
        public DateTime? LogTimeDate { get; set; }         // When doctor logged in
        public DateTime? PdfSignedTimeDate { get; set; }   // When document was signed

        // Constructor to initialize GUID
        public Doctor()
        {
            Uuid = Guid.NewGuid();
        }
    }
}