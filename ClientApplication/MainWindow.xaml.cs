using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.ServiceModel;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using Newtonsoft.Json;
using RestSharp;
using System.IO;
using System.Buffers.Text;
using System.ServiceModel;
using System.Security.Cryptography;
using IronPython.Hosting;
using Microsoft.Scripting.Hosting;
using DistributedServices;
using Microsoft.Win32;


namespace ClientApplication
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public static IPAddress IP; 
        public static int port;
        public Client clientObj;
        public static int publiClientID;
        private static IJobService jobServer;
        private ServiceHost clientHost;
        CancellationTokenSource ctsJobs, ctsJobRes, ctsServer;
        public ObservableCollection<string> SharedFiles { get; set; }
        public ObservableCollection<string> ResultFiles { get; set; }
        public MainWindow()
        {
            InitializeComponent();

            
            InitAsync();

            

        }

        public async Task RefreshJobsFromServiceAsync(int clientID, int refreshInterval, CancellationToken token)
        {
            

            while (!token.IsCancellationRequested)
            {
                try
                {
                    
                    var client = new RestClient("http://localhost:5197");
                    var request = new RestRequest($"/api/jobs/client/{clientID}", Method.Get);
                    var response = await client.ExecuteAsync(request);

                    if (response.IsSuccessful)
                    {
                        var jobs = JsonConvert.DeserializeObject<List<Job>>(response.Content);
                        Application.Current.Dispatcher.Invoke(() =>
                        {
                            SharedFiles.Clear();
                            foreach (var job in jobs)
                                SharedFiles.Add(job.FileName);
                        });
                    }
                    else
                    {
                        Console.WriteLine($"Failed to get jobs: {response.StatusCode} - {response.Content}");
                        
                    }

                    

                    
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error refreshing jobs: {ex.Message}");
                }

                await Task.Delay(refreshInterval, token);
            }
        }

        public async Task RefreshResultsFromServiceAsync(int clientID, int refreshInterval, CancellationToken token)
        {
            

            while (!token.IsCancellationRequested)
            {
                try
                {
                    var completedJobs = await jobServer.GetCompletedJobsOfClient(clientID);

                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        ResultFiles.Clear();
                        foreach (var job in completedJobs)
                            ResultFiles.Add(job.FileName);
                    });
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error refreshing completed jobs: {ex.Message}");
                }

                await Task.Delay(refreshInterval, token);
            }
        }



        private async void InitAsync()
        {
            IP = GetIPAddress();
            IPAddressLabel.Content = IP;

            port = GetAvailablePort();
            PortLabel.Content = port;

            
            StartServerThread();

            var binding = new NetTcpBinding();
            string url = $"net.tcp://{IP}:{port}/JobService";
            var factory = new ChannelFactory<IJobService>(binding, url);
            var service = factory.CreateChannel();
            jobServer = service;

            clientObj = await RegisterclientAsync();
            if (clientObj == null)
                MessageBox.Show("Clientnot registered");
            else
                MessageBox.Show("Client registered");

            publiClientID = clientObj.ClientID;

            var heartbeatToken = new CancellationTokenSource();
            _ = Task.Run(() => StartHeartbeatAsync(heartbeatToken.Token));

            ctsJobs = new CancellationTokenSource();
            SharedFiles = new ObservableCollection<string>();
            SharedFilesList.ItemsSource = SharedFiles;


            int refreshInterval = 1000;
            Task refreshJobsTask = RefreshJobsFromServiceAsync(clientObj.ClientID, refreshInterval, ctsJobs.Token);
            


            ctsJobRes = new CancellationTokenSource();
            ResultFiles = new ObservableCollection<string>();
            ResultsFilesList.ItemsSource = ResultFiles;


            int refreshIntervalResults = 1000;
            Task refreshResultsTask = RefreshResultsFromServiceAsync(clientObj.ClientID, refreshIntervalResults, ctsJobRes.Token);


            ctsServer = new CancellationTokenSource();
            await Task.Delay(3000, ctsJobRes.Token);
            _ = Task.Run(() => NetworkingThreadAsync(ctsServer.Token));
        }


        private async Task StartHeartbeatAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    if (clientObj != null)
                    {
                        jobServer.PingClient(clientObj.ClientID);
                        Console.WriteLine($"Heartbeat sent for Client {clientObj.ClientID}");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Heartbeat error: {ex.Message}");
                }

                await Task.Delay(3000, token); // every 3 seconds
            }
        }


        private void StartServerThread()
        {
            var tcp = new NetTcpBinding();
            string url = $"net.tcp://{IP}:{port}/JobService";

            clientHost = new ServiceHost(typeof(JobService));
            clientHost.AddServiceEndpoint(typeof(IJobService), tcp, url);
            clientHost.Open();

            Console.WriteLine($"Server Thread hosting at {url}");
        }


        public static IPAddress GetIPAddress()
        {
            var hostAddresses = Dns.GetHostAddresses(Dns.GetHostName());
            foreach (var hostAddress in hostAddresses)
            {
                if (hostAddress.AddressFamily == AddressFamily.InterNetwork &&
                    !IPAddress.IsLoopback(hostAddress) &&
                    !hostAddress.ToString().StartsWith("169.254."))
                {
                    return hostAddress;
                }
            }
            return null;
        }

        public static int GetAvailablePort()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            return port;
        }


        public static async Task<Client> RegisterclientAsync()
        {
            try
            {
                Client client = new Client
                {
                    IP = IP.ToString(),
                    Port = port,
                    LastSeen = DateTime.UtcNow,
                    JobsCompleted = 0,
                    JobsOngoing = 0
                };

                try
                {
                    Client registeredClient = await jobServer.RegisterClient(client);

                    if (registeredClient != null)
                    {
                        Console.WriteLine("Client registered successfully!");

                        return registeredClient;

                    }
                    else
                    {
                        Console.WriteLine($"Failed to register client");
                        return null;
                    }
                    
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Failed to register client: {ex.Message}");
                    return null;
                }
                


            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error registering client: {ex.Message}");
                return null;
            }

        }

        private async void LogOutBtn_Click(object sender, RoutedEventArgs e)
        {
  

            bool deleted = await DeleteClientAsync();
            ctsJobs.Cancel();
            ctsJobRes.Cancel();
            ctsServer.Cancel();

            if (deleted)
            {
                MessageBox.Show("Logging out...");
                Application.Current.Shutdown();
            }
            else
            {
                MessageBox.Show("Failed to delete client.");
            }

        }

        public async Task<bool> DeleteClientAsync()
        {
            bool response = await jobServer.DeleteClient(clientObj.ClientID);
            return response;
              

        }

        private async void ShareJob()
        {
            
            Microsoft.Win32.OpenFileDialog dlg = new Microsoft.Win32.OpenFileDialog
            {
                DefaultExt = ".py",
                Filter = "Python Files (*.py)|*.py"
            };

            bool? result = dlg.ShowDialog();

            if (result == true)
            {
                string filePath = dlg.FileName;
                string fileName = System.IO.Path.GetFileName(filePath);


                byte[] fileBytes = File.ReadAllBytes(filePath);

                string base64Content = Convert.ToBase64String(fileBytes);

                
                string hash;
                using (var sha256 = System.Security.Cryptography.SHA256.Create())
                {
                    byte[] hashBytes = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(base64Content));
                    hash = BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant();
                }


                Job job = new Job()
                {
                    FileName = fileName,
                    PythonCodeBase64 = base64Content,
                    PythonCodeHash = hash,
                    IsCompleted = false,
                    IsRunning = false,
                    ResultBase64 = null,
                    ResultHash = null,
                    ClientID = clientObj.ClientID,
                    RunningClientID = null
                };

               
                bool response = await jobServer.ShareJob(job);
                if (response == true) 
                {
                    MessageBox.Show("Job Successfully Uploaded");
                }
            }
        }

        private void Button_Click_1(object sender, RoutedEventArgs e)
        {
            ShareJob();
        }




        private async Task<bool> SendJobToClientAsync(Client targetClient, Job job)
        {
            bool success = false;
            IJobService peerService = null;
            ChannelFactory<IJobService> factory = null;

            try
            {
                var binding = new NetTcpBinding();
                string url = $"net.tcp://{targetClient.IP}:{targetClient.Port}/JobService";
                factory = new ChannelFactory<IJobService>(binding, new EndpointAddress(url));
                peerService = factory.CreateChannel();

                Console.WriteLine($"Sending job {job.JobID} to client {targetClient.ClientID}");

                string result = PythonExecutor.ExecutePythonBase64(job.PythonCodeBase64);
                string resultFilePath = $"{job.FileName}_result.txt";
                File.WriteAllText(resultFilePath, result);

                byte[] resultBytes = File.ReadAllBytes(resultFilePath);
                job.ResultBase64 = Convert.ToBase64String(resultBytes);
                job.ResultHash = ComputeHashFromBase64(job.ResultBase64);
                job.IsCompleted = true;


                success = await peerService.CompleteJobAndUpdateClient(job, targetClient.ClientID);

    
                ((IClientChannel)peerService).Close();
                factory.Close();
                
            }
            catch (CommunicationException ex)
            {
                Console.WriteLine($"Communication error: {ex.Message}");
                ((IClientChannel)peerService)?.Abort();
                factory?.Abort();
            }
            catch (TimeoutException ex)
            {
                Console.WriteLine($"Timeout error: {ex.Message}");
                ((IClientChannel)peerService)?.Abort();
                factory?.Abort();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error sending job {job.JobID} to client {targetClient.ClientID}: {ex.Message}");
                ((IClientChannel)peerService)?.Abort();
                factory?.Abort();
            }
            return success;
        }



        private async Task<Job> GetAvailableJobAsync()
        {
            var client = new RestClient("http://localhost:5197");
            var request = new RestRequest($"/api/clients/jobs/{clientObj.ClientID}", Method.Get);
            var response = await client.ExecuteAsync(request);

            if (response.IsSuccessful)
            {
                var job = Newtonsoft.Json.JsonConvert.DeserializeObject<Job>(response.Content);
                return job;
            }
            return null;
        }



        private async Task<List<Client>> GetPeersAsync()
        {
            var restClient = new RestClient("http://localhost:5197");
            var request = new RestRequest("/api/clients", Method.Get);
            var response = await restClient.ExecuteAsync(request);
            if (!response.IsSuccessful) return new List<Client>();

            var peers = JsonConvert.DeserializeObject<List<Client>>(response.Content);
            return peers.Where(c => c.ClientID != clientObj.ClientID).ToList();
        }

        private async Task NetworkingThreadAsync(CancellationToken token)
        {

            while (!token.IsCancellationRequested)
            {
                try
                {
                    var peers = await GetPeersAsync();
                    if (peers.Count == 0) continue;

                    var leastBusyPeer = peers.OrderBy(c => c.JobsOngoing).FirstOrDefault();
                    if (leastBusyPeer == null) continue;

                    var job = await GetAvailableJobAsync();
                    if (job != null)
                    {
                        bool result = await SendJobToClientAsync(leastBusyPeer, job);
                        if (result)
                        {
                            Console.WriteLine($"Job Done");
                        }
                        else
                        {
                            Console.WriteLine($"Job Failed");
                        }
                    }

                    
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Networking thread error: {ex.Message}");
                }

                await Task.Delay(3000, token);
            }
        }

        




        public static bool VerifyBase64Integrity(string base64, string originalHash)
        {
            string computedHash = ComputeHashFromBase64(base64);
            return string.Equals(computedHash, originalHash, StringComparison.OrdinalIgnoreCase);
        }
        public static string ComputeHashFromBase64(string base64)
        {
            byte[] data = Base64ToBytes(base64);
            return ComputeHash(data);
        }

        public static byte[] Base64ToBytes(string base64)
        {
            return Convert.FromBase64String(base64);
        }

        public static string ComputeHash(byte[] data)
        {
            using (var sha256 = SHA256.Create())
            {
                byte[] hashBytes = sha256.ComputeHash(data);
                return BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant();
            }
        }

        private void ResultsFilesList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ResultsFilesList.SelectedItem == null) return;

            string selectedFile = ResultsFilesList.SelectedItem.ToString();
            FetchAndSaveJobFileAsync(selectedFile);

        }

        private async void FetchAndSaveJobFileAsync(string selectedFile)
        {
            try
            {
                var client = new RestClient("http://localhost:5197");
                var request = new RestRequest($"/api/jobs/file/{selectedFile}", Method.Get);
                var response = await client.ExecuteAsync(request);

                if (!response.IsSuccessful)
                {
                    MessageBox.Show($"Failed to fetch job: {response.StatusCode}\n{response.Content}");
                    return;
                }

                var job = JsonConvert.DeserializeObject<Job>(response.Content);
                Console.WriteLine($"Fetched job {job.JobID} for file {job.FileName}");

                
                byte[] fileBytes = Convert.FromBase64String(job.ResultBase64);

                var saveDlg = new Microsoft.Win32.SaveFileDialog
                {
                    FileName = job.FileName,
                    Filter = "Python Files (*.py)|*.py|Text Files (*.txt)|*.txt|All Files (*.*)|*.*"
                };

                if (saveDlg.ShowDialog() == true)
                {
                    File.WriteAllBytes(saveDlg.FileName, fileBytes);
                    MessageBox.Show($"File saved to: {saveDlg.FileName}");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error fetching or saving file: {ex.Message}");
            }
        }


    }
}
