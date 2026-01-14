using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using DBWebService.DAL;
using DBWebService.Models;

namespace DBWebService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ClientsController : ControllerBase
    {
        private readonly DBManager _context;

        public ClientsController(DBManager context)
        {
            _context = context;
        }

        [HttpPost("register")]
        public async Task<IActionResult> RegisterClient([FromBody] Client client)
        {
            if (client == null)
            {
                return BadRequest("Client data is required");
            }
            var existing = await _context.Clients.FirstOrDefaultAsync(c => c.IP == client.IP && c.Port == client.Port);
            if (existing != null)
            {
                existing.LastSeen = DateTime.UtcNow;
                _context.Clients.Update(existing);
            }
            else
            {
                client.LastSeen = DateTime.UtcNow;
                _context.Clients.Add(client);
            }

            await _context.SaveChangesAsync();
            return Ok(client);
        }

        

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteClient(int? id)
        {
            if (id == null)
            {
                return BadRequest("Client ID is required");
            }

            // Find the client by ID
            var client = await _context.Clients.FirstOrDefaultAsync(c => c.ClientID == id.Value);
            if (client == null)
            {
                return NotFound($"Client with ID {id} not found");
            }

            try
            {
                
                _context.Clients.Remove(client);
                await _context.SaveChangesAsync();

                return NoContent();
            }
            catch (Exception ex)
            {
                
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        public async Task<ActionResult<IEnumerable<Client>>> GetAllClients()
        {
            var clients = await _context.Clients.OrderByDescending(c => c.LastSeen).ToListAsync();
            return Ok(clients);
        }

        [HttpPost("update-jobs")]
        public async Task<IActionResult> UpdateJobCount([FromBody] Client client)
        {
            var existing = await _context.Clients.FirstOrDefaultAsync(c => c.IP == client.IP && c.Port == client.Port);
            if (existing == null)
                return NotFound("Client not found");

            existing.JobsCompleted++;
            existing.LastSeen = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return Ok(existing);
        }

        [HttpGet("least-busy")]
        public async Task<ActionResult<Client>> GetLeastBusyClient()
        {
            
            var client = await _context.Clients
                .OrderBy(c => c.JobsOngoing)
                .FirstOrDefaultAsync();

            if (client == null)
                return NotFound("No clients found");

            return Ok(client);
        }

        [HttpGet("jobs/{clientID}")]
        public async Task<ActionResult<Job>> GetAvailableJobByClient(int clientID)
        {
            var clientExists = await _context.Clients.AnyAsync(c => c.ClientID == clientID);
            if (!clientExists)
                return NotFound($"Client with ID {clientID} not found");

            var job = await _context.Jobs
                .Where(j => j.ClientID == clientID && !j.IsCompleted && !j.IsRunning)
                .OrderBy(j => j.CreatedAt)
                .FirstOrDefaultAsync();

            if (job == null)
                return NotFound("No available job found for this client.");

            return Ok(job);
        }


        [HttpPost("{clientID}/increment-ongoing")]
        public async Task<IActionResult> IncrementOngoingJobs(int clientID)
        {
            var client = await _context.Clients.FindAsync(clientID);
            if (client == null)
                return NotFound($"Client with ID {clientID} not found");

            client.JobsOngoing++;
            await _context.SaveChangesAsync();

            return Ok(client);
        }

        [HttpPost("{clientID}/decrement-ongoing")]
        public async Task<IActionResult> DecrementOngoing(int clientID)
        {
            var client = await _context.Clients.FindAsync(clientID);
            if (client == null) return NotFound();
            client.JobsOngoing = Math.Max(0, client.JobsOngoing - 1);
            await _context.SaveChangesAsync();
            return Ok(client);
        }

        [HttpPost("{clientID}/increment-completed")]
        public async Task<IActionResult> IncrementCompleted(int clientID)
        {
            var client = await _context.Clients.FindAsync(clientID);
            if (client == null) return NotFound();
            client.JobsCompleted++;
            await _context.SaveChangesAsync();
            return Ok(client);
        }
    }
}
