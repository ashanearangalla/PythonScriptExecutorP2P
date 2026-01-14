using System;
using System.Collections.Generic;
using System.Linq;
using System.ServiceModel;
using System.Threading.Tasks;
using Newtonsoft.Json;
using RestSharp;

namespace DistributedServices
{
    [ServiceBehavior(
        ConcurrencyMode = ConcurrencyMode.Single,
        UseSynchronizationContext = false,
        InstanceContextMode = InstanceContextMode.Single
    )]
    public class JobService : IJobService
    {

        private readonly string _baseUrl = "http://localhost:5197";
        private static List<Client> _clients = new List<Client>();
        private static List<Job> _jobs = new List<Job>();
        private static readonly TimeSpan ClientTimeout = TimeSpan.FromSeconds(20);

        public JobService()
        {
            
            Task.Run(async () =>
            {
                while (true)
                {
                    try
                    {
                        CleanupDeadClients();
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[Cleanup Error] {ex.Message}");
                    }

                    await Task.Delay(5000); 
                }
            });
        }

        public void PingClient(int clientId)
        {
            
                var client = _clients.FirstOrDefault(c => c.ClientID == clientId);
                if (client != null)
                {
                    client.LastSeen = DateTime.UtcNow;
                    Console.WriteLine($"Ping received from Client {client.ClientID} at {client.LastSeen}");
                }
            
        }

        
        public void CleanupDeadClients()
        {

                DateTime now = DateTime.UtcNow;
                int beforeCount = _clients.Count;

                _clients = _clients
                    .Where(c => (now - c.LastSeen) < ClientTimeout)
                    .ToList();

                int removed = beforeCount - _clients.Count;
                if (removed > 0)
                {
                    Console.WriteLine($"Removed {removed} dead clients from memory.");
                }
            
        }


        public async Task<Job> GetAvailableJob()
        {
            
                var client = new RestClient(_baseUrl);
                var request = new RestRequest("/api/jobs", Method.Get);
                var response = await client.ExecuteAsync(request);

                if (response.IsSuccessful)
                {
                    var jobs = JsonConvert.DeserializeObject<List<Job>>(response.Content);
                    var job = jobs?.FirstOrDefault(j => !j.IsCompleted && j.RunningClientID == null);
                    return job;
                }
                return null;
            
        }

        public async Task<Client> RegisterClient(Client client)
        {
            
                var restClient = new RestClient("http://localhost:5197");
                var request = new RestRequest("/api/clients/register", Method.Post);
                request.RequestFormat = RestSharp.DataFormat.Json;
                request.AddJsonBody(client);
                RestResponse response = await restClient.ExecuteAsync(request);

                if (response.IsSuccessful)
                {
                    Console.WriteLine("Client registered successfully!");
                    Client registeredClient = JsonConvert.DeserializeObject<Client>(response.Content);
                    return registeredClient;
                }
                else
                {
                    Console.WriteLine($"Failed to register client: {response.StatusCode} - {response.Content}");
                    return null;
                }

        }

        public async Task<bool> DeleteClient(int clientId)
        {
            try
            {
                var restClient = new RestClient("http://localhost:5197");
                var request = new RestRequest("/api/clients/{clientID}", Method.Delete);
                request.AddUrlSegment("clientID", clientId);

                RestResponse response = await restClient.ExecuteAsync(request);

                    if (response.IsSuccessful)
                    {
                        Console.WriteLine("Client deleted successfully!");
                        return true;
                    }
                    else
                    {
                        Console.WriteLine($"Failed to delete client: {response.StatusCode} - {response.Content}");
                        return false;
                
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error deleting client: {ex.Message}");
                return false;
            }
            
                
            
        }

        public async Task<bool> ShareJob(Job job)
        {
            var client = new RestSharp.RestClient("http://localhost:5197");
            var request = new RestSharp.RestRequest("/api/jobs", RestSharp.Method.Post);
            request.AddJsonBody(job);

            var response = await client.ExecuteAsync(request);

                if (response.IsSuccessful)
                {
                    return true;
                }
                else
                {
                    return false;
                }
            
            
        }

        public async Task<bool> SubmitJobResult(Job job, int clientID)
        {
            if (job == null) return false;

            
                var client = new RestClient(_baseUrl);
                var request = new RestRequest($"/api/jobs/{job.JobID}/complete", Method.Put)
                {
                    RequestFormat = DataFormat.Json
                };

                request.AddJsonBody(new
                {
                    JobID = job.JobID,
                    FileName = job.FileName,
                    ResultBase64 = job.ResultBase64,
                    ResultHash = job.ResultHash,
                    PythonCodeHash = job.PythonCodeHash,
                    PythonCodeBase64 = job.PythonCodeBase64,
                    IsCompleted = true,
                    IsRunning = false
                });

                var response = await client.ExecuteAsync(request);

                if (response.IsSuccessful)
                {
                    Console.WriteLine($"Job {job.JobID} result successfully submitted to API.");
                    return true;
                }
                else
                {
                    Console.WriteLine($"Failed to submit result: {response.StatusCode} - {response.Content}");
                    return false;
                }
            
        }

        public async Task<Client> GetLeastBusyClient()
        {
            
                var client = new RestClient(_baseUrl);
                var request = new RestRequest("/api/clients", Method.Get);
                var response = await client.ExecuteAsync(request);

                if (response.IsSuccessful)
                {
                    var clients = JsonConvert.DeserializeObject<List<Client>>(response.Content);
                    return clients?.OrderBy(c => c.JobsOngoing).FirstOrDefault();
                }
                return null;
            
        }

        public async void AssignJobToClient(int jobId, int clientId)
        {

                var client = new RestClient(_baseUrl);
                var request = new RestRequest($"/api/jobs/{jobId}/assign/{clientId}", Method.Put);
                await client.ExecuteAsync(request);

        }

        public async void IncrementClientOngoingJobs(int clientId)
        {

                var client = new RestClient(_baseUrl);
                var request = new RestRequest($"/api/clients/{clientId}/increment-ongoing", Method.Post);
                await client.ExecuteAsync(request);
            
        }

        public async Task<bool> CompleteJobAndUpdateClient(Job job, int clientId)
        {
            
            bool result = await SubmitJobResult(job, clientId);

            if (result)
            {


                var client = new RestClient(_baseUrl);
                var decrementRequest = new RestRequest($"/api/clients/{clientId}/decrement-ongoing", Method.Post);
                await client.ExecuteAsync(decrementRequest);

                var incrementCompleted = new RestRequest($"/api/clients/{clientId}/increment-completed", Method.Post);
                await client.ExecuteAsync(incrementCompleted);
                
            }
            return result;

        }

        public async Task<Job> GetAvailableJobsOfClient(int clientId)
        {

                var client = new RestClient(_baseUrl);
                var request = new RestRequest($"/api/clients/jobs/{clientId}", Method.Get);
                var response = await client.ExecuteAsync(request);

                if (response.IsSuccessful)
                {
                    var job = JsonConvert.DeserializeObject<Job>(response.Content);
                    return job;
                }
                return null;
            
        }

        public async Task<List<Job>> GetJobsOfClient(int clientId)
        {

                var client = new RestClient(_baseUrl);
                var request = new RestRequest($"/api/jobs/client/{clientId}", Method.Get);
                var response = await client.ExecuteAsync(request);

                if (response.IsSuccessful)
                {
                    var jobs = JsonConvert.DeserializeObject<List<Job>>(response.Content);
                    return jobs ?? new List<Job>();
                }
                else
                {
                    Console.WriteLine($"Failed to get jobs: {response.StatusCode} - {response.Content}");
                    return new List<Job>();
                }
            
        }

        public async Task<List<Job>> GetCompletedJobsOfClient(int clientId)
        {
            var jobs = await GetJobsOfClient(clientId);
            return jobs.Where(j => j.IsCompleted).ToList();
        }
    }
}
