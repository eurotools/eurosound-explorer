using MusX.Objects;
using System;
using System.Collections.Generic;
using System.IO;

namespace MusX.Readers
{
    //-------------------------------------------------------------------------------------------------------------------------------
    //-------------------------------------------------------------------------------------------------------------------------------
    //-------------------------------------------------------------------------------------------------------------------------------
    public class StreamBankReaderOld : StreamBankReader
    {
        //-------------------------------------------------------------------------------------------------------------------------------
        internal void ReadStreamFile(string filePath, StreambankHeader headerData, List<StreamSample> StreamFileDictionaryData)
        {
            using (BinaryReader binaryReader = new BinaryReader(File.Open(filePath, FileMode.Open, FileAccess.Read, FileShare.Read)))
            {
                if (TryReadCompactV201StreamTable(binaryReader, filePath, headerData, StreamFileDictionaryData))
                    return;

                //Read Section 1
                uint[] storedElements = new uint[headerData.FileLength1 / 4];

                //Go to section
                binaryReader.BaseStream.Seek(headerData.FileStart1, SeekOrigin.Begin);

                //Read Offsets
                for (int i = 0; i < storedElements.Length; i++)
                {
                    storedElements[i] = BytesFunctions.FlipData(binaryReader.ReadUInt32(), headerData.IsBigEndian);
                }

                //Read Section 2
                for (int i = 0; i < storedElements.Length; i++)
                {
                    binaryReader.BaseStream.Seek(headerData.FileStart2 + storedElements[i], SeekOrigin.Begin);
                    StreamSample StreamSoundToAdd = new StreamSample
                    {
                        BlockPosition = storedElements[i],
                        MarkerSize = BytesFunctions.FlipData(binaryReader.ReadUInt32(), headerData.IsBigEndian),
                        AudioOffset = BytesFunctions.FlipData(binaryReader.ReadUInt32(), headerData.IsBigEndian),
                        AudioSize = BytesFunctions.FlipData(binaryReader.ReadUInt32(), headerData.IsBigEndian),
                        StartMarkersCount = BytesFunctions.FlipData(binaryReader.ReadUInt32(), headerData.IsBigEndian),
                        MarkersCount = BytesFunctions.FlipData(binaryReader.ReadUInt32(), headerData.IsBigEndian),
                        StartMarkerOffset = BytesFunctions.FlipData(binaryReader.ReadUInt32(), headerData.IsBigEndian),
                        MarkerOffset = BytesFunctions.FlipData(binaryReader.ReadUInt32(), headerData.IsBigEndian),
                        BaseVolume = BytesFunctions.FlipData(binaryReader.ReadUInt32(), headerData.IsBigEndian)
                    };

                    //Stream marker start data
                    StreamSoundToAdd.StartMarkers = new StartMarker[StreamSoundToAdd.StartMarkersCount];
                    for (int j = 0; j < StreamSoundToAdd.StartMarkersCount; j++)
                    {
                        StartMarker StartMarker = EuroSoundMarkerReader.ReadOldStartMarker(binaryReader, headerData);
                        EuroSoundMarkerReader.ConvertMarkerOffsets(StartMarker, headerData, EuroSoundBankType.StreamBank, 1);
                        //Add marker
                        StreamSoundToAdd.StartMarkers[j] = StartMarker;
                    }

                    //Stream marker data 
                    StreamSoundToAdd.Markers = new Marker[StreamSoundToAdd.MarkersCount];
                    for (int k = 0; k < StreamSoundToAdd.MarkersCount; k++)
                    {
                        Marker DataMarker = EuroSoundMarkerReader.ReadOldMarker(binaryReader, headerData);
                        EuroSoundMarkerReader.ConvertMarkerOffsets(DataMarker, headerData, EuroSoundBankType.StreamBank, 1);
                        //Add marker
                        StreamSoundToAdd.Markers[k] = DataMarker;
                    }

                    //Read Audio Data
                    EuroSoundAudioCodec codec = EuroSoundCodecMatrix.GetCodec(headerData.FileVersion, headerData.Platform, EuroSoundBankType.StreamBank);
                    StreamSoundToAdd.AudioReference = new AudioDataReference
                    {
                        FilePath = filePath,
                        Offset = headerData.FileStart2 + StreamSoundToAdd.AudioOffset,
                        Size = StreamSoundToAdd.AudioSize,
                        Codec = codec,
                        Frequency = 0,
                        Channels = 1
                    };

                    //Add Sound to Dictionary
                    StreamFileDictionaryData.Add(StreamSoundToAdd);
                }
                binaryReader.Close();
            }
        }

        private static bool TryReadCompactV201StreamTable(BinaryReader reader, string filePath, StreambankHeader headerData, List<StreamSample> samples)
        {
            if (headerData.FileVersion != 201 || headerData.FileLength1 == 0 || (headerData.FileLength1 % 16) != 0)
                return false;

            long tableEnd = (long)headerData.FileStart1 + headerData.FileLength1;
            long dataEnd = (long)headerData.FileStart2 + headerData.FileLength2;
            if (tableEnd > reader.BaseStream.Length || dataEnd > reader.BaseStream.Length) return false;

            // Demo-era v201 banks store {marker offset, marker size, audio offset,
            // audio size} directly in section 1. Validate the first marker block
            // so a regular v201 offset table cannot be mistaken for this layout.
            reader.BaseStream.Seek(headerData.FileStart1, SeekOrigin.Begin);
            uint firstMarkerOffset = BytesFunctions.FlipData(reader.ReadUInt32(), headerData.IsBigEndian);
            uint firstMarkerSize = BytesFunctions.FlipData(reader.ReadUInt32(), headerData.IsBigEndian);
            reader.ReadUInt32();
            reader.ReadUInt32();
            if (!IsCompactMarkerBlock(reader, headerData, firstMarkerOffset, firstMarkerSize)) return false;

            int entryCount = checked((int)(headerData.FileLength1 / 16));
            EuroSoundAudioCodec codec = EuroSoundCodecMatrix.GetCodec(headerData.FileVersion, headerData.Platform, EuroSoundBankType.StreamBank);
            for (int index = 0; index < entryCount; index++)
            {
                reader.BaseStream.Seek(headerData.FileStart1 + index * 16L, SeekOrigin.Begin);
                uint markerOffset = BytesFunctions.FlipData(reader.ReadUInt32(), headerData.IsBigEndian);
                uint markerSize = BytesFunctions.FlipData(reader.ReadUInt32(), headerData.IsBigEndian);
                uint audioOffset = BytesFunctions.FlipData(reader.ReadUInt32(), headerData.IsBigEndian);
                uint audioSize = BytesFunctions.FlipData(reader.ReadUInt32(), headerData.IsBigEndian);
                if (!IsCompactMarkerBlock(reader, headerData, markerOffset, markerSize) ||
                    audioOffset > headerData.FileLength2 || audioSize > headerData.FileLength2 - audioOffset)
                    throw new InvalidDataException("Invalid compact v201 stream entry.");

                reader.BaseStream.Seek(headerData.FileStart2 + markerOffset, SeekOrigin.Begin);
                StreamSample sample = new StreamSample
                {
                    BlockPosition = markerOffset,
                    MarkerOffset = markerOffset,
                    MarkerSize = markerSize,
                    AudioOffset = audioOffset,
                    AudioSize = audioSize,
                    StartMarkersCount = BytesFunctions.FlipData(reader.ReadUInt32(), headerData.IsBigEndian),
                    MarkersCount = BytesFunctions.FlipData(reader.ReadUInt32(), headerData.IsBigEndian),
                    StartMarkerOffset = BytesFunctions.FlipData(reader.ReadUInt32(), headerData.IsBigEndian)
                };
                reader.ReadUInt32(); // marker-array offset
                sample.BaseVolume = BytesFunctions.FlipData(reader.ReadUInt32(), headerData.IsBigEndian);

                sample.StartMarkers = new StartMarker[sample.StartMarkersCount];
                for (int i = 0; i < sample.StartMarkers.Length; i++)
                {
                    sample.StartMarkers[i] = EuroSoundMarkerReader.ReadOldStartMarker(reader, headerData);
                    EuroSoundMarkerReader.ConvertMarkerOffsets(sample.StartMarkers[i], headerData, EuroSoundBankType.StreamBank, 1);
                }
                sample.Markers = new Marker[sample.MarkersCount];
                for (int i = 0; i < sample.Markers.Length; i++)
                {
                    sample.Markers[i] = EuroSoundMarkerReader.ReadOldMarker(reader, headerData);
                    EuroSoundMarkerReader.ConvertMarkerOffsets(sample.Markers[i], headerData, EuroSoundBankType.StreamBank, 1);
                }
                sample.AudioReference = new AudioDataReference
                {
                    FilePath = filePath,
                    Offset = headerData.FileStart2 + audioOffset,
                    Size = audioSize,
                    Codec = codec,
                    Frequency = 0,
                    Channels = 1
                };
                samples.Add(sample);
            }
            return true;
        }

        private static bool IsCompactMarkerBlock(BinaryReader reader, StreambankHeader headerData, uint markerOffset, uint markerSize)
        {
            if (markerOffset > headerData.FileLength2 || markerSize < 20 || markerSize > headerData.FileLength2 - markerOffset)
                return false;
            long position = reader.BaseStream.Position;
            try
            {
                reader.BaseStream.Seek(headerData.FileStart2 + markerOffset, SeekOrigin.Begin);
                uint starts = BytesFunctions.FlipData(reader.ReadUInt32(), headerData.IsBigEndian);
                uint markers = BytesFunctions.FlipData(reader.ReadUInt32(), headerData.IsBigEndian);
                ulong expected = 20UL + starts * 52UL + markers * 32UL;
                return expected == markerSize;
            }
            finally { reader.BaseStream.Position = position; }
        }

    }

    //-------------------------------------------------------------------------------------------------------------------------------
}
