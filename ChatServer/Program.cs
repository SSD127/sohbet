using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace ChatServer
{
    internal static class Program
    {
        private static readonly ConcurrentDictionary<TcpClient, ClientContext> ConnectedClients = new ConcurrentDictionary<TcpClient, ClientContext>();
        private static TcpListener _listener;
        private static readonly object BroadcastLock = new object();

        private const int DefaultPort = 5000;

        private static void Main(string[] args)
        {
            int port = DefaultPort;
            if (args.Length > 0 && int.TryParse(args[0], out var parsed))
            {
                port = parsed;
            }

            _listener = new TcpListener(IPAddress.Any, port);
            _listener.Start();
            Console.Title = $"ChatServer : {port}";
            Console.WriteLine($"[INFO] Server listening on port {port}...");

            var acceptThread = new Thread(AcceptLoop) { IsBackground = true };
            acceptThread.Start();

            Console.WriteLine("Press ENTER to stop server...");
            Console.ReadLine();
            Shutdown();
        }

        private static void AcceptLoop()
        {
            try
            {
                while (true)
                {
                    var client = _listener.AcceptTcpClient();
                    var ctx = new ClientContext(client);
                    ConnectedClients[client] = ctx;
                    var clientThread = new Thread(() => HandleClient(ctx)) { IsBackground = true };
                    clientThread.Start();
                }
            }
            catch (SocketException)
            {
                // listener stopped
            }
        }

        private static void HandleClient(ClientContext ctx)
        {
            try
            {
                // First line must be NICK command
                string line = ctx.Reader.ReadLine();
                if (string.IsNullOrWhiteSpace(line))
                {
                    ctx.Close();
                    return;
                }

                if (line.StartsWith("NICK ", StringComparison.OrdinalIgnoreCase) || line.StartsWith("NICK:", StringComparison.OrdinalIgnoreCase))
                {
                    var nick = line.Substring(4).Trim().Trim(':').Trim();
                    if (string.IsNullOrWhiteSpace(nick))
                    {
                        ctx.WriteLine("ERR Invalid nickname");
                        ctx.Close();
                        return;
                    }
                    ctx.Nickname = nick;
                }
                else
                {
                    ctx.WriteLine("ERR Expected NICK <name>");
                    ctx.Close();
                    return;
                }

                Broadcast($"[join] {ctx.Nickname} joined the chat", ctx);
                ctx.WriteLine("OK Welcome to the chat server");

                while (true)
                {
                    line = ctx.Reader.ReadLine();
                    if (line == null)
                    {
                        break; // disconnected
                    }

                    if (line.StartsWith("MSG ", StringComparison.OrdinalIgnoreCase) || line.StartsWith("MSG:", StringComparison.OrdinalIgnoreCase))
                    {
                        var message = line.Substring(3).Trim().Trim(':').Trim();
                        if (!string.IsNullOrEmpty(message))
                        {
                            Broadcast($"{ctx.Nickname}: {message}", ctx);
                        }
                    }
                    else if (line.Equals("QUIT", StringComparison.OrdinalIgnoreCase))
                    {
                        break;
                    }
                    else
                    {
                        ctx.WriteLine("ERR Unknown command");
                    }
                }
            }
            catch (IOException)
            {
                // Client forcibly closed
            }
            catch (ObjectDisposedException)
            {
                // Stream disposed during shutdown
            }
            finally
            {
                if (!string.IsNullOrEmpty(ctx.Nickname))
                {
                    Broadcast($"[left] {ctx.Nickname} left the chat", ctx);
                }
                Cleanup(ctx);
            }
        }

        private static void Broadcast(string message, ClientContext sender)
        {
            lock (BroadcastLock)
            {
                foreach (KeyValuePair<TcpClient, ClientContext> kvp in ConnectedClients)
                {
                    var ctx = kvp.Value;
                    try
                    {
                        if (ctx != sender)
                        {
                            ctx.WriteLine(message);
                        }
                    }
                    catch
                    {
                        // ignore per-client errors during broadcast
                    }
                }
                Console.WriteLine(message);
            }
        }

        private static void Cleanup(ClientContext ctx)
        {
            if (ctx?.Client != null)
            {
                ConnectedClients.TryRemove(ctx.Client, out _);
            }
            ctx?.Close();
        }

        private static void Shutdown()
        {
            try
            {
                _listener.Stop();
            }
            catch { }

            foreach (var kvp in ConnectedClients)
            {
                try { kvp.Value.WriteLine("SERVER: shutting down"); } catch { }
                kvp.Value.Close();
            }
            ConnectedClients.Clear();
        }
    }

    internal sealed class ClientContext
    {
        public TcpClient Client { get; }
        public NetworkStream Stream { get; }
        public StreamReader Reader { get; }
        public StreamWriter Writer { get; }
        public string Nickname { get; set; }

        public ClientContext(TcpClient client)
        {
            Client = client;
            Stream = client.GetStream();
            Reader = new StreamReader(Stream, Encoding.UTF8);
            Writer = new StreamWriter(Stream, Encoding.UTF8) { AutoFlush = true };
        }

        public void WriteLine(string message)
        {
            Writer.WriteLine(message);
        }

        public void Close()
        {
            try { Writer.Flush(); } catch { }
            try { Stream.Close(); } catch { }
            try { Client.Close(); } catch { }
        }
    }
}


