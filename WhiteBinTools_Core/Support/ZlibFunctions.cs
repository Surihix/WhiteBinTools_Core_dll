using System.IO.Compression;

namespace WhiteBinTools_Core.Support
{
    internal class ZlibFunctions
    {
        public static byte[] ZlibDecompressBuffer(byte[] cmpData)
        {
            var dcmpData = Array.Empty<byte>();

            using (var cmpStream = new MemoryStream())
            {
                cmpStream.Seek(0, SeekOrigin.Begin);
                cmpStream.Write(cmpData, 0, cmpData.Length);
                cmpStream.Seek(0, SeekOrigin.Begin);

                using (var dcmpStream = new MemoryStream())
                {
                    using (var deflateStream = new ZLibStream(cmpStream, CompressionMode.Decompress, true))
                    {
                        deflateStream.CopyTo(dcmpStream);
                    }

                    dcmpData = dcmpStream.ToArray();
                }
            }

            return dcmpData;
        }

        public static byte[] ZlibCompressBuffer(byte[] dataToCmp)
        {
            var compressedDataBuffer = Array.Empty<byte>();

            using (var zlibDataStream = new MemoryStream())
            {
                using (var compressor = new ZLibStream(zlibDataStream, CompressionLevel.SmallestSize, true))
                {
                    compressor.Write(dataToCmp);
                }

                compressedDataBuffer = new byte[zlibDataStream.Length];
                zlibDataStream.Seek(0, SeekOrigin.Begin);
                zlibDataStream.Read(compressedDataBuffer, 0, compressedDataBuffer.Length);
            }

            return compressedDataBuffer;
        }
    }
}