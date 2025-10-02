using System;
using System.Windows;
using GamingLobby.Contracts;

namespace GamingLobby.Client
{
    public partial class PrivateChatWindow : Window
    {
        private readonly IGamingLobbyService _proxy;
        private readonly string _username;
        private readonly string _recipient;

        public PrivateChatWindow(IGamingLobbyService proxy, string username, string recipient)
        {
            InitializeComponent();
            _proxy = proxy;
            _username = username;
            _recipient = recipient;

            Title = $"Private Chat - {_username} ↔ {_recipient}";
        }

        private void Send_Click(object sender, RoutedEventArgs e)
        {
            string text = MessageText.Text.Trim();
            if (string.IsNullOrEmpty(text)) return;

            try
            {
                // Add locally
                MessagesList.Items.Add($"{_username}: {text}");

                // Send to server
                _proxy.SendPrivateMessage(_username, _recipient, text);

                MessageText.Clear();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to send private message: {ex.Message}");
            }
        }
    }
}
