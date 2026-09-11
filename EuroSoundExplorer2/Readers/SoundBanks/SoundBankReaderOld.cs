using MusX.Objects;
using System;
using System.Collections.Generic;
using System.IO;

namespace MusX.Readers
{
    //-------------------------------------------------------------------------------------------------------------------------------
    //-------------------------------------------------------------------------------------------------------------------------------
    //-------------------------------------------------------------------------------------------------------------------------------
    internal class SoundBankReaderOld : SoundBankReader
    {
        //-------------------------------------------------------------------------------------------------------------------------------
        internal void ReadSoundbank(string filePath, SoundbankHeader headerData, SortedDictionary<uint, Sample> samplesDictionary, List<SampleData> wavesList, List<uint> duplicatedHashCodes)
        {
            using (BinaryReader BReader = new BinaryReader(File.Open(filePath, FileMode.Open, FileAccess.Read, FileShare.Read)))
            {
                //Go to SFX Start
                BReader.BaseStream.Seek(headerData.SFXStart, SeekOrigin.Begin);

                //Loop througt stored elements
                uint sfxCount = BytesFunctions.FlipData(BReader.ReadUInt32(), headerData.IsBigEndian);
                for (int i = 0; i < sfxCount; i++)
                {
                    uint hashcode = 0x1A000000 | BytesFunctions.FlipData(BReader.ReadUInt32(), headerData.IsBigEndian);
                    uint sfxPos = BytesFunctions.FlipData(BReader.ReadUInt32(), headerData.IsBigEndian);
                    long prevPos = BReader.BaseStream.Position;

                    //go to sound offset
                    BReader.BaseStream.Seek(sfxPos + headerData.SFXStart, SeekOrigin.Begin);
                    long sfxDataStart = BReader.BaseStream.Position;

                    //Read sound properties
                    Sample sample = new Sample
                    {
                        HashCodeNumber = hashcode,
                        DuckerLenght = BytesFunctions.FlipData(BReader.ReadInt16(), headerData.IsBigEndian),
                        MinDelay = BytesFunctions.FlipData(BReader.ReadInt16(), headerData.IsBigEndian),
                        MaxDelay = BytesFunctions.FlipData(BReader.ReadInt16(), headerData.IsBigEndian),
                        InnerRadius = BytesFunctions.FlipData(BReader.ReadInt16(), headerData.IsBigEndian),
                        OuterRadius = BytesFunctions.FlipData(BReader.ReadInt16(), headerData.IsBigEndian),
                        ReverbSend = BReader.ReadSByte(),
                        TrackingType = BReader.ReadByte(),
                        MaxVoices = BReader.ReadSByte(),
                        Priority = BReader.ReadSByte(),
                        Ducker = BReader.ReadSByte(),
                        MasterVolume = BReader.ReadSByte()
                    };

                    //Read flags
                    sample.Flags = BReader.ReadUInt16();

                    bool expanded = IsExpandedV201Sfx(BReader, headerData, sfxDataStart);
                    uint sfxSamplesCount;
                    if (expanded)
                    {
                        BReader.BaseStream.Seek(sfxDataStart + 60, SeekOrigin.Begin);
                        sfxSamplesCount = BReader.ReadUInt32();
                    }
                    else
                    {
                        sfxSamplesCount = BytesFunctions.FlipData(BReader.ReadUInt16(), headerData.IsBigEndian);
                    }

                    //Loop througt all SFX samples
                    for (uint j = 0; j < sfxSamplesCount; j++)
                    {
                        SampleInfo samplePoolItem;
                        if (expanded)
                        {
                            samplePoolItem = new SampleInfo
                            {
                                FileRef = checked((short)BReader.ReadInt32()),
                                // Expanded records keep the same 1/1024 pitch
                                // units as compact v201; only the field width differs.
                                Pitch = BReader.ReadInt32() / 1024.0f,
                                PitchOffset = BReader.ReadInt32() / 1024.0f,
                                Volume = checked((sbyte)BReader.ReadInt32()),
                                VolumeOffset = checked((sbyte)BReader.ReadInt32()),
                                Pan = checked((sbyte)BReader.ReadInt32()),
                                PanOffset = checked((sbyte)BReader.ReadInt32())
                            };
                        }
                        else
                        {
                            samplePoolItem = new SampleInfo
                            {
                                FileRef = BytesFunctions.FlipData(BReader.ReadInt16(), headerData.IsBigEndian),
                                Pitch = BytesFunctions.FlipData(BReader.ReadInt16(), headerData.IsBigEndian) / 1024.0f,
                                PitchOffset = BytesFunctions.FlipData(BReader.ReadInt16(), headerData.IsBigEndian) / 1024.0f,
                                Volume = BReader.ReadSByte(),
                                VolumeOffset = BReader.ReadSByte(),
                                Pan = BReader.ReadSByte(),
                                PanOffset = BReader.ReadSByte()
                            };
                            //Padding in the compact record.
                            BReader.BaseStream.Seek(2, SeekOrigin.Current);
                        }
                        sample.samplesList.Add(samplePoolItem);
                    }

                    //Save in dictionary
                    if (samplesDictionary.ContainsKey(hashcode))
                    {
                        duplicatedHashCodes.Add(hashcode);
                    }
                    else
                    {
                        samplesDictionary.Add(hashcode, sample);
                    }

                    //Read data to show in the Hex viewer
                    BReader.BaseStream.Seek(sfxPos + headerData.SFXStart, SeekOrigin.Begin);

                    //return 
                    BReader.BaseStream.Seek(prevPos, SeekOrigin.Begin);
                }

                //Go to sample info section
                BReader.BaseStream.Seek(headerData.SampleInfoStart, SeekOrigin.Begin);
                uint waveCount = BytesFunctions.FlipData(BReader.ReadUInt32(), headerData.IsBigEndian);
                for (int i = 0; i < waveCount; i++)
                {
                    SampleData wavHeaderData = new SampleData
                    {
                        Flags = BytesFunctions.FlipData(BReader.ReadUInt32(), headerData.IsBigEndian),
                        Address = BytesFunctions.FlipData(BReader.ReadUInt32(), headerData.IsBigEndian),
                        MemorySize = BytesFunctions.FlipData(BReader.ReadUInt32(), headerData.IsBigEndian),
                        Frequency = BytesFunctions.FlipData(BReader.ReadUInt32(), headerData.IsBigEndian),
                        SampleSize = BytesFunctions.FlipData(BReader.ReadUInt32(), headerData.IsBigEndian),
                        Channels = BytesFunctions.FlipData(BReader.ReadUInt32(), headerData.IsBigEndian),
                        Bits = BytesFunctions.FlipData(BReader.ReadUInt32(), headerData.IsBigEndian),
                        PsiSampleHeader = BytesFunctions.FlipData(BReader.ReadUInt32(), headerData.IsBigEndian),
                        LoopStartOffset = BytesFunctions.FlipData(BReader.ReadUInt32(), headerData.IsBigEndian),
                        Duration = BReader.ReadUInt32(),
                    };
                    wavHeaderData.OriginalLoopOffset = wavHeaderData.LoopStartOffset;

                    EuroSoundAudioCodec codec = EuroSoundCodecMatrix.GetCodec(headerData.FileVersion, headerData.Platform, EuroSoundBankType.SoundBank);
                    wavHeaderData.TotalSamples = EuroSoundCodecMatrix.EncodedByteCountToSamples(codec, wavHeaderData.SampleSize, 1);
                    wavHeaderData.LoopStartOffset = EuroSoundCodecMatrix.SoundBankLoopOffsetToSamples(codec, wavHeaderData.LoopStartOffset, 1);
                    wavHeaderData.LoopStartSample = wavHeaderData.LoopStartOffset;
                    wavHeaderData.AudioReference = new AudioDataReference
                    {
                        FilePath = filePath,
                        Offset = headerData.SampleDataStart + wavHeaderData.Address,
                        Size = wavHeaderData.SampleSize,
                        Codec = codec,
                        Frequency = wavHeaderData.Frequency,
                        Channels = 1
                    };

                    if (!wavHeaderData.IsLooped)
                    {
                        wavHeaderData.LoopStartOffset = 0;
                        wavHeaderData.LoopStartSample = 0;
                    }

                    //Store current position
                    long prevPos = BReader.BaseStream.Position;

                    //Read coeffs
                    if (headerData.SpecialSampleInfoLength > 0)
                    {
                        BReader.BaseStream.Seek(headerData.SpecialSampleInfoStart + wavHeaderData.PsiSampleHeader, SeekOrigin.Begin);
                        BReader.BaseStream.Seek(28, SeekOrigin.Current);
                        wavHeaderData.DspCoeffs = new short[16];
                        for (int j = 0; j < wavHeaderData.DspCoeffs.Length; j++)
                        {
                            wavHeaderData.DspCoeffs[j] = BytesFunctions.FlipData(BReader.ReadInt16(), headerData.IsBigEndian);
                        }
                    }

                    //Store data
                    wavesList.Add(wavHeaderData);

                    //Return to previous position
                    BReader.BaseStream.Seek(prevPos, SeekOrigin.Begin);
                }
            }
        }

        private static bool IsExpandedV201Sfx(BinaryReader reader, SoundbankHeader header, long position)
        {
            if (header.FileVersion != 201 || header.IsBigEndian || position > reader.BaseStream.Length - 64) return false;
            long saved = reader.BaseStream.Position;
            try
            {
                reader.BaseStream.Seek(position, SeekOrigin.Begin);
                int[] values = new int[6];
                for (int i = 0; i < values.Length; i++) values[i] = reader.ReadInt32();
                reader.BaseStream.Seek(position + 60, SeekOrigin.Begin);
                uint count = reader.ReadUInt32();
                long end = position + 64L + count * 28L;
                long sectionEnd = (long)header.SFXStart + header.SFXLenght;
                return values[0] >= -100000 && values[0] <= 100000 &&
                    values[1] >= -100000 && values[1] <= 100000 &&
                    values[2] >= -100000 && values[2] <= 100000 &&
                    values[3] >= -255 && values[3] <= 255 &&
                    values[4] >= -255 && values[4] <= 255 &&
                    values[5] >= -255 && values[5] <= 255 &&
                    count <= 255 && end <= sectionEnd;
            }
            finally { reader.BaseStream.Position = saved; }
        }

    }

    //-------------------------------------------------------------------------------------------------------------------------------
}

