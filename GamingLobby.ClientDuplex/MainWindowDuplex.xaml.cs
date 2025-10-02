using System;
using System.ServiceModel;
using System.Windows;
using GamingLobby.Contracts;

namespace GamingLobby.ClientDuplex
{
    public partial class MainWindowDuplex : Window
    {
        public MainWindowDuplex()
        {
            InitializeComponent();
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string username = UsernameTextBox.Text.Trim();
            if (string.IsNullOrEmpty(username))
            {
                MessageBox.Show("Please enter username.");
                return;
            }

            var lobby = new LobbyWindowDuplex(username);
            lobby.Show();
            this.Close();
        }
        

    }
}
