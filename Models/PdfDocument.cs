using System.ComponentModel.DataAnnotations;

namespace DocumentSignAPI.Models
{
    public class PdfDocument
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string PdfName { get; set; }

        [Required]
        public string PdfFilePath { get; set; }

        // 🆕 New column for storing the signed PDF file path
        public string? SignedPdfFilePath { get; set; }
    }
}
