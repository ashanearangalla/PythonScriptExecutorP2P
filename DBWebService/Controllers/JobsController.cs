using DBWebService.DAL;
using DBWebService.Dto;
using DBWebService.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DBWebService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class JobsController : ControllerBase
    {
        private readonly DBManager _context;

        public JobsController(DBManager context)
        {
            _context = context;
        }

        [HttpPost]
        public async Task<IActionResult> AddJob([FromBody] JobDto jobDto)
        {
            if (jobDto == null)
                return BadRequest("Invalid job data");

            var client = await _context.Clients
            .FirstOrDefaultAsync(c => c.ClientID == jobDto.ClientID);

            if (client == null)
                return NotFound($"Client with ID {jobDto.ClientID} not found");

            var job = new Job
            {
                JobID = jobDto.JobID,
                FileName = jobDto.FileName,
                IsCompleted = jobDto.IsCompleted,
                IsRunning = jobDto.IsRunning,
                ResultBase64 = string.Empty,
                ResultHash = string.Empty,
                PythonCodeBase64 = jobDto.PythonCodeBase64,
                PythonCodeHash = jobDto.PythonCodeHash,
                ClientID = jobDto.ClientID,
                Client = client,
                RunningClientID = null,
                RunningClient = null
            };

            _context.Jobs.Add(job);
            await _context.SaveChangesAsync();
            return Ok(job);
        }

        [HttpGet("file/{fileName}")]
        public async Task<ActionResult<Job>> GetJobByFileName(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                return BadRequest("Filename cannot be empty.");

            var job = await _context.Jobs
                .FirstOrDefaultAsync(j => j.FileName == fileName);

            if (job == null)
                return NotFound($"No job found with filename: {fileName}");

            return Ok(job);
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Job>>> GetJobs()
        {
            var jobs = await _context.Jobs.Include(j => j.Client).ToListAsync();
            return Ok(jobs);
        }

        [HttpGet("not-completed")]
        public async Task<ActionResult<IEnumerable<Job>>> GetJobsNotCompleted()
        {
            var jobs = await _context.Jobs.Where(j => j.IsCompleted == false).Include(j => j.Client).ToListAsync();
            return Ok(jobs);
        }

        [HttpGet("client/{clientID}")]
        public async Task<ActionResult<IEnumerable<Job>>> GetJobsByClient(int clientID)
        {
           
            var clientExists = await _context.Clients.AnyAsync(c => c.ClientID == clientID);
            if (!clientExists)
                return NotFound($"Client with ID {clientID} not found");

           
            var jobs = await _context.Jobs
                .Where(j => j.ClientID == clientID)
                .ToListAsync();

            return Ok(jobs);
        }

        [HttpDelete("{jobID}")]
        public async Task<IActionResult> DeleteJob(int jobID)
        {
            
            var job = await _context.Jobs.FindAsync(jobID);
            if (job == null)
            {
                return NotFound($"Job with ID {jobID} not found");
            }

           
            _context.Jobs.Remove(job);
            await _context.SaveChangesAsync();
            return NoContent(); 
        }

        [HttpPut("{id}/complete")]
        public async Task<IActionResult> CompleteJob(int id, [FromBody] JobDto jobDto)
        {
            var job = await _context.Jobs.FindAsync(id);
            if (job == null)
                return NotFound($"Job with ID {id} not found.");

            job.IsCompleted = true;
            job.IsRunning = false;
            job.FileName = jobDto.FileName;
            job.PythonCodeBase64 = jobDto.PythonCodeBase64;
            job.PythonCodeHash = jobDto.PythonCodeHash;
            job.ResultBase64 = jobDto.ResultBase64;
            job.ResultHash = jobDto.ResultHash;
            job.RunningClientID = jobDto.RunningClientID;             

            await _context.SaveChangesAsync();

            return Ok(job);
        }


        

        [HttpPut("{jobID}/assign/{clientID}")]
        public async Task<IActionResult> AssignJob(int jobID, int clientID)
        {
            var job = await _context.Jobs.FindAsync(jobID);
            if (job == null)
                return NotFound($"Job with ID {jobID} not found");

            if (job.IsRunning)
                return BadRequest("Job is already running");

            job.IsRunning = true;
            job.RunningClientID = clientID;

            var client = await _context.Clients.FindAsync(clientID);
            if (client == null)
                return NotFound($"Client with ID {clientID} not found");

            client.JobsOngoing++;

            await _context.SaveChangesAsync();
            return Ok(job);
        }
    }
}
