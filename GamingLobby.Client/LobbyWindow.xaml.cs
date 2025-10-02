using System;
using System.Collections.Generic;
using System.Timers;
using System.Windows;
using GamingLobby.Contracts;

namespace GamingLobby.Client
{
    public partial class LobbyWindow : Window
    {
        private readonly IGamingLobbyService _proxy;
        private readonly string _username;
        private readonly Timer _pollTimer;

        public LobbyWindow(IGamingLobbyService proxy, string username)
        {
            InitializeComponent();
            _proxy = proxy;
            _username = username;

            WelcomeText.Text = $"Welcome, {_username}!";

            // Load rooms once immediately
            LoadRooms();

            // Start background polling every 1 seconds
            _pollTimer = new Timer(1000);
            _pollTimer.Elapsed += PollRooms;
            _pollTimer.Start();
        }

        private void LoadRooms()
        {
            RoomListBox.Items.Clear();
            List<RoomInfo> rooms = _proxy.GetRoomList();

            if (rooms != null && rooms.Count > 0)
            {
                foreach (var room in rooms)
                {
                    RoomListBox.Items.Add(room);
                }
            }
            else
            {
                RoomListBox.Items.Add("No rooms available.");
            }
        }

        private void PollRooms(object sender, ElapsedEventArgs e)
        {
            try
            {
                List<RoomInfo> rooms = _proxy.GetRoomList();

                Dispatcher.Invoke(() =>
                {
                    // Preserve current selection
                    var selectedRoom = RoomListBox.SelectedItem as RoomInfo;
                    string selectedRoomName = selectedRoom?.Name;

                    RoomListBox.Items.Clear();

                    if (rooms != null && rooms.Count > 0)
                    {
                        foreach (var room in rooms)
                        {
                            RoomListBox.Items.Add(room);
                        }
                    }
                    else
                    {
                        RoomListBox.Items.Add("No rooms available.");
                    }

                    // Restore selection if possible
                    if (!string.IsNullOrEmpty(selectedRoomName))
                    {
                        foreach (var item in RoomListBox.Items)
                        {
                            if (item is RoomInfo r && r.Name == selectedRoomName)
                            {
                                RoomListBox.SelectedItem = r;
                                break;
                            }
                        }
                    }
                });
            }
            catch
            {
                // Ignore polling errors silently
            }
        }

        private void RefreshRooms_Click(object sender, RoutedEventArgs e)
        {
            LoadRooms();
        }

        private void JoinRoom_Click(object sender, RoutedEventArgs e)
        {
            if (RoomListBox.SelectedItem is RoomInfo selectedRoom)
            {
                bool joined = _proxy.JoinRoom(_username, selectedRoom.Name);

                if (joined)
                {
                    MessageBox.Show($"You joined room: {selectedRoom.Name}");

                    // Open the chat window for this room
                    var chatWindow = new ChatWindow(_proxy, _username, selectedRoom.Name);
                    chatWindow.Show();

                    this.Close(); // close lobby after joining
                }
                else
                {
                    MessageBox.Show("Failed to join room. Maybe already inside?");
                }
            }
            else
            {
                MessageBox.Show("Please select a room first.");
            }
        }

        private void CreateRoom_Click(object sender, RoutedEventArgs e)
        {
            string roomName = Microsoft.VisualBasic.Interaction.InputBox(
                "Enter a name for the new room:",
                "Create Room",
                "NewRoom");

            if (!string.IsNullOrWhiteSpace(roomName))
            {
                bool created = _proxy.CreateRoom(roomName);
                if (created)
                {
                    MessageBox.Show($"Room '{roomName}' created successfully!");
                    LoadRooms(); // refresh list immediately
                }
                else
                {
                    MessageBox.Show($"Failed to create room. Maybe it already exists?");
                }
            }
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            _proxy.Logout(_username);
            MessageBox.Show("Logged out.");
            Close();
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            if (_pollTimer != null)
            {
                _pollTimer.Stop();
                _pollTimer.Dispose();
            }
        }
    }
}
