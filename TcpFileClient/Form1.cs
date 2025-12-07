using System;
using System.IO;
using System.Net.Sockets;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TcpFileClient
{
    public class ClientForm : Form
    {
        private TextBox tbFilename;
        private Button btnBrowse;
        private TextBox tbServer;
        private Button btnSend;
        private OpenFileDialog openFileDialog;
        private Label lblFile, lblServer;

        public ClientForm()
        {
            Text = "TCP Simple Client";
            Width = 520;
            Height = 150;

            lblFile = new Label { Left = 8, Top = 12, Text = "File:", Width = 40 };
            Controls.Add(lblFile);

            tbFilename = new TextBox { Left = 56, Top = 8, Width = 320 };
            Controls.Add(tbFilename);

            btnBrowse = new Button { Left = 384, Top = 6, Text = "Browse", Width = 80 };
            btnBrowse.Click += BtnBrowse_Click;
            Controls.Add(btnBrowse);

            lblServer = new Label { Left = 8, Top = 44, Text = "Server:", Width = 50 };
            Controls.Add(lblServer);

            tbServer = new TextBox { Left = 56, Top = 40, Width = 320, Text = "127.0.0.1" };
            Controls.Add(tbServer);

            btnSend = new Button { Left = 384, Top = 38, Text = "Send", Width = 80 };
            btnSend.Click += BtnSend_Click;
            Controls.Add(btnSend);

            openFileDialog = new OpenFileDialog();
        }

        private void BtnBrowse_Click(object? sender, EventArgs e)
        {
            if (openFileDialog.ShowDialog() == DialogResult.OK)
                tbFilename.Text = openFileDialog.FileName;
        }

        private async void BtnSend_Click(object? sender, EventArgs e)
        {
            btnSend.Enabled = false;
            try
            {
                string path = tbFilename.Text;
                string server = tbServer.Text.Trim();
                if (string.IsNullOrEmpty(path) || !File.Exists(path))
                {
                    MessageBox.Show("Pick a valid file first.");
                    return;
                }
                if (string.IsNullOrEmpty(server))
                {
                    MessageBox.Show("Type server IP (or localhost).");
                    return;
                }

                await SendFileAsync(server, 8080, path);
                MessageBox.Show("File sent (connection closed).");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
            finally
            {
                btnSend.Enabled = true;
            }
        }

        private async Task SendFileAsync(string server, int port, string filePath)
        {
            using var client = new TcpClient();
            await client.ConnectAsync(server, port);
            using NetworkStream ns = client.GetStream();

            // send filename length + filename (UTF-8)
            string fileNameOnly = Path.GetFileName(filePath);
            byte[] nameBytes = System.Text.Encoding.UTF8.GetBytes(fileNameOnly);
            byte[] nameLen = BitConverter.GetBytes(nameBytes.Length); // little-endian on Windows

            // write filename length and name
            await ns.WriteAsync(nameLen, 0, nameLen.Length);
            await ns.WriteAsync(nameBytes, 0, nameBytes.Length);

            // then stream file content
            using FileStream fs = File.OpenRead(filePath);
            await fs.CopyToAsync(ns);
        }

    }
}
