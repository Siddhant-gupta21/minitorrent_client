using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using System.Buffers.Binary;
using System.Text;
using MiniTorrent.Bencode;

public class TrackerClient
{
    public async Task<List<IPEndPoint>> GetPeers(string trackerUrl, byte[] infoHash, long left)
    {
        var uri = new Uri(trackerUrl);

        if (uri.Scheme == "udp")
        {
            return await GetPeersUdp(uri.Host, uri.Port, infoHash, left);
        }
        else if (uri.Scheme == "http" || uri.Scheme == "https")
        {
            return await GetPeersHttp(uri, infoHash, left);
        }
        else
        {
            throw new Exception("Unsupported tracker protocol");
        }
    }

    private async Task<List<IPEndPoint>> GetPeersUdp(string trackerHost, int trackerPort, byte[] infoHash, long left)
    {
        Console.WriteLine($"[DEBUG] UDP tracker {trackerHost}:{trackerPort}");

        using var socket = new UdpClient();

        var connReq = BuildConnectRequest();
        await socket.SendAsync(connReq, connReq.Length, trackerHost, trackerPort);

        var connectResp = await socket.ReceiveAsync();
        long connectionId = ParseConnectResponse(connectResp.Buffer);

        var announceReq = BuildAnnounceRequest(connectionId, infoHash, left);
        await socket.SendAsync(announceReq, announceReq.Length, trackerHost, trackerPort);

        var announceResp = await socket.ReceiveAsync();

        return ParseAnnounceResponse(announceResp.Buffer);
    }

    private async Task<List<IPEndPoint>> GetPeersHttp(Uri trackerUri, byte[] infoHash, long left)
    {
        Console.WriteLine($"[DEBUG] HTTP tracker {trackerUri}");

        string infoHashEncoded = UrlEncode(infoHash);
        string peerId = "-MT0001-123456789012"; // 20 bytes

        string url =
            $"{trackerUri}?info_hash={infoHashEncoded}" +
            $"&peer_id={peerId}" +
            $"&port=6881" +
            $"&uploaded=0" +
            $"&downloaded=0" +
            $"&left={left}" +
            $"&compact=1";

        Console.WriteLine("[DEBUG] Tracker request:");
        Console.WriteLine(url);

        using var http = new HttpClient();
        var respBytes = await http.GetByteArrayAsync(url);

        Console.WriteLine($"[DEBUG] Tracker response {respBytes.Length} bytes");

        var parser = new BencodeParser(respBytes);
        var dict = (Dictionary<string, object>)parser.Parse();

        return ParseHttpPeers(dict);
    }

    string UrlEncode(byte[] data)
    {
        var sb = new StringBuilder();

        foreach (byte b in data)
            sb.Append($"%{b:X2}");

        return sb.ToString();
    }

    private List<IPEndPoint> ParseHttpPeers(Dictionary<string, object> dict)
    {
        var peers = new List<IPEndPoint>();

        if (!dict.ContainsKey("peers"))
            return peers;

        var peerObj = dict["peers"];

        // -------- COMPACT FORMAT (byte[])
        if (peerObj is byte[] peerBytes)
        {
            for (int i = 0; i < peerBytes.Length; i += 6)
            {
                var ip = new IPAddress(new byte[]
                {
                    peerBytes[i],
                    peerBytes[i + 1],
                    peerBytes[i + 2],
                    peerBytes[i + 3]
                });

                int port = (peerBytes[i + 4] << 8) | peerBytes[i + 5];

                peers.Add(new IPEndPoint(ip, port));
            }
        }

        // -------- DICTIONARY FORMAT (List<object>)
        else if (peerObj is List<object> peerList)
        {
            foreach (Dictionary<string, object> peer in peerList)
            {
                string ipStr = Encoding.UTF8.GetString((byte[])peer["ip"]);
                int port = Convert.ToInt32(peer["port"]);

                peers.Add(new IPEndPoint(IPAddress.Parse(ipStr), port));
            }
        }

        Console.WriteLine($"[DEBUG] Parsed {peers.Count} HTTP peers");

        return peers;
    }

    byte[] BuildConnectRequest()
    {
        byte[] buffer = new byte[16];

        long connectionId = 0x41727101980;
        int action = 0;
        int transactionId = Random.Shared.Next();

        WriteInt64(buffer, 0, connectionId);
        WriteInt32(buffer, 8, action);
        WriteInt32(buffer, 12, transactionId);

        return buffer;
    }

    void WriteInt64(byte[] buffer, int offset, long value)
    {
        BinaryPrimitives.WriteInt64BigEndian(buffer.AsSpan(offset, 8), value);
    }

    void WriteInt32(byte[] buffer, int offset, int value)
    {
        BinaryPrimitives.WriteInt32BigEndian(buffer.AsSpan(offset, 4), value);
    }

    long ParseConnectResponse(byte[] resp)
    {
        // action = first 4 bytes
        int action = BinaryPrimitives.ReadInt32BigEndian(resp.AsSpan(0,4));

        // transaction id = next 4 bytes
        int transactionId = BinaryPrimitives.ReadInt32BigEndian(resp.AsSpan(4,4));

        // connection id = next 8 bytes
        long connectionId = BinaryPrimitives.ReadInt64BigEndian(resp.AsSpan(8,8));

        return connectionId;
    }

    byte[] BuildAnnounceRequest(long connectionId, byte[] infoHash, long left)
    {
        byte[] buffer = new byte[98];

        int transactionId = Random.Shared.Next();

        // connection_id (8 bytes)
        BinaryPrimitives.WriteInt64BigEndian(buffer.AsSpan(0, 8), connectionId);

        // action = 1 (announce)
        BinaryPrimitives.WriteInt32BigEndian(buffer.AsSpan(8, 4), 1);

        // transaction_id
        BinaryPrimitives.WriteInt32BigEndian(buffer.AsSpan(12, 4), transactionId);

        // info_hash (20 bytes)
        infoHash.CopyTo(buffer.AsSpan(16, 20));

        // peer_id (20 bytes)
        byte[] peerId = Encoding.ASCII.GetBytes("-CS0001-123456789012");
        peerId.CopyTo(buffer.AsSpan(36, 20));

        // downloaded
        BinaryPrimitives.WriteInt64BigEndian(buffer.AsSpan(56, 8), 0);

        // left (bytes remaining)
        BinaryPrimitives.WriteInt64BigEndian(buffer.AsSpan(64, 8), left);

        // uploaded
        BinaryPrimitives.WriteInt64BigEndian(buffer.AsSpan(72, 8), 0);

        // event (2 = started)
        BinaryPrimitives.WriteInt32BigEndian(buffer.AsSpan(80, 4), 2);

        // IP address (0 = default)
        BinaryPrimitives.WriteInt32BigEndian(buffer.AsSpan(84, 4), 0);

        // key (random)
        BinaryPrimitives.WriteInt32BigEndian(buffer.AsSpan(88, 4), Random.Shared.Next());

        // num_want (-1 = default number of peers)
        BinaryPrimitives.WriteInt32BigEndian(buffer.AsSpan(92, 4), -1);

        // port
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(96, 2), 6881);

        return buffer;
    }

    List<IPEndPoint> ParseAnnounceResponse(byte[] resp)
    {
        List<IPEndPoint> peers = new List<IPEndPoint>();

        // action
        int action = BinaryPrimitives.ReadInt32BigEndian(resp.AsSpan(0, 4));

        // transaction id
        int transactionId = BinaryPrimitives.ReadInt32BigEndian(resp.AsSpan(4, 4));

        // interval (seconds before next announce)
        int interval = BinaryPrimitives.ReadInt32BigEndian(resp.AsSpan(8, 4));

        // leechers
        int leechers = BinaryPrimitives.ReadInt32BigEndian(resp.AsSpan(12, 4));

        // seeders
        int seeders = BinaryPrimitives.ReadInt32BigEndian(resp.AsSpan(16, 4));

        // peers start at byte 20
        for (int i = 20; i < resp.Length; i += 6)
        {
            byte[] ipBytes = resp.AsSpan(i, 4).ToArray();
            int port = BinaryPrimitives.ReadUInt16BigEndian(resp.AsSpan(i + 4, 2));

            var ip = new IPAddress(ipBytes);

            peers.Add(new IPEndPoint(ip, port));
        }

        return peers;
    }
}