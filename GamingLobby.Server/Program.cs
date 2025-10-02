using GamingLobby.Contracts;
using System;
using System.ServiceModel;

namespace GamingLobby.Server
{
    class Program
    {
        static void Main(string[] args)
        {
            var baseAddress = new Uri("net.tcp://127.0.0.1:9000/GamingLobbyService");
            var serviceInstance = new GamingLobbyService();

            using (ServiceHost host = new ServiceHost(serviceInstance, baseAddress))
            {
                var binding = new NetTcpBinding(SecurityMode.None);
                // Polling endpoint (kept as-is)
                host.AddServiceEndpoint(typeof(IGamingLobbyService), binding, "");

                // NEW: Duplex endpoint
                host.AddServiceEndpoint(typeof(IGamingLobbyServiceDuplex), binding, "duplex");

                host.Open();
                Console.WriteLine($"GamingLobbyService hosted at {baseAddress}");
                Console.WriteLine("Press ENTER to close host.");
                Console.ReadLine();
            }
        }
        
    }
}
