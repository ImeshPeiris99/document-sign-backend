using DocumentSignAPI.Data;
using DocumentSignAPI.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DocumentSignAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class LoginController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        // Constructor to inject DbContext
        public LoginController(ApplicationDbContext context)
        {
            _context = context;
        }

        // POST api/login
        [HttpPost]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            // Check if patient with this UUID and birthday exists
            var patient = await _context.Patients
                .FirstOrDefaultAsync(p => p.Uuid == request.Uuid && p.Birthday == request.Birthday);

            if (patient == null)
            {
                return BadRequest(new { message = "Invalid UUID or Birthday" });
            }

            // --- NEW: Update login time (server local time). Use UtcNow if you prefer UTC. ---
            patient.LogTimeDate = DateTime.Now;
            _context.Patients.Update(patient);
            await _context.SaveChangesAsync();

            // Return patient info if login successful (unchanged fields)
            return Ok(new
            {
                patient.Id,
                patient.Name,
                patient.PdfTypeId
            });
        }
    }

    // Model for login request
    public class LoginRequest
    {
        public Guid Uuid { get; set; }          // UUID from link
        public DateTime Birthday { get; set; }  // Birthday input by user
    }
}
