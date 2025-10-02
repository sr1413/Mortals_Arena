using System;
using System.Windows;
using GamingLobby.Contracts;
using System.ServiceModel;

namespace GamingLobby.Client
{
    public partial class MainWindow : Window
    {
        private IGamingLobbyService _proxy;

        public MainWindow()
        {
            InitializeComponent();
            InitProxy();
        }

        private void InitProxy()
        {
            var binding = new NetTcpBinding(SecurityMode.None);
            var endpoint = new EndpointAddress("net.tcp://127.0.0.1:9000/GamingLobbyService");
            var factory = new ChannelFactory<IGamingLobbyService>(binding, endpoint);
            _proxy = factory.CreateChannel();
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string username = UsernameTextBox.Text.Trim();

            if (string.IsNullOrEmpty(username))
            {
                MessageBox.Show("Please enter a username.");
                return;
            }

            bool success = _proxy.Login(username);
            if (success)
            {
                var lobby = new LobbyWindow(_proxy, username);
                lobby.Show();
                this.Close(); // close login window
            }
            else
            {
                MessageBox.Show("Username already taken. Try a different one.");
            }
        }
    }
}
