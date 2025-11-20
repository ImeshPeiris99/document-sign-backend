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
        // Returns the PDF for a given UUID (Patient OR Doctor)
        // ------------------------------------------
        [HttpGet("{uuid}")]
        public async Task<IActionResult> GetPdfByUuid(string uuid)
        {
            try
            {
                // 🆕 FIRST CHECK IF IT'S A DOCTOR
                var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.Uuid == Guid.Parse(uuid));
                if (doctor != null)
                {
                    Console.WriteLine($"🔍 Doctor found: {doctor.Name}");

                    // Doctor found - return doctor PDF
                    var pdfDocument = await _context.PdfDocuments.FirstOrDefaultAsync(p => p.Id == doctor.PdfTypeId);
                    if (pdfDocument == null)
                        return NotFound(new { message = "PDF not found for this doctor" });

                    var filePath = pdfDocument.PdfFilePath;

                    if (!System.IO.File.Exists(filePath))
                        return NotFound(new { message = "PDF file not found on server" });

                    // ✅ Convert PDF file → Base64
                    var fileBytes = await System.IO.File.ReadAllBytesAsync(filePath);
                    var base64String = Convert.ToBase64String(fileBytes);

                    return Ok(new
                    {
                        pdfName = pdfDocument.PdfName,
                        pdfBase64 = base64String,
                        userType = "doctor" // 🆕 So frontend knows it's a doctor
                    });
                }

                // 🆕 IF NOT DOCTOR, CHECK IF IT'S A PATIENT (existing logic)
                var patient = await _context.Patients.FirstOrDefaultAsync(p => p.Uuid == Guid.Parse(uuid));
                if (patient == null)
                    return NotFound(new { message = "User not found" });

                Console.WriteLine($"🔍 Patient found: {patient.Name}");

                var pdfDocumentPatient = await _context.PdfDocuments.FirstOrDefaultAsync(p => p.Id == patient.PdfTypeId);
                if (pdfDocumentPatient == null)
                    return NotFound(new { message = "PDF not found for this patient" });

                var filePathPatient = pdfDocumentPatient.PdfFilePath;

                if (!System.IO.File.Exists(filePathPatient))
                    return NotFound(new { message = "PDF file not found on server" });

                // ✅ Convert PDF file → Base64
                var fileBytesPatient = await System.IO.File.ReadAllBytesAsync(filePathPatient);
                var base64StringPatient = Convert.ToBase64String(fileBytesPatient);

                return Ok(new
                {
                    pdfName = pdfDocumentPatient.PdfName,
                    pdfBase64 = base64StringPatient,
                    userType = "patient" // 🆕 So frontend knows it's a patient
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
            if (!Guid.TryParse(uuid, out var userGuid))
                return BadRequest(new { message = "Invalid UUID format." });

            // 🆕 FIRST CHECK IF IT'S A DOCTOR
            var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.Uuid == userGuid);
            if (doctor != null)
            {
                Console.WriteLine($"💾 Saving signed PDF for doctor: {doctor.Name}");

                // Get the PdfDocuments entry for doctor
                var pdfDoc = await _context.PdfDocuments.FirstOrDefaultAsync(pd => pd.Id == doctor.PdfTypeId);
                if (pdfDoc == null)
                    return NotFound(new { message = "PDF metadata not found for this doctor." });

                return await SaveSignedPdf(request, pdfDoc, doctor, "doctor");
            }

            // 🆕 IF NOT DOCTOR, CHECK IF IT'S A PATIENT
            var patient = await _context.Patients.FirstOrDefaultAsync(p => p.Uuid == userGuid);
            if (patient == null)
                return NotFound(new { message = "User not found." });

            Console.WriteLine($"💾 Saving signed PDF for patient: {patient.Name}");

            // Get the PdfDocuments entry for patient
            var pdfDocPatient = await _context.PdfDocuments.FirstOrDefaultAsync(pd => pd.Id == patient.PdfTypeId);
            if (pdfDocPatient == null)
                return NotFound(new { message = "PDF metadata not found for this patient." });

            return await SaveSignedPdf(request, pdfDocPatient, patient, "patient");
        }

        // 🆕 EXTRACTED METHOD TO HANDLE BOTH DOCTORS AND PATIENTS
        private async Task<IActionResult> SaveSignedPdf(UploadSignedPdfRequest request, PdfDocument pdfDoc, object user, string userType)
        {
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

                // Build safe filename
                string MakeSafe(string s)
                {
                    if (string.IsNullOrWhiteSpace(s)) return string.Empty;
                    foreach (var c in Path.GetInvalidFileNameChars())
                        s = s.Replace(c, '_');
                    return s.Trim();
                }

                string userName = "";
                int userId = 0;

                // 🆕 GET USER INFO BASED ON TYPE
                if (userType == "doctor" && user is Doctor doctor)
                {
                    userName = doctor.Name;
                    userId = doctor.Id;
                }
                else if (userType == "patient" && user is Patient patient)
                {
                    userName = patient.Name;
                    userId = patient.Id;
                }

                var userNameSafe = MakeSafe(userName ?? $"{userType}_{userId}");
                var pdfNameSafe = MakeSafe(pdfDoc.PdfName ?? $"pdf_{pdfDoc.Id}");
                var finalFileName = $"{userNameSafe} {pdfNameSafe}.pdf";

                // Prevent accidental overwrite: if file exists, append timestamp
                var fullPath = Path.Combine(targetFolder, finalFileName);
                if (System.IO.File.Exists(fullPath))
                {
                    var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                    fullPath = Path.Combine(targetFolder, $"{userNameSafe} {pdfNameSafe}_{stamp}.pdf");
                }

                // Write file
                await System.IO.File.WriteAllBytesAsync(fullPath, pdfBytes);

                // 🆕 UPDATE CORRECT USER TYPE IN DATABASE
                if (userType == "doctor" && user is Doctor doctorToUpdate)
                {
                    doctorToUpdate.PdfSignedTimeDate = DateTime.Now;
                    _context.Doctors.Update(doctorToUpdate);
                }
                else if (userType == "patient" && user is Patient patientToUpdate)
                {
                    patientToUpdate.PdfSignedTimeDate = DateTime.Now;
                    _context.Patients.Update(patientToUpdate);
                }

                await _context.SaveChangesAsync();

                return Ok(new
                {
                    message = "Signed PDF saved successfully!",
                    savedPath = fullPath,
                    fileName = finalFileName,
                    userName = userName,
                    pdfType = pdfDoc.PdfName,
                    signedTime = DateTime.Now,
                    userType = userType, // 🆕 Return user type for debugging
                    usedSignedPath = targetFolder
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Server error saving signed PDF.", detail = ex.Message });
            }
        }

        // DTO used by this endpoint
        public class UploadSignedPdfRequest
        {
            // full base64 string (may include "data:application/pdf;base64,..." prefix)
            public string Base64Pdf { get; set; }
        }
    }
}