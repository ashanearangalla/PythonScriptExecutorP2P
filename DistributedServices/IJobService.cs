using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.ServiceModel;
using System.Runtime.Serialization;


namespace DistributedServices
{
    [ServiceContract]
    public interface IJobService
    {
        [OperationContract]
        Task<Job> GetAvailableJob();

        [OperationContract]
        Task<Job> GetAvailableJobsOfClient(int clientId);

        [OperationContract]
        Task<bool> SubmitJobResult(Job job, int ClientID);

        [OperationContract]
        void CleanupDeadClients();

        [OperationContract]
        void PingClient(int clientId);

        [OperationContract]
        Task<Client> GetLeastBusyClient();

        [OperationContract]
        void AssignJobToClient(int jobId, int clientId);

        [OperationContract]
        void IncrementClientOngoingJobs(int clientId);

        [OperationContract]
        Task<bool> CompleteJobAndUpdateClient(Job job, int clientId);

        [OperationContract]
        Task<List<Job>> GetJobsOfClient(int clientId);

        [OperationContract]
        Task<List<Job>> GetCompletedJobsOfClient(int clientId);

        [OperationContract]
        Task<Client> RegisterClient(Client client);

        [OperationContract]
        Task<bool> DeleteClient(int clientId);

        [OperationContract]
        Task<bool> ShareJob(Job job);
    }

    [DataContract]
    public class Job
    {
        [DataMember] public int JobID { get; set; }
        [DataMember] public string FileName { get; set; }
        [DataMember] public string PythonCodeBase64 { get; set; }
        [DataMember] public string PythonCodeHash { get; set; }
        [DataMember] public bool IsCompleted { get; set; }
        [DataMember] public bool IsRunning { get; set; }
        [DataMember] public string ResultBase64 { get; set; }
        [DataMember] public string ResultHash { get; set; }
        [DataMember] public int ClientID { get; set; }
        [DataMember] public int? RunningClientID { get; set; }
    }

    [DataContract]
    public class Client
    {
        [DataMember] public int ClientID { get; set; }
        [DataMember] public string IP { get; set; }
        [DataMember] public DateTime LastSeen { get; set; }
        [DataMember] public int Port { get; set; }
        [DataMember] public int JobsOngoing { get; set; }
        [DataMember] public int JobsCompleted { get; set; }
    }
}
