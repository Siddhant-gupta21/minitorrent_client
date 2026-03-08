namespace MiniTorrent.Bencode
{
    public class BencodeParser
    {
        private byte[] data;
        private int index;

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
            throw new NotImplementedException();
        }
    }
}