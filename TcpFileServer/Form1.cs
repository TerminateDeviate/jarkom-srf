using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TcpFileServer
{
    public class ServerForm : Form
    {
        private Label lblStatus;
        private ListBox lbConnections;
        private TcpListener listener;

        public ServerForm()
        {
            Text = "TCP Server";
            Width = 320;
            Height = 300;

            lblStatus = new Label { Left = 8, Top = 8, Width = 280 };
            Controls.Add(lblStatus);

            lbConnections = new ListBox { Left = 8, Top = 32, Width = 288, Height = 200 };
            Controls.Add(lbConnections);

            Load += ServerForm_Load;
            FormClosing += ServerForm_FormClosing;
        }

        private void ServerForm_FormClosing(object? sender, FormClosingEventArgs e)
        {
            try { listener?.Stop(); } catch { }
        }

        private void ServerForm_Load(object? sender, EventArgs e)
        {
            string ip = GetLocalIpAddress();
            lblStatus.Text = $"My IP address is: {ip}";
            StartListener();
        }

        private string GetLocalIpAddress()
        {
            try
            {
                var host = Dns.GetHostEntry(Dns.GetHostName());
                foreach (var ip in host.AddressList)
                {
                    if (ip.AddressFamily == AddressFamily.InterNetwork)
                        return ip.ToString();
                }
                return "127.0.0.1";
            }
            catch
            {
                return "127.0.0.1";
            }
        }

        private void StartListener()
        {
            // run listener on background task so UI stays responsive
            Task.Run(async () =>
            {
                listener = new TcpListener(IPAddress.Any, 8080);
                listener.Start();
                while (true)
                {
                    TcpClient client = await listener.AcceptTcpClientAsync();
                    _ = HandleClientAsync(client); // fire-and-forget handler
                    AddTextToList($"{client.Client.RemoteEndPoint} connected.");
                }
            });
        }

        private async Task HandleClientAsync(TcpClient client)
        {
            try
            {
                using (client)
                using (NetworkStream ns = client.GetStream())
                {
                    // --- read filename length (4 bytes) ---
                    byte[] lenBuf = new byte[4];
                    int read = 0;
                    while (read < 4)
                    {
                        int r = await ns.ReadAsync(lenBuf, read, 4 - read);
                        if (r == 0) throw new Exception("Client closed before sending filename.");
                        read += r;
                    }
                    int nameLen = BitConverter.ToInt32(lenBuf, 0); // same endianness as client

                    // --- read filename bytes ---
                    byte[] nameBuf = new byte[nameLen];
                    read = 0;
                    while (read < nameLen)
                    {
                        int r = await ns.ReadAsync(nameBuf, read, nameLen - read);
                        if (r == 0) throw new Exception("Client closed while sending filename.");
                        read += r;
                    }
                    string filenameReceived = System.Text.Encoding.UTF8.GetString(nameBuf);
                    filenameReceived = Path.GetFileName(filenameReceived); // sanitize

                    // --- create file path (My Documents) and write remaining stream to it ---
                    string doc = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                    string destPath = Path.Combine(doc, filenameReceived);

                    // Ensure unique if you want:
                    destPath = GetUniqueFilename(destPath);

                    using (var fs = File.Create(destPath))
                    {
                        // copy the rest of the network stream (which now points at file content)
                        await ns.CopyToAsync(fs);
                    }

                    AddTextToList($"File written: {destPath}");
                }
            }
            catch (Exception ex)
            {
                AddTextToList($"Error handling client: {ex.Message}");
            }
        }

private string GetUniqueFilename(string path)
{
    if (!File.Exists(path)) return path;
    string dir = Path.GetDirectoryName(path) ?? "";
    string name = Path.GetFileNameWithoutExtension(path);
    string ext = Path.GetExtension(path);
    for (int i = 1; ; i++)
    {
        string p = Path.Combine(dir, $"{name}_{i}{ext}");
        if (!File.Exists(p)) return p;
    }
}


        private void AddTextToList(string text)
        {
            if (lbConnections.InvokeRequired) lbConnections.Invoke(new Action(() => lbConnections.Items.Add(text)));
            else lbConnections.Items.Add(text);
        }
    }
}
