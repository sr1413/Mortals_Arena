using System;
using System.Collections.Generic;
using System.ServiceModel;
using System.Threading.Tasks;
using System.Windows;
using GamingLobby.Contracts;

namespace GamingLobby.ClientDuplex
{
    public partial class LobbyWindowDuplex : Window
    {
        private readonly string _username;
        private IGamingLobbyServiceDuplex _proxy;

        public LobbyWindowDuplex(string username)
        {
            InitializeComponent();

            string chosenUsername = username;

            // Keep asking until login succeeds
            while (true)
            {
                WelcomeText.Text = $"Welcome, {chosenUsername}!";

                if (InitProxy(chosenUsername))
                {
                    _username = chosenUsername;
                    break; // success → continue with normal lobby
                }
                else
                {
                    // Ask again
                    chosenUsername = Microsoft.VisualBasic.Interaction.InputBox(
                        "Username already taken. Please enter a different one:",
                        "Duplicate Username",
                        chosenUsername);

                    if (string.IsNullOrWhiteSpace(chosenUsername))
                    {
                        MessageBox.Show("Login cancelled.");
                        Close();
                        return;
                    }
                }
            }

            LoadRooms();
        }

        /// <summary>
        /// Initializes proxy and tries login.
        /// Returns true if success.
        /// </summary>
        private bool InitProxy(string usernameToTry)
        {
            try
            {
                var instanceContext = new InstanceContext(new LobbyCallback(this));
                var factory = new DuplexChannelFactory<IGamingLobbyServiceDuplex>(
                    instanceContext,
                    "NetTcpBinding_IGamingLobbyServiceDuplex");
                _proxy = factory.CreateChannel();

                return _proxy.Login(usernameToTry);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error connecting to server: " + ex.Message);
                return false;
            }
        }

        private void LoadRooms()
        {
            RoomListBox.Items.Clear();
            var rooms = _proxy.GetRoomList();
            if (rooms != null && rooms.Count > 0)
            {
                foreach (var room in rooms)
                    RoomListBox.Items.Add(room);
            }
            else
            {
                RoomListBox.Items.Add("No rooms available.");
            }
        }

        private void RefreshRooms_Click(object sender, RoutedEventArgs e) => LoadRooms();

        private  void JoinRoom_Click(object sender, RoutedEventArgs e)
        {
            if (RoomListBox.SelectedItem is RoomInfo selectedRoom)
            {
                try
                {
                    
                    var chatWindow = new ChatWindowDuplex(_username, selectedRoom.Name);
                    chatWindow.Show();
                    this.Close();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error joining room: {ex.Message}");
                }
            }
            else
            {
                MessageBox.Show("Please select a room first.");
            }
        }

        private async void CreateRoom_Click(object sender, RoutedEventArgs e)
        {
            string roomName = Microsoft.VisualBasic.Interaction.InputBox(
                "Enter room name:", "Create Room", "NewRoom");
            if (!string.IsNullOrWhiteSpace(roomName))
            {
                bool success = await Task.Run(() => _proxy.CreateRoom(roomName));
                if (success)
                {
                    MessageBox.Show($"Room '{roomName}' created!");
                    // Lobby will auto-update via UpdateRoomList callback
                }
                else
                {
                    MessageBox.Show("Failed to create room.");
                }
            }
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            _proxy.Logout(_username);
            MessageBox.Show("Logged out.");
            Close();
        }
    }

    // --- Callback for lobby window ---
    public class LobbyCallback : IGamingLobbyCallback
    {
        private readonly LobbyWindowDuplex _lobby;

        public LobbyCallback(LobbyWindowDuplex lobby)
        {
            _lobby = lobby;
        }

        public void ReceiveRoomMessage(ChatMessage message) { }
        public void ReceivePrivateMessage(ChatMessage message) { }
        public void UpdateRoomMembers(string[] members) { }

        public void UpdateRoomList(List<RoomInfo> rooms)
        {
            Application.Current.Dispatcher.BeginInvoke(new Action(() =>
            {
                _lobby.RoomListBox.Items.Clear();
                if (rooms != null && rooms.Count > 0)
                {
                    foreach (var room in rooms)
                    {
                        _lobby.RoomListBox.Items.Add(room);
                    }
                }
                else
                {
                    _lobby.RoomListBox.Items.Add("No rooms available.");
                }
            }));
        }

        public void FileShared(FileShareInfo fileInfo) { }
    }
}
