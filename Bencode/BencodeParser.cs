using System;
using System.Collections.Generic;
using System.Text;

namespace MiniTorrent.Bencode
{
    public class BencodeParser
    {
        private readonly byte[] data;
        private int index = 0;

        public BencodeParser(byte[] data)
        {
            this.data = data;
        }

        public object Parse()
        {
            return ParseNext();
        }

        private object ParseNext()
        {
            char c = (char)data[index];

            if (c == 'i') return ParseInteger();
            if (c == 'l') return ParseList();
            if (c == 'd') return ParseDictionary();
            if (char.IsDigit(c)) return ParseString();

            throw new Exception($"Invalid Bencode format at index {index}");
        }

        private long ParseInteger()
        {
            index++; // skip 'i'
            int start = index;

            while ((char)data[index] != 'e')
                index++;

            string number = Encoding.ASCII.GetString(data, start, index - start);

            index++; // skip 'e'

            return long.Parse(number);
        }

        private byte[] ParseString()
        {
            int start = index;

            while ((char)data[index] != ':')
                index++;

            string lengthStr = Encoding.ASCII.GetString(data, start, index - start);
            int length = int.Parse(lengthStr);

            index++; // skip ':'

            byte[] value = new byte[length];
            Array.Copy(data, index, value, 0, length);

            index += length;

            return value;
        }

        private List<object> ParseList()
        {
            index++; // skip 'l'

            var list = new List<object>();

            while ((char)data[index] != 'e')
            {
                list.Add(ParseNext());
            }

            index++; // skip 'e'

            return list;
        }

        private Dictionary<string, object> ParseDictionary()
        {
            index++; // skip 'd'

            var dict = new Dictionary<string, object>();

            while ((char)data[index] != 'e')
            {
                var keyBytes = ParseString();
                string key = Encoding.UTF8.GetString(keyBytes);

                object value = ParseNext();

                dict[key] = value;
            }

            index++; // skip 'e'

            return dict;
        }
    }
}