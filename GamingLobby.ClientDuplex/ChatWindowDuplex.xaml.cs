using System;
using System.Collections.Generic;
using System.ServiceModel;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Win32;
using GamingLobby.Contracts;

namespace GamingLobby.ClientDuplex
{
    public partial class ChatWindowDuplex : Window
    {
        private readonly IGamingLobbyServiceDuplex _proxy;
        private readonly string _username;
        private readonly string _roomName;
        private string _selectedFilePath;

        public Dictionary<string, PrivateChatWindowDuplex> PrivateChats { get; }
        public string Username { get { return _username; } }

        // Item for file list
        private class FileListItem
        {
            public string FileName { get; set; }
            public string UploadedBy { get; set; }
            public DateTime Timestamp { get; set; }
            public override string ToString()
            {
                return string.Format("[{0:HH:mm}] {1} → {2}", Timestamp, UploadedBy, FileName);
            }
        }

        public ChatWindowDuplex(string username, string roomName)
        {
            InitializeComponent();

            _username = username;
            _roomName = roomName;
            PrivateChats = new Dictionary<string, PrivateChatWindowDuplex>();

            Title = string.Format("Chat (Duplex) - {0} ({1})", _roomName, _username);

            // Setup NEW proxy + callback for chat
            var instanceContext = new InstanceContext(new ChatCallback(this));
            var factory = new DuplexChannelFactory<IGamingLobbyServiceDuplex>(
                instanceContext,
                "NetTcpBinding_IGamingLobbyServiceDuplex");
            _proxy = factory.CreateChannel();

            // Register THIS channel's callback
            _proxy.Login(_username);

            // Join room (off UI thread)
            Task.Run(() => _proxy.JoinRoom(_username, _roomName));

            // Load available rooms once
            Task.Run(() =>
            {
                try
                {
                    var rooms = _proxy.GetRoomList();
                    Application.Current.Dispatcher.BeginInvoke(new Action(() =>
                    {
                        RoomList.Items.Clear();
                        foreach (var r in rooms)
                            RoomList.Items.Add(string.Format("{0} ({1} players)", r.Name, r.PlayerCount));
                    }));
                }
                catch { }
            });
        }

        // --- Event Handlers ---

        private async void Send_Click(object sender, RoutedEventArgs e)
        {
            string text = MessageText.Text.Trim();
            if (string.IsNullOrEmpty(text)) return;

            string recipient = RecipientComboBox.SelectedItem != null
                ? RecipientComboBox.SelectedItem.ToString()
                : "To everyone";

            try
            {
                if (recipient == "To everyone")
                {
                    await Task.Run(() => _proxy.SendRoomMessage(_roomName, _username, text));
                }
                else
                {
                    OpenPrivateChat(recipient);
                    PrivateChats[recipient].MessagesList.Items.Add(string.Format("{0}: {1}", _username, text));
                    await Task.Run(() => _proxy.SendPrivateMessage(_username, recipient, text));
                }
                MessageText.Clear();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to send message: " + ex.Message);
            }
        }

        internal void OpenPrivateChat(string recipient)
        {
            if (!PrivateChats.ContainsKey(recipient))
            {
                var window = new PrivateChatWindowDuplex(_username, recipient, _proxy);
                window.Closed += (s, args) => PrivateChats.Remove(recipient);
                PrivateChats[recipient] = window;
                window.Show();
            }
            else
            {
                PrivateChats[recipient].Activate();
            }
        }

        private async void LeaveRoom_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                bool success = await Task.Run(() => _proxy.LeaveRoom(_username, _roomName));

                foreach (var chat in PrivateChats.Values)
                    chat.Close();
                PrivateChats.Clear();

                if (success)
                {
                    MessageBox.Show("Left the room.");
                }
                else
                {
                    MessageBox.Show("Failed to leave the room properly.");
                }

                // 🔑 Logout before going back
                await Task.Run(() => _proxy.Logout(_username));

                // Go back to lobby
                Application.Current.Dispatcher.Invoke(() =>
                {
                    var lobby = new LobbyWindowDuplex(_username);
                    lobby.Show();
                    this.Close();
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error leaving room: " + ex.Message);
            }
        }

        private void BrowseFile_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog();
            if (dlg.ShowDialog() == true)
            {
                _selectedFilePath = dlg.FileName;
                SelectedFileLabel.Text = System.IO.Path.GetFileName(_selectedFilePath); // show selection
            }
        }

        private async void UploadFile_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_selectedFilePath)) return;

            try
            {
                byte[] data = System.IO.File.ReadAllBytes(_selectedFilePath);
                string fileName = System.IO.Path.GetFileName(_selectedFilePath);
                string contentType = "application/octet-stream";

                await Task.Run(() => _proxy.ShareFile(_roomName, _username, fileName, data, contentType));

                MessageBox.Show("File '" + fileName + "' uploaded successfully!");
                _selectedFilePath = null;
                SelectedFileLabel.Text = string.Empty;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to upload file: " + ex.Message);
            }
        }

        private void FilesList_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            var item = FilesList.SelectedItem as FileListItem;
            if (item == null) return;

            try
            {
                byte[] data = _proxy.DownloadFile(_roomName, item.FileName);
                string tempPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), item.FileName);
                System.IO.File.WriteAllBytes(tempPath, data);

                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(tempPath)
                {
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to open file: " + ex.Message);
            }
        }

        // --- Dedicated callback for Chat ---
        private class ChatCallback : IGamingLobbyCallback
        {
            private readonly ChatWindowDuplex _chatWindow;

            public ChatCallback(ChatWindowDuplex chatWindow)
            {
                _chatWindow = chatWindow;
            }

            public void ReceiveRoomMessage(ChatMessage message)
            {
                Application.Current.Dispatcher.BeginInvoke(new Action(() =>
                {
                    _chatWindow.MessagesList.Items.Add(
                        string.Format("[{0:HH:mm}] {1}: {2}", message.Timestamp, message.From, message.Text));
                }));
            }

            public void ReceivePrivateMessage(ChatMessage message)
            {
                Application.Current.Dispatcher.BeginInvoke(new Action(() =>
                {
                    _chatWindow.OpenPrivateChat(message.From);
                    _chatWindow.PrivateChats[message.From].MessagesList.Items.Add(
                        string.Format("[{0:HH:mm}] {1}: {2}", message.Timestamp, message.From, message.Text));
                }));
            }

            public void UpdateRoomMembers(string[] members)
            {
                Application.Current.Dispatcher.BeginInvoke(new Action(() =>
                {
                    string selectedRecipient = _chatWindow.RecipientComboBox.SelectedItem != null
                        ? _chatWindow.RecipientComboBox.SelectedItem.ToString()
                        : null;

                    _chatWindow.RoomMembersList.Items.Clear();
                    _chatWindow.RecipientComboBox.Items.Clear();
                    _chatWindow.RecipientComboBox.Items.Add("To everyone");

                    foreach (var member in members)
                    {
                        _chatWindow.RoomMembersList.Items.Add(member);
                        if (member != _chatWindow.Username)
                            _chatWindow.RecipientComboBox.Items.Add(member);
                    }

                    if (!string.IsNullOrEmpty(selectedRecipient) &&
                        _chatWindow.RecipientComboBox.Items.Contains(selectedRecipient))
                    {
                        _chatWindow.RecipientComboBox.SelectedItem = selectedRecipient;
                    }
                    else
                    {
                        _chatWindow.RecipientComboBox.SelectedIndex = 0;
                    }
                }));
            }

            public void UpdateRoomList(List<RoomInfo> rooms)
            {
                Application.Current.Dispatcher.BeginInvoke(new Action(() =>
                {
                    _chatWindow.RoomList.Items.Clear();
                    foreach (var room in rooms)
                    {
                        _chatWindow.RoomList.Items.Add(
                            string.Format("{0} ({1} players)", room.Name, room.PlayerCount));
                    }
                }));
            }

            public void FileShared(FileShareInfo fileInfo)
            {
                Application.Current.Dispatcher.BeginInvoke(new Action(() =>
                {
                    _chatWindow.FilesList.Items.Add(new FileListItem
                    {
                        FileName = fileInfo.FileName,
                        UploadedBy = fileInfo.UploadedBy,
                        Timestamp = fileInfo.Timestamp
                    });
                }));
            }
        }
    }
}
