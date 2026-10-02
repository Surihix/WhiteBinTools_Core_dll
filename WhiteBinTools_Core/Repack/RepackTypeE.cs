using System.Text.Json;
using WhiteBinTools_Core.Filelist;
using WhiteBinTools_Core.Support;
using WhiteBinTools_Core.Support.Structures;
using WhiteBinTools_Core_dll.Support;
using static WhiteBinTools_Core.Support.Enumerators;

namespace WhiteBinTools_Core.Repack
{
    public class RepackTypeE
    {
        public static void RepackJsonFilelist(GameCode gameCode, string jsonFile, bool bckup)
        {
            var newFilelistFileName = $"{Path.GetFileNameWithoutExtension(jsonFile)}";
            var newFilelistFile = Path.Combine(Path.GetDirectoryName(jsonFile), newFilelistFileName);

            if (bckup)
            {
                WhiteBinToolsLogger.WriteLog("");
                WhiteBinToolsLogger.WriteLog("Backing up filelist bin file....");
                WhiteBinToolsLogger.WriteLog("");

                SharedFunctions.IfFileExistsDel($"{newFilelistFile}.bak");
                File.Move(newFilelistFile, $"{newFilelistFile}.bak");
            }

            WhiteBinToolsLogger.WriteLog("");
            WhiteBinToolsLogger.WriteLog("Parsing json file....");

            var jsonData = File.ReadAllBytes(jsonFile);

            var options = new JsonReaderOptions
            {
                AllowTrailingCommas = true,
                CommentHandling = JsonCommentHandling.Skip
            };

            var jsonReader = new Utf8JsonReader(jsonData, options);
            _ = jsonReader.Read();

            var filelistHeader = new FilelistHeader();
            var filelistCryptHeader = new FilelistCryptHeader();

            if (gameCode == GameCode.ff132)
            {
                // Determine encryption status
                CheckJSONProperty(ref jsonReader, TokenTypes.Bool, "encrypted");
                filelistCryptHeader.HasCryptHeader = jsonReader.GetBoolean();

                if (filelistCryptHeader.HasCryptHeader)
                {
                    CheckJSONProperty(ref jsonReader, TokenTypes.Number, "seedA");
                    var seedA = jsonReader.GetUInt64();

                    CheckJSONProperty(ref jsonReader, TokenTypes.Number, "seedB");
                    var seedB = jsonReader.GetUInt64();

                    filelistCryptHeader.MD5Hash = new byte[16];
                    Array.Copy(BitConverter.GetBytes(seedA), 0, filelistCryptHeader.MD5Hash, 0, 8);
                    Array.Copy(BitConverter.GetBytes(seedB), 0, filelistCryptHeader.MD5Hash, 8, 8);

                    CheckJSONProperty(ref jsonReader, TokenTypes.Number, "encryptionTag(DO_NOT_CHANGE)");
                    filelistCryptHeader.EncryptionTag = jsonReader.GetUInt32();
                }
            }

            CheckJSONProperty(ref jsonReader, TokenTypes.Number, "fileCount");
            filelistHeader.FileCount = jsonReader.GetUInt32();

            CheckJSONProperty(ref jsonReader, TokenTypes.Number, "chunkCount");
            filelistHeader.ChunkCount = jsonReader.GetInt32();

            CheckJSONProperty(ref jsonReader, TokenTypes.Object, "data");

            WhiteBinToolsLogger.WriteLog("TotalChunks: " + filelistHeader.ChunkCount);
            WhiteBinToolsLogger.WriteLog("No of files: " + filelistHeader.FileCount);
            WhiteBinToolsLogger.WriteLog("");

            // Begin building the filelist
            FilelistEntryV1[] newEntryV1Table = Array.Empty<FilelistEntryV1>();
            FilelistEntryV2[] newEntryV2Table = Array.Empty<FilelistEntryV2>();

            if (gameCode == GameCode.ff131 || gameCode == GameCode.dirge)
            {
                newEntryV1Table = new FilelistEntryV1[filelistHeader.FileCount];
            }
            else
            {
                newEntryV2Table = new FilelistEntryV2[filelistHeader.FileCount];
            }

            var fileInfoStringPackTable = new FileInfoStringPack[filelistHeader.FileCount];

            WhiteBinToolsLogger.WriteLog("Parsing filepaths....");

            // Process each path in chunks
            var currentEntryPropertyValue = string.Empty;
            var fileIndex = 0;

            for (int i = 0; i < filelistHeader.ChunkCount; i++)
            {
                var currentChunk = $"Chunk_{i}";
                CheckJSONProperty(ref jsonReader, TokenTypes.Array, currentChunk);

                while (true)
                {
                    _ = jsonReader.Read();

                    // Determine how to end processing the current chunk
                    if (jsonReader.TokenType == JsonTokenType.EndArray)
                    {
                        break;
                    }

                    // Process entry
                    CheckJSONProperty(ref jsonReader, TokenTypes.Number, "fileCode");

                    if (gameCode == GameCode.ff131 || gameCode == GameCode.dirge)
                    {
                        var filelistEntryV1 = new FilelistEntryV1
                        {
                            FileCode = jsonReader.GetUInt32(),
                            ChunkID = (ushort)i
                        };

                        newEntryV1Table[fileIndex] = filelistEntryV1;
                    }
                    else
                    {
                        var filelistEntryV2 = new FilelistEntryV2()
                        {
                            FileCode = jsonReader.GetUInt32(),
                            ChunkID = (ushort)i
                        };

                        CheckJSONProperty(ref jsonReader, TokenTypes.Number, "fileTypeID");
                        filelistEntryV2.FileTypeID = jsonReader.GetByte();

                        newEntryV2Table[fileIndex] = filelistEntryV2;
                    }

                    CheckJSONProperty(ref jsonReader, TokenTypes.String, "fileInfo");
                    var whiteFileInfoString = jsonReader.GetString();

                    fileInfoStringPackTable[fileIndex] = new FileInfoStringPack() { ChunkID = (ushort)i, FileInfoString = $"{whiteFileInfoString}\0" };
                    fileIndex++;

                    _ = jsonReader.Read();
                }
            }

            WhiteBinToolsLogger.WriteLog("");
            WhiteBinToolsLogger.WriteLog("Building filelist....");
            FilelistBuilder.BuildFilelist(filelistCryptHeader, filelistHeader, gameCode, newEntryV1Table, newEntryV2Table, fileInfoStringPackTable, newFilelistFile);

            if (filelistCryptHeader.HasCryptHeader)
            {
                FilelistCrypto.EncryptProcess(newFilelistFile);
            }

            WhiteBinToolsLogger.WriteLog("");
            WhiteBinToolsLogger.WriteLog("");
            WhiteBinToolsLogger.WriteLog($"Finished repacking JSON data to \"{Path.GetFileName(newFilelistFileName)}\"");
        }


        private enum TokenTypes
        {
            Array,
            Bool,
            Number,
            Object,
            PropertyName,
            String
        }


        private static void CheckJSONProperty(ref Utf8JsonReader jsonReader, TokenTypes tokenType, string propertyName)
        {
            CheckTokenType(TokenTypes.PropertyName, ref jsonReader, propertyName);

            if (jsonReader.GetString() != propertyName)
            {
                SharedFunctions.ErrorExit($"Missing {propertyName} property at expected position");
            }

            CheckTokenType(tokenType, ref jsonReader, propertyName);
        }


        private static void CheckTokenType(TokenTypes tokenType, ref Utf8JsonReader jsonReader, string property)
        {
            _ = jsonReader.Read();

            switch (tokenType)
            {
                case TokenTypes.Array:
                    if (jsonReader.TokenType != JsonTokenType.StartArray)
                    {
                        SharedFunctions.ErrorExit($"Specified {property} property's value is not a number");
                    }
                    break;

                case TokenTypes.Bool:
                    if (jsonReader.TokenType != JsonTokenType.True)
                    {
                        if (jsonReader.TokenType != JsonTokenType.False)
                        {
                            SharedFunctions.ErrorExit($"Specified {property} property's value is not a boolean");
                        }
                    }
                    break;

                case TokenTypes.Number:
                    if (jsonReader.TokenType != JsonTokenType.Number)
                    {
                        SharedFunctions.ErrorExit($"Specified {property} property's value is not a number");
                    }
                    break;

                case TokenTypes.Object:
                    if (jsonReader.TokenType != JsonTokenType.StartObject)
                    {
                        SharedFunctions.ErrorExit($"Specified {property} property's value is not a start object");
                    }
                    break;

                case TokenTypes.PropertyName:
                    if (jsonReader.TokenType != JsonTokenType.PropertyName)
                    {
                        SharedFunctions.ErrorExit($"{property} type is not a valid PropertyName");
                    }
                    break;

                case TokenTypes.String:
                    if (jsonReader.TokenType != JsonTokenType.String)
                    {
                        SharedFunctions.ErrorExit($"Specified {property} property's value is not a string");
                    }
                    break;
            }
        }
    }
}