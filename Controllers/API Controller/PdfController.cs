// Controllers/PdfController.cs
using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Hosting;
using DocumentSignAPI.Data;
using DocumentSignAPI.Dtos;
using DocumentSignAPI.Models; 

namespace DocumentSignAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PdfController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _config;
        private readonly IWebHostEnvironment _env;

        public PdfController(ApplicationDbContext context, IConfiguration config, IWebHostEnvironment env)
        {
            _context = context;
            _config = config;
            _env = env;
        }

        // ------------------------------------------
        // GET: api/Pdf/{uuid}
        // Returns the PDF for a given patient UUID
        // ------------------------------------------
        [HttpGet("{uuid}")]
        public async Task<IActionResult> GetPdfByUuid(string uuid)
        {
            try
            {
                var patient = await _context.Patients.FirstOrDefaultAsync(p => p.Uuid == Guid.Parse(uuid));
                if (patient == null)
                    return NotFound(new { message = "Patient not found" });

                var pdfDocument = await _context.PdfDocuments.FirstOrDefaultAsync(p => p.Id == patient.PdfTypeId);
                if (pdfDocument == null)
                    return NotFound(new { message = "PDF not found for this patient" });

                var filePath = pdfDocument.PdfFilePath;

                if (!System.IO.File.Exists(filePath))
                    return NotFound(new { message = "PDF file not found on server" });

                // ✅ Convert PDF file → Base64
                var fileBytes = await System.IO.File.ReadAllBytesAsync(filePath);
                var base64String = Convert.ToBase64String(fileBytes);

                return Ok(new
                {
                    pdfName = pdfDocument.PdfName,
                    pdfBase64 = base64String
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error reading PDF", error = ex.Message });
            }

        }



        // POST: api/Pdf/UploadSignedPdf/{uuid}
        [HttpPost("UploadSignedPdf/{uuid}")]
        public async Task<IActionResult> UploadSignedPdf(string uuid, [FromBody] UploadSignedPdfRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Base64Pdf))
                return BadRequest(new { message = "base64Pdf is required in request body." });

            // Validate UUID
            if (!Guid.TryParse(uuid, out var patientGuid))
                return BadRequest(new { message = "Invalid UUID format." });

            // Find patient
            var patient = await _context.Patients.FirstOrDefaultAsync(p => p.Uuid == patientGuid);
            if (patient == null)
                return NotFound(new { message = "Patient not found." });

            // Get the PdfDocuments entry referenced by patient's PdfTypeId
            var pdfDoc = await _context.PdfDocuments.FirstOrDefaultAsync(pd => pd.Id == patient.PdfTypeId);
            if (pdfDoc == null)
                return NotFound(new { message = "PDF metadata not found for this patient." });

            try
            {
                // 🎯 USE THE SIGNED PDF PATH FROM DATABASE
                string targetFolder = pdfDoc.SignedPdfFilePath;

                if (string.IsNullOrWhiteSpace(targetFolder))
                {
                    return BadRequest(new { message = "Signed PDF path not configured for this document type." });
                }

                // Ensure folder exists
                if (!Directory.Exists(targetFolder))
                {
                    Directory.CreateDirectory(targetFolder);
                    Console.WriteLine($"✅ Created directory: {targetFolder}");
                }

                // Clean base64 string (strip data URL prefix if present)
                string base64 = request.Base64Pdf;
                var base64Marker = "base64,";
                var idx = base64.IndexOf(base64Marker, StringComparison.OrdinalIgnoreCase);
                if (idx >= 0)
                    base64 = base64.Substring(idx + base64Marker.Length);

                byte[] pdfBytes;
                try
                {
                    pdfBytes = Convert.FromBase64String(base64);
                }
                catch (FormatException)
                {
                    return BadRequest(new { message = "Invalid base64 PDF data." });
                }

                // Build safe filename: "PatientName PdfName.pdf"
                string MakeSafe(string s)
                {
                    if (string.IsNullOrWhiteSpace(s)) return string.Empty;
                    foreach (var c in Path.GetInvalidFileNameChars())
                        s = s.Replace(c, '_');
                    return s.Trim();
                }

                var patientNameSafe = MakeSafe(patient.Name ?? $"patient_{patient.Id}");
                var pdfNameSafe = MakeSafe(pdfDoc.PdfName ?? $"pdf_{pdfDoc.Id}");
                var finalFileName = $"{patientNameSafe} {pdfNameSafe}.pdf";

                // Prevent accidental overwrite: if file exists, append timestamp
                var fullPath = Path.Combine(targetFolder, finalFileName);
                if (System.IO.File.Exists(fullPath))
                {
                    var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                    fullPath = Path.Combine(targetFolder, $"{patientNameSafe} {pdfNameSafe}_{stamp}.pdf");
                }

                // Write file
                await System.IO.File.WriteAllBytesAsync(fullPath, pdfBytes);

                // Update patient's PdfSignedTimeDate
                patient.PdfSignedTimeDate = DateTime.Now;
                _context.Patients.Update(patient);
                await _context.SaveChangesAsync();

                return Ok(new
                {
                    message = "Signed PDF saved successfully!",
                    savedPath = fullPath,
                    fileName = finalFileName,
                    patientName = patient.Name,
                    pdfType = pdfDoc.PdfName,
                    signedTime = patient.PdfSignedTimeDate,
                    usedSignedPath = targetFolder // For debugging
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Server error saving signed PDF.", detail = ex.Message });
            }
        }

        // DTO used by this endpoint - add this class in same file or in your Dtos folder
        public class UploadSignedPdfRequest
        {
            // full base64 string (may include "data:application/pdf;base64,..." prefix)
            public string Base64Pdf { get; set; }
        }

    }


}
