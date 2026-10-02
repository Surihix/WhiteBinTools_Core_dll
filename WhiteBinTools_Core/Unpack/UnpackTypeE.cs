using System.Text.Json;
using WhiteBinTools_Core.Filelist;
using WhiteBinTools_Core.Support;
using WhiteBinTools_Core_dll.Support;
using WhiteBinTools_Core_dll.Support.Structures;
using static WhiteBinTools_Core.Support.Enumerators;

namespace WhiteBinTools_Core.Unpack
{
    public class UnpackTypeE
    {
        public static void UnpackFilelistJson(GameCode gameCode, string filelistFile)
        {
            var filelistLoadData = FilelistLoader.LoadFilelist(gameCode, filelistFile);

            var filelistCryptHeader = filelistLoadData.FilelistCryptHeader;
            var filelistHeader = filelistLoadData.FilelistHeader;
            var filelistEntryV1Table = filelistLoadData.FilelistEntryV1Table;
            var filelistEntryV2Table = filelistLoadData.FilelistEntryV2Table;
            var filelistChunks = filelistLoadData.FilelistChunks;

            var outJsonFile = $"{filelistFile}.json";

            SharedFunctions.IfFileExistsDel(outJsonFile);

            // Write all file paths strings
            // to a json file
            using (var jsonStream = new MemoryStream())
            {
                using (var jsonWriter = new Utf8JsonWriter(jsonStream, new JsonWriterOptions { Indented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
                {
                    jsonWriter.WriteStartObject();

                    if (gameCode == GameCode.ff132)
                    {
                        jsonWriter.WriteBoolean("encrypted", filelistCryptHeader.HasCryptHeader);

                        if (filelistCryptHeader.HasCryptHeader)
                        {
                            var seedA = BitConverter.ToUInt64(filelistCryptHeader.MD5Hash, 0);
                            var seedB = BitConverter.ToUInt64(filelistCryptHeader.MD5Hash, 8);

                            jsonWriter.WriteNumber("seedA", seedA);
                            jsonWriter.WriteNumber("seedB", seedB);
                            jsonWriter.WriteNumber("encryptionTag(DO_NOT_CHANGE)", filelistCryptHeader.EncryptionTag);
                        }
                    }

                    jsonWriter.WriteNumber("fileCount", filelistHeader.FileCount);
                    jsonWriter.WriteNumber("chunkCount", filelistHeader.ChunkCount);
                    jsonWriter.WriteStartObject("data");

                    var fileInfoEntryV1Table = new FileInfoEntryV1Json[filelistHeader.FileCount];
                    var fileInfoEntryV2Table = new FileInfoEntryV2Json[filelistHeader.FileCount];

                    for (int i = 0; i < filelistHeader.FileCount; i++)
                    {
                        string whiteFileInfoString;
                        ushort currentChunkID;

                        if (gameCode == GameCode.ff131 || gameCode == GameCode.dirge)
                        {
                            var filelistEntryV1 = filelistEntryV1Table[i];
                            whiteFileInfoString = FilelistLoader.GetWhiteFileInfoString(filelistEntryV1.FileInfoPos, filelistChunks, filelistEntryV1.ChunkID);
                            currentChunkID = filelistEntryV1.ChunkID;

                            fileInfoEntryV1Table[i] = new FileInfoEntryV1Json() { ChunkID = currentChunkID, FileCode = filelistEntryV1.FileCode, FileInfoString = whiteFileInfoString };
                        }
                        else
                        {
                            var filelistEntryV2 = filelistEntryV2Table[i];
                            whiteFileInfoString = FilelistLoader.GetWhiteFileInfoString(filelistEntryV2.FileInfoPos, filelistChunks, filelistEntryV2.ChunkID);
                            currentChunkID = filelistEntryV2.ChunkID;

                            fileInfoEntryV2Table[i] = new FileInfoEntryV2Json() { ChunkID = currentChunkID, FileCode = filelistEntryV2.FileCode, FileTypeID = filelistEntryV2.FileTypeID, FileInfoString = whiteFileInfoString };
                        }
                    }

                    for (int i = 0; i < filelistHeader.ChunkCount; i++)
                    {
                        jsonWriter.WriteStartArray($"Chunk_{i}");

                        for (int j = 0; j < filelistHeader.FileCount; j++)
                        {
                            if (gameCode == GameCode.dirge || gameCode == GameCode.ff131)
                            {
                                if (fileInfoEntryV1Table[j].ChunkID == i)
                                {
                                    jsonWriter.WriteStartObject();
                                    jsonWriter.WriteNumber("fileCode", fileInfoEntryV1Table[j].FileCode);
                                    jsonWriter.WriteString("fileInfo", fileInfoEntryV1Table[j].FileInfoString);
                                    jsonWriter.WriteEndObject();
                                }
                            }
                            else
                            {
                                if (fileInfoEntryV2Table[j].ChunkID == i)
                                {
                                    jsonWriter.WriteStartObject();
                                    jsonWriter.WriteNumber("fileCode", fileInfoEntryV2Table[j].FileCode);
                                    jsonWriter.WriteNumber("fileTypeID", fileInfoEntryV2Table[j].FileTypeID);
                                    jsonWriter.WriteString("fileInfo", fileInfoEntryV2Table[j].FileInfoString);
                                    jsonWriter.WriteEndObject();
                                }
                            }
                        }

                        jsonWriter.WriteEndArray();
                    }

                    jsonWriter.WriteEndObject();
                    jsonWriter.WriteEndObject();
                }

                jsonStream.Seek(0, SeekOrigin.Begin);
                File.WriteAllBytes(outJsonFile, jsonStream.ToArray());
            }

            WhiteBinToolsLogger.WriteLog("");
            WhiteBinToolsLogger.WriteLog("");
            WhiteBinToolsLogger.WriteLog($"Finished writing filelist data to \"{Path.GetFileName(outJsonFile)}\"");
        }
    }
}