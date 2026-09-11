using MusX.Objects;
using System.IO;

namespace MusX.Readers
{
    //-------------------------------------------------------------------------------------------------------------------------------
    //-------------------------------------------------------------------------------------------------------------------------------
    //-------------------------------------------------------------------------------------------------------------------------------
    public class SbiBankReader : SfxFunctions
    {
        //-------------------------------------------------------------------------------------------------------------------------------
        public SoundbankInfoHeader ReadSoundbankInfoHeader(string filePath, string platform)
        {
            SfxCommonHeader commonHeader = ReadCommonHeader(filePath, platform);
            SoundbankInfoHeader headerData = new SoundbankInfoHeader(commonHeader);

            using (BinaryReader BReader = new BinaryReader(File.Open(filePath, FileMode.Open, FileAccess.Read, FileShare.Read)))
            {
                BReader.BaseStream.Seek(headerData.EndOffset, SeekOrigin.Begin);

                //Points to the stream look-up file details
                headerData.FileStart1 = BytesFunctions.FlipData(BReader.ReadUInt32(), headerData.IsBigEndian);
                //Size of the first section, in bytes. 
                headerData.FileLength1 = BytesFunctions.FlipData(BReader.ReadUInt32(), headerData.IsBigEndian);

                //Offset to the second section with the sample data. 
                headerData.FileStart2 = BytesFunctions.FlipData(BReader.ReadUInt32(), headerData.IsBigEndian);
                //Size of the second section, in bytes. 
                headerData.FileLength2 = BytesFunctions.FlipData(BReader.ReadUInt32(), headerData.IsBigEndian);
            }

            return headerData;
        }

        //-------------------------------------------------------------------------------------------------------------------------------
        public SbiFile ReadSoundbankInfoFile(string filePath, SoundbankInfoHeader headerData)
        {
            SbiFile sbiFileObj = new SbiFile();

            using (BinaryReader binaryReader = new BinaryReader(File.Open(filePath, FileMode.Open, FileAccess.Read, FileShare.Read)))
            {
                ReadLookupSection(binaryReader, headerData.FileStart1, headerData.FileLength1,
                    sbiFileObj.projectSoundBanks, headerData.IsBigEndian);
                ReadLookupSection(binaryReader, headerData.FileStart2, headerData.FileLength2,
                    sbiFileObj.projectMusicBanks, headerData.IsBigEndian);
            }

            return sbiFileObj;
        }

        private static void ReadLookupSection(BinaryReader reader, uint start, uint length, int[] destination, bool bigEndian)
        {
            if (length < 4 || start >= reader.BaseStream.Length) return;
            long available = reader.BaseStream.Length - start;
            int count = (int)System.Math.Min(destination.Length, System.Math.Min(length, available) / 4);
            reader.BaseStream.Seek(start, SeekOrigin.Begin);
            for (int i = 0; i < count; i++)
                destination[i] = BytesFunctions.FlipData(reader.ReadInt32(), bigEndian);
        }
    }

    //-------------------------------------------------------------------------------------------------------------------------------
}
