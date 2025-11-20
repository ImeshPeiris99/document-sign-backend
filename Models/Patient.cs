using System;

namespace DocumentSignAPI.Models
{
    // Models/Patient.cs
    public class Patient
    {
        public int Id { get; set; }
        public Guid Uuid { get; set; }
        public string Name { get; set; }
        public DateTime Birthday { get; set; }
        public int PdfTypeId { get; set; }

        // --- NEW: login time and signed time ---
        public DateTime? LogTimeDate { get; set; }         // updated on every login
        public DateTime? PdfSignedTimeDate { get; set; }   // set when signature submitted
    }

}
