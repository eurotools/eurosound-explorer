namespace MusX
{
    //-------------------------------------------------------------------------------------------------------------------------------
    //-------------------------------------------------------------------------------------------------------------------------------
    //-------------------------------------------------------------------------------------------------------------------------------
    public class SfxCommonHeader
    {
        public bool IsBigEndian;
        public uint FileHashCode;
        public int FileVersion;
        public uint FileSize;
        public string Platform;
        public uint Timespan;
        public uint UsesAdpcm;
        // In MUSX 10 this position is the AudioDataVersion (Pirates final = 3),
        // not a boolean ADPCM flag. Keep UsesAdpcm for compatibility with the
        // later EngineXT containers which reuse the same field.
        public uint AudioDataVersion { get { return FileVersion == 10 ? UsesAdpcm : 0; } }
        public byte[] Digest;
        public long EndOffset;


    }

    //-------------------------------------------------------------------------------------------------------------------------------
}
