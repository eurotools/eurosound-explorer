namespace MusX.Objects
{
    //-------------------------------------------------------------------------------------------------------------------------------
    //-------------------------------------------------------------------------------------------------------------------------------
    //-------------------------------------------------------------------------------------------------------------------------------
    public class SbiFile
    {
        public int[] projectSoundBanks = new int[150];
        public int[] projectMusicBanks = new int[150];

        public SbiFile()
        {
            // EuroSound uses -1 for unused lookup slots. Keeping a missing
            // section at zero invents a valid bank with hash/id 0.
            for (int i = 0; i < projectSoundBanks.Length; i++) projectSoundBanks[i] = -1;
            for (int i = 0; i < projectMusicBanks.Length; i++) projectMusicBanks[i] = -1;
        }
    }

    //-------------------------------------------------------------------------------------------------------------------------------
}
