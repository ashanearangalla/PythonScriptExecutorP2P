using System.Text.Json.Serialization;

namespace DBWebService.Models
{
    public class Job
    {
       
        public int JobID { get; set; }
        public string FileName { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public bool IsCompleted { get; set; }
        public bool IsRunning { get; set; }
        public string PythonCodeBase64 { get; set; }
        public string PythonCodeHash { get; set; }
        public string? ResultBase64 { get; set; }
        public string? ResultHash { get; set; }
        public int ClientID { get; set; }
        public int? RunningClientID { get; set; }

 
        [JsonIgnore] public Client Client { get; set; }
        [JsonIgnore] public Client? RunningClient { get; set; }

    }
}
