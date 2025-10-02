using System;
using System.Windows;
using GamingLobby.Contracts;

namespace GamingLobby.ClientDuplex
{
    public partial class PrivateChatWindowDuplex : Window
    {
        private readonly string _username;
        private readonly string _recipient;
        private readonly IGamingLobbyServiceDuplex _proxy;

        public PrivateChatWindowDuplex(string username, string recipient, IGamingLobbyServiceDuplex proxy)
        {
            InitializeComponent();
            _username = username;
            _recipient = recipient;
            _proxy = proxy;

            Title = $"Private Chat (Duplex) - {_username} ↔ {_recipient}";
        }

        private async void Send_Click(object sender, RoutedEventArgs e)
        {
            string text = MessageText.Text.Trim();
            if (string.IsNullOrEmpty(text)) return;

            try
            {
                MessagesList.Items.Add($"{_username}: {text}");
                await System.Threading.Tasks.Task.Run(() => _proxy.SendPrivateMessage(_username, _recipient, text));
                MessageText.Clear();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to send private message: {ex.Message}");
            }
        }
    }
}
