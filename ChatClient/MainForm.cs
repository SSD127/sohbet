using System;
using System.ComponentModel;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace ChatClient
{
    public partial class MainForm : Form
    {
        private TcpClient _client;
        private StreamReader _reader;
        private StreamWriter _writer;
        private Thread _listenThread;

        public MainForm()
        {
            InitializeComponent();
        }

        private void btnConnect_Click(object sender, EventArgs e)
        {
            if (_client != null)
            {
                return;
            }

            try
            {
                _client = new TcpClient();
                _client.Connect(txtHost.Text.Trim(), int.Parse(txtPort.Text.Trim()))
;
                var stream = _client.GetStream();
                _reader = new StreamReader(stream, Encoding.UTF8);
                _writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };

                // Send nickname
                _writer.WriteLine("NICK " + txtNick.Text.Trim());
                var greet = _reader.ReadLine();
                AppendLog(greet ?? "Connected");

                _listenThread = new Thread(ListenLoop) { IsBackground = true };
                _listenThread.Start();

                btnConnect.Enabled = false;
                btnDisconnect.Enabled = true;
                txtMessage.Enabled = true;
                btnSend.Enabled = true;
            }
            catch (Exception ex)
            {
                AppendLog("Error: " + ex.Message);
                DisconnectInternal();
            }
        }

        private void btnDisconnect_Click(object sender, EventArgs e)
        {
            try
            {
                _writer?.WriteLine("QUIT");
            }
            catch { }
            DisconnectInternal();
        }

        private void btnSend_Click(object sender, EventArgs e)
        {
            var msg = txtMessage.Text.Trim();
            if (string.IsNullOrEmpty(msg))
            {
                return;
            }
            try
            {
                _writer?.WriteLine("MSG " + msg);
                AppendLog("Me: " + msg);
                txtMessage.Clear();
                txtMessage.Focus();
            }
            catch (Exception ex)
            {
                AppendLog("Send failed: " + ex.Message);
            }
        }

        private void ListenLoop()
        {
            try
            {
                while (true)
                {
                    var line = _reader.ReadLine();
                    if (line == null)
                    {
                        break;
                    }
                    AppendLog(line);
                }
            }
            catch (IOException)
            {
                // connection closed
            }
            catch (ObjectDisposedException)
            {
            }
            finally
            {
                BeginInvoke(new Action(DisconnectInternal));
            }
        }

        private void AppendLog(string text)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<string>(AppendLog), text);
                return;
            }
            txtLog.AppendText(text + Environment.NewLine);
        }

        private void DisconnectInternal()
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(DisconnectInternal));
                return;
            }

            try { _reader?.Close(); } catch { }
            try { _writer?.Close(); } catch { }
            try { _client?.Close(); } catch { }
            _reader = null;
            _writer = null;
            _client = null;

            btnConnect.Enabled = true;
            btnDisconnect.Enabled = false;
            txtMessage.Enabled = false;
            btnSend.Enabled = false;
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            base.OnClosing(e);
            try { _writer?.WriteLine("QUIT"); } catch { }
            DisconnectInternal();
        }
    }
}


