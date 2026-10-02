namespace WhiteBinTools_Core.Support.Structures
{
    public class FilelistHeader
    {
        public uint ChunkInfoTableOffset;
        public uint ChunkDataStartOffset;
        public uint FileCount;
        public int ChunkCount;
    }
}