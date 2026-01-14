using System.Text.Json.Serialization;

namespace DBWebService.Models
{
    public class Client
    {
        
        public int ClientID { get; set; }    
        public string IP { get; set; }          
        public int Port { get; set; }          
        public DateTime LastSeen { get; set; } 
        public int JobsCompleted { get; set; }
        public int JobsOngoing { get; set; }
        [JsonIgnore]
        public ICollection<Job> Jobs { get; set; } = new List<Job>();

    }
}
