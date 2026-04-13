using System;
using System.IO;
using MiniTorrent.Bencode;
using System.Text;
using System.Security.Cryptography;
using System.Collections.Generic;
using System.Net;

namespace MiniTorrent
{
    class Program
    {
        static async Task Main(string[] args)
        {
            if (args.Length == 0)
            {
                Console.WriteLine("Usage: dotnet run -- <torrent-file-path>");
                return;
            }

            string torrentFilePath = args[0];

            if (!File.Exists(torrentFilePath))
            {
                Console.WriteLine($"Error: File not found: {torrentFilePath}");
                return;
            }

            var data = File.ReadAllBytes(torrentFilePath);

            var parser = new BencodeParser(data);

            var result = parser.Parse() as Dictionary<string, object>;

            Console.WriteLine("Torrent parsed!");

            // ---- tracker url ----
            var announceBytes = (byte[])result["announce"];
            string trackerUrl = Encoding.UTF8.GetString(announceBytes);
            // string trackerUrl = "udp://tracker.opentrackr.org:1337/announce";

            Console.WriteLine("Tracker: " + trackerUrl);

            var uri = new Uri(trackerUrl);

            string trackerHost = uri.Host;
            int trackerPort = uri.Port;

            // ---- info dictionary ----
            var infoDict = (Dictionary<string, object>)result["info"];

            foreach (var key in infoDict.Keys)
            {
                Console.WriteLine(key);
            }

            // re-bencode info dictionary
            var infoBytes = BencodeEncoder.Encode(infoDict);

            // compute SHA1 info_hash
            byte[] infoHash;
            using (var sha1 = SHA1.Create())
            {
                infoHash = sha1.ComputeHash(infoBytes);
            }

            // ---- torrent size ----
            long length;

            if (infoDict.ContainsKey("length"))
            {
                // single-file torrent
                length = Convert.ToInt64(infoDict["length"]);
            }
            else
            {
                // multi-file torrent
                length = 0;

                var files = (List<object>)infoDict["files"];

                foreach (Dictionary<string, object> file in files)
                {
                    length += Convert.ToInt64(file["length"]);
                }
            }

            Console.WriteLine("Torrent size: " + length);

            // ---- call tracker client ----
            var trackerClient = new TrackerClient();

            List<IPEndPoint> peers =
                await trackerClient.GetPeers(trackerUrl, infoHash, length);

            Console.WriteLine("Peers received:");

            foreach (var peer in peers)
            {
                Console.WriteLine(peer);
            }

            // ---- start downloader ----
            Console.WriteLine("\nStarting peer downloads...\n");

            string fileName = Encoding.UTF8.GetString((byte[])infoDict["name"]);
            using var fileStream = new FileStream(fileName, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.ReadWrite, 4096, true);
            
            // Set file size
            fileStream.SetLength(length);

            var downloader = new Downloader(infoHash, infoDict, fileStream);

            await downloader.DownloadFromPeers(peers);
        }
    }
}