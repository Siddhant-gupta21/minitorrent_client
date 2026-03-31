using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.IO;

namespace MiniTorrent
{
    public class Downloader
    {
        private const int MaxPeers = 30;

        private readonly byte[] _infoHash;
        private readonly Pieces _pieces;
        private readonly Dictionary<string, object> _info;
        private readonly FileStream _fileStream;

        public Downloader(byte[] infoHash, Dictionary<string, object> info, FileStream fileStream)
        {
            _infoHash = infoHash;
            _info = info;
            _fileStream = fileStream;
            _pieces = new Pieces(info);
        }
        public async Task DownloadFromPeers(List<IPEndPoint> peers)
        {
            Console.WriteLine($"[DOWNLOADER] Starting peer connections...");

            var tasks = new List<Task>();

            foreach (var peer in peers.Take(MaxPeers))
            {
                tasks.Add(DownloadFromPeer(peer));
            }

            await Task.WhenAll(tasks);
        }

        private async Task DownloadFromPeer(IPEndPoint peer)
        {
            TcpClient client = new TcpClient();

            var state = new PeerState(_info);

            try
            {
                Console.WriteLine($"[PEER] Connecting to {peer.Address}:{peer.Port}");

                var connectTask = client.ConnectAsync(peer.Address, peer.Port);
                var timeoutTask = Task.Delay(5000);

                var completed = await Task.WhenAny(connectTask, timeoutTask);

                if (completed == timeoutTask)
                {
                    Console.WriteLine($"[TIMEOUT] {peer}");
                    return;
                }

                Console.WriteLine($"[CONNECTED] {peer}");

                using var stream = client.GetStream();

                var reader = new PeerMessageReader();

                // ----- send handshake
                var peerId = Encoding.ASCII.GetBytes("-MT0001-123456789012");

                var handshake = Message.BuildHandshake(_infoHash, peerId);

                await stream.WriteAsync(handshake);

                Console.WriteLine($"[HANDSHAKE SENT] {peer}");

                var buffer = new byte[4096];

                while (true)
                {
                    int bytesRead = await stream.ReadAsync(buffer);

                    if (bytesRead == 0)
                        break;

                    var messages = reader.Feed(buffer, bytesRead);

                    foreach (var msg in messages)
                    {
                        if (IsHandshake(msg))
                        {
                            Console.WriteLine("[HANDSHAKE RECEIVED]");

                            var interested = Message.BuildInterested();
                            await stream.WriteAsync(interested);

                            Console.WriteLine("[INTERESTED SENT]");

                            continue;
                        }

                        var parsed = PeerMessageParser.Parse(msg);

                        await HandleMessage(parsed, stream, state);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ERROR] {peer} {ex.Message}");
            }
            finally
            {
                client.Close();
            }
        }

        private async Task HandleMessage(PeerMessage message, NetworkStream stream, PeerState state)
        {
            // handshake already handled earlier
            if (message.Id == null)
            {
                Console.WriteLine("Keep alive received");
                return;
            }

            switch (message.Id)
            {
                case 0:
                    ChokeHandler(state);
                    break;

                case 1:
                    await UnchokeHandler(stream, state);
                    break;

                case 2:
                    Console.WriteLine("Peer interested");
                    break;

                case 3:
                    Console.WriteLine("Peer not interested");
                    break;

                case 4:
                    await HaveHandler(message.Payload, stream, state);
                    break;

                case 5:
                    await BitfieldHandler(message.Payload, stream, state);
                    break;

                case 7:
                    await PieceHandler(message.Payload, stream, state);
                    break;

                default:
                    Console.WriteLine($"Unknown message {message.Id}");
                    break;
            }
        }

        private bool IsHandshake(byte[] msg)
        {
            if (msg.Length < 1)
                return false;

            int pstrlen = msg[0];

            if (msg.Length != pstrlen + 49)
                return false;

            string protocol = Encoding.ASCII.GetString(msg, 1, pstrlen);

            return protocol == "BitTorrent protocol";
        }

        private void ChokeHandler(PeerState state)
        {
            state.Choked = true;
            Console.WriteLine("[CHOKE]");
        }

        private async Task UnchokeHandler(NetworkStream stream, PeerState state)
        {
            Console.WriteLine("[UNCHOKE]");
            state.Choked = false;
            await RequestNextPiece(state, stream);
        }

        private async Task BitfieldHandler(object payload, NetworkStream stream, PeerState state)
        {
            Console.WriteLine("[BITFIELD] Received");

            var bitfield = payload as byte[];
            if (bitfield == null) return;

            int totalPieces = ((byte[])_info["pieces"]).Length / 20;

            for (int i = 0; i < totalPieces; i++)
            {
                int byteIndex = i / 8;
                int bitIndex = 7 - (i % 8);

                if (byteIndex >= bitfield.Length)
                    break;

                if ((bitfield[byteIndex] & (1 << bitIndex)) != 0)
                {
                    state.Queue.EnqueuePiece(i);
                }
            }

            Console.WriteLine($"[BITFIELD] Added items to queue");

            if (state.Queue.Length > 0)
            {
                await RequestNextPiece(state, stream);
            }
        }

        private async Task PieceHandler(object payload, NetworkStream stream, PeerState state)
        {
            dynamic p = payload;

            Console.WriteLine($"[PIECE] Index: {p.index}, Begin: {p.begin}");

            var pieceBlock = new PieceBlock(p.index, p.begin, p.block.Length)
            {
                Block = p.block
            };

            _pieces.AddReceived(pieceBlock);

            // Calculate absolute offset
            long pieceLen = Convert.ToInt64(_info["piece length"]);
            long offset = (long)p.index * pieceLen + p.begin;

            // Write to file
            _fileStream.Seek(offset, SeekOrigin.Begin);
            await _fileStream.WriteAsync(p.block, 0, p.block.Length);

            if (_pieces.IsDone())
            {
                Console.WriteLine("DONE!");
                // Note: We'll close the stream in Program.Main
            }
            else
            {
                await RequestNextPiece(state, stream);
            }
        }

        private async Task HaveHandler(object payload, NetworkStream stream, PeerState state)
        {
            if (payload is not byte[] payloadBytes) return;

            int pieceIndex = BinaryPrimitives.ReadInt32BigEndian(payloadBytes);

            bool queueEmpty = state.Queue.Length == 0;
            state.Queue.EnqueuePiece(pieceIndex);

            if (queueEmpty)
            {
                await RequestNextPiece(state, stream);
            }
        }

        private async Task RequestNextPiece(PeerState state, NetworkStream stream)
        {
            if (state.Choked) return;

            while (state.Queue.Length > 0)
            {
                var pieceBlock = state.Queue.Dequeue();

                if (!_pieces.Needed(pieceBlock))
                {
                    continue;
                }

                var request = Message.BuildRequest(pieceBlock.Index, pieceBlock.Begin, pieceBlock.Length);

                await stream.WriteAsync(request);

                _pieces.AddRequested(pieceBlock);
                Console.WriteLine($"[REQUEST] piece {pieceBlock.Index} block {pieceBlock.Begin}");

                break;
            }
        }
    }

    public class PeerState
    {
        public bool Choked { get; set; } = true;
        public DownloadQueue Queue { get; }

        public PeerState(Dictionary<string, object> info)
        {
            Queue = new DownloadQueue(info);
        }
    }
}