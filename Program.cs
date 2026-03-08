using System;
using System.IO;
using MiniTorrent.Bencode;

namespace MiniTorrent
{
    class Program
    {
        static void Main(string[] args)
        {
            var data = File.ReadAllBytes("sample.torrent");

            var parser = new BencodeParser(data);

            var result = parser.Parse();

            Console.WriteLine("Torrent parsed successfully");
        }
    }
}