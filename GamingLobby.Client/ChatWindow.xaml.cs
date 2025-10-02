using System;
using System.Collections.Generic;
using System.Timers;
using System.Windows;
using Microsoft.Win32;
using GamingLobby.Contracts;
using System.Diagnostics;

namespace GamingLobby.Client
{
    public partial class ChatWindow : Window
    {
        private readonly IGamingLobbyService _proxy;
        private readonly string _username;
        private readonly string _roomName;
        private readonly Timer _pollTimer;

        private long _lastRoomMessageId = 0;
        private long _lastPrivateMessageId = 0;
        private long _lastFileId = 0;

        private string _selectedFilePath = null;
        private readonly Dictionary<string, PrivateChatWindow> _privateChats;

        public ChatWindow(IGamingLobbyService proxy, string username, string roomName)
        {
            InitializeComponent();
            _proxy = proxy;
            _username = username;
            _roomName = roomName;

            Title = $"Chat - {_roomName} ({_username})";

            _pollTimer = new Timer(2000);
            _pollTimer.Elapsed += PollUpdates;
            _pollTimer.Start();

            _privateChats = new Dictionary<string, PrivateChatWindow>();

            RefreshRoomMembers(); // Initial member load
        }

        private void PollUpdates(object sender, ElapsedEventArgs e)
        {
            try
            {
                var roomMsgs = _proxy.GetRoomMessages(_roomName, _lastRoomMessageId);
                var privateMsgs = _proxy.GetPrivateMessages(_username, _lastPrivateMessageId);
                var files = _proxy.GetRoomFiles(_roomName, _lastFileId);
                var members = _proxy.GetRoomPlayers(_roomName);

                Dispatcher.Invoke(() =>
                {
                    // --- Update room messages ---
                    foreach (var msg in roomMsgs)
                    {
                        MessagesList.Items.Add($"{msg.Timestamp:HH:mm} {msg.From}: {msg.Text}");
                        _lastRoomMessageId = msg.Id;
                    }

                    // --- Update private messages ---
                    foreach (var msg in privateMsgs)
                    {
                        OpenPrivateChat(msg.From);
                        _privateChats[msg.From].MessagesList.Items.Add($"{msg.Timestamp:HH:mm} {msg.From}: {msg.Text}");
                        _lastPrivateMessageId = msg.Id;
                    }

                    // --- Update files ---
                    foreach (var f in files)
                    {
                        string display = $"{f.FileName} (by {f.UploadedBy})";
                        if (!FilesList.Items.Contains(display))
                            FilesList.Items.Add(display);
                        _lastFileId = f.Id;
                    }

                    // --- Update room members while preserving selection ---
                    string selectedRecipient = RecipientComboBox.SelectedItem?.ToString();

                    RoomMembersList.Items.Clear();
                    RecipientComboBox.Items.Clear();
                    RecipientComboBox.Items.Add("To everyone");

                    foreach (var member in members)
                    {
                        RoomMembersList.Items.Add(member);
                        if (member != _username)
                            RecipientComboBox.Items.Add(member);
                    }

                    if (!string.IsNullOrEmpty(selectedRecipient) && RecipientComboBox.Items.Contains(selectedRecipient))
                        RecipientComboBox.SelectedItem = selectedRecipient;
                    else
                        RecipientComboBox.SelectedIndex = 0;
                });
            }
            catch
            {
                // silently ignore polling errors
            }
        }

        private void RefreshRoomMembersButton_Click(object sender, RoutedEventArgs e)
        {
            RefreshRoomMembers();
        }

        private void RefreshRoomMembers()
        {
            try
            {
                var members = _proxy.GetRoomPlayers(_roomName);

                Dispatcher.Invoke(() =>
                {
                    string selectedRecipient = RecipientComboBox.SelectedItem?.ToString();

                    RoomMembersList.Items.Clear();
                    RecipientComboBox.Items.Clear();
                    RecipientComboBox.Items.Add("To everyone");

                    foreach (var member in members)
                    {
                        RoomMembersList.Items.Add(member);
                        if (member != _username)
                            RecipientComboBox.Items.Add(member);
                    }

                    if (!string.IsNullOrEmpty(selectedRecipient) && RecipientComboBox.Items.Contains(selectedRecipient))
                        RecipientComboBox.SelectedItem = selectedRecipient;
                    else
                        RecipientComboBox.SelectedIndex = 0;
                });
            }
            catch { }
        }

        private void Send_Click(object sender, RoutedEventArgs e)
        {
            string text = MessageText.Text.Trim();
            if (string.IsNullOrEmpty(text)) return;

            string recipient = RecipientComboBox.SelectedItem?.ToString() ?? "To everyone";

            try
            {
                if (recipient == "To everyone")
                {
                    _proxy.SendRoomMessage(_roomName, _username, text);
                }
                else
                {
                    OpenPrivateChat(recipient);
                    _privateChats[recipient].MessagesList.Items.Add($"{_username}: {text}");
                    _proxy.SendPrivateMessage(_username, recipient, text);
                }
                MessageText.Clear();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to send message: " + ex.Message);
            }
        }

        private void OpenPrivateChat(string recipient)
        {
            if (!_privateChats.ContainsKey(recipient))
            {
                var window = new PrivateChatWindow(_proxy, _username, recipient);
                window.Closed += (s, args) => _privateChats.Remove(recipient);
                _privateChats[recipient] = window;
                window.Show();
            }
            else
            {
                _privateChats[recipient].Activate();
            }
        }

        private void BrowseFile_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog();
            if (dlg.ShowDialog() == true)
            {
                _selectedFilePath = dlg.FileName;
                MessageBox.Show("Selected file: " + System.IO.Path.GetFileName(_selectedFilePath));
            }
        }

        private void UploadFile_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_selectedFilePath))
            {
                MessageBox.Show("Please select a file first.");
                return;
            }

            try
            {
                byte[] data = System.IO.File.ReadAllBytes(_selectedFilePath);
                string fileName = System.IO.Path.GetFileName(_selectedFilePath);
                string ext = System.IO.Path.GetExtension(fileName).ToLower();
                string contentType;
                if (ext == ".txt")
                    contentType = "text/plain";
                else if (ext == ".png")
                    contentType = "image/png";
                else if (ext == ".jpg" || ext == ".jpeg")
                    contentType = "image/jpeg";
                else
                    contentType = "application/octet-stream";

                _proxy.ShareFile(_roomName, _username, fileName, data, contentType);
                MessageBox.Show($"File '{fileName}' uploaded successfully!");
                _selectedFilePath = null;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to upload file: " + ex.Message);
            }
        }

        private void FilesList_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (FilesList.SelectedItem == null) return;

            string display = FilesList.SelectedItem.ToString();
            int idx = display.IndexOf(" (by ");
            if (idx < 0) return;
            string fileName = display.Substring(0, idx);

            try
            {
                byte[] data = _proxy.DownloadFile(_roomName, fileName);
                string tempPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), fileName);
                System.IO.File.WriteAllBytes(tempPath, data);

                Process.Start(new ProcessStartInfo(tempPath) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to open file: " + ex.Message);
            }
        }

        private void LeaveRoom_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                bool left = _proxy.LeaveRoom(_username, _roomName);
                if (left)
                {
                    // Stop polling
                    _pollTimer?.Stop();

                    // Reset message/file counters
                    _lastRoomMessageId = 0;
                    _lastPrivateMessageId = 0;
                    _lastFileId = 0;

                    // Close all private chats first
                    foreach (var chat in _privateChats.Values)
                        chat.Close();
                    _privateChats.Clear();

                    MessageBox.Show("You left the room.");

                    // Return to lobby
                    var lobbyWindow = new LobbyWindow(_proxy, _username);
                    lobbyWindow.Show();

                    this.Close(); // Close chat window
                }
                else
                {
                    MessageBox.Show("Failed to leave the room.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error leaving room: " + ex.Message);
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);

            _pollTimer?.Stop();
            _pollTimer?.Dispose();

            foreach (var chat in _privateChats.Values)
                chat.Close();
        }
    }
}
