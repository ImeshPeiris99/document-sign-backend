using DocumentSignAPI.Data;
using DocumentSignAPI.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DocumentSignAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DoctorLoginController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        // Constructor to inject DbContext
        public DoctorLoginController(ApplicationDbContext context)
        {
            _context = context;
        }

        // POST api/doctorlogin
        [HttpPost]
        public async Task<IActionResult> DoctorLogin([FromBody] DoctorLoginRequest request)
        {
            // Check if doctor with this UUID and PIN exists
            var doctor = await _context.Doctors
                .FirstOrDefaultAsync(d => d.Uuid == request.Uuid && d.Pin == request.Pin);

            if (doctor == null)
            {
                return BadRequest(new { message = "Invalid pin" });
            }

            // Update login time (server local time)
            doctor.LogTimeDate = DateTime.Now;
            _context.Doctors.Update(doctor);
            await _context.SaveChangesAsync();

            // Return doctor info if login successful
            return Ok(new
            {
                doctor.Id,
                doctor.Name,
                doctor.PdfTypeId
            });
        }
    }

    // Model for doctor login request
    public class DoctorLoginRequest
    {
        public Guid Uuid { get; set; }     // UUID from link
        public string Pin { get; set; }    // PIN input by doctor
    }
}