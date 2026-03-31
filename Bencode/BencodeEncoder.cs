using System.Text;
using System.Collections;
using System.Collections.Generic;

namespace MiniTorrent.Bencode
{
    public static class BencodeEncoder
    {
        public static byte[] Encode(object obj)
        {
            if (obj is string s)
                return Encoding.UTF8.GetBytes($"{s.Length}:{s}");

            if (obj is byte[] b)
                return Encoding.UTF8.GetBytes($"{b.Length}:")
                    .Concat(b).ToArray();

            if (obj is long l)
                return Encoding.UTF8.GetBytes($"i{l}e");

            if (obj is int i)
                return Encoding.UTF8.GetBytes($"i{i}e");

            if (obj is List<object> list)
            {
                var result = new List<byte>();
                result.Add((byte)'l');

                foreach (var item in list)
                    result.AddRange(Encode(item));

                result.Add((byte)'e');
                return result.ToArray();
            }

            if (obj is Dictionary<string, object> dict)
            {
                var result = new List<byte>();
                result.Add((byte)'d');

                foreach (var kv in dict)
                {
                    result.AddRange(Encode(kv.Key));
                    result.AddRange(Encode(kv.Value));
                }

                result.Add((byte)'e');
                return result.ToArray();
            }

            throw new Exception("Unsupported type");
        }
    }
}