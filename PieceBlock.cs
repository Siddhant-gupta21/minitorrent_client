namespace MiniTorrent
{
    public class PieceBlock
    {
        public int Index { get; set; }
        public int Begin { get; set; }
        public int Length { get; set; }
        public byte[]? Block { get; set; }

        public PieceBlock() { }

        public PieceBlock(int index, int begin, int length)
        {
            Index = index;
            Begin = begin;
            Length = length;
        }
    }
}
