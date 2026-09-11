using MusX;
using MusX.Objects;
using System.Collections.Generic;
using System.Windows.Forms;

namespace sb_explorer
{
    //-------------------------------------------------------------------------------------------------------------------------------
    //-------------------------------------------------------------------------------------------------------------------------------
    //-------------------------------------------------------------------------------------------------------------------------------
    public partial class FrmDataViewer
    {
        //-------------------------------------------------------------------------------------------------------------------------------
        private void ShowSoundBank(string filePath)
        {
            FrmMain parentForm = ((FrmMain)Application.OpenForms[nameof(FrmMain)]);
            SortedDictionary<uint, Sample> SfxSamples = new SortedDictionary<uint, Sample>();
            List<SampleData> waveData = new List<SampleData>();
            List<uint> duplicatedHashCodes = new List<uint>();

            //Read File Data 
            SoundbankHeader headerData = sbReader.ReadSfxHeader(filePath, parentForm.Configuration.PlatformSelected.ToString());
            sbReader.ReadSoundBank(filePath, headerData, SfxSamples, waveData, duplicatedHashCodes);

            //Add data
            TreeNode soundbankInfo = ShowHeaderData(headerData, "SoundbankInfo");

            TreeAdd(soundbankInfo, "SFXStart", headerData.SFXStart);
            TreeAdd(soundbankInfo, "SFXLength", headerData.SFXLenght);

            TreeAdd(soundbankInfo, nameof(headerData.SampleInfoStart), headerData.SampleInfoStart);
            TreeAdd(soundbankInfo, nameof(headerData.SampleInfoLenght), headerData.SampleInfoLenght);

            TreeAdd(soundbankInfo, nameof(headerData.SpecialSampleInfoStart), headerData.SpecialSampleInfoStart);
            TreeAdd(soundbankInfo, nameof(headerData.SpecialSampleInfoLength), headerData.SpecialSampleInfoLength);

            TreeAdd(soundbankInfo, nameof(headerData.SampleDataStart), headerData.SampleDataStart);
            TreeAdd(soundbankInfo, nameof(headerData.SampleDataLength), headerData.SampleDataLength);

            if (duplicatedHashCodes.Count > 0)
            {
                TreeNode duplicatedNode = new TreeNode("DuplicatedHashCodes " + duplicatedHashCodes.Count);
                soundbankInfo.Nodes.Add(duplicatedNode);
                foreach (uint duplicatedHashCode in duplicatedHashCodes)
                {
                    TreeAdd(duplicatedNode, "HashCode", duplicatedHashCode);
                    AddViewerError(string.Format("Duplicated SFX hashcode 0x{0:X8}", duplicatedHashCode));
                }
            }

            //Print SFX Parameters List
            TreeNode sfxParameters = new TreeNode("SFXParameters " + SfxSamples.Count);
            treeView1.Nodes.Add(sfxParameters);

            foreach (KeyValuePair<uint, Sample> item in SfxSamples)
            {
                TreeNode hashCode = new TreeNode(string.Format("u32 {0} = {1} (0x{1:X8})", "HashCode", item.Key));
                sfxParameters.Nodes.Add(hashCode);
                string hashCodeLabel = parentForm.HashTable.GetHashCodeLabel(item.Key);
                TreeAdd(hashCode, "HashCodeLabel", hashCodeLabel);
                if (hashCodeLabel.StartsWith("**"))
                {
                    AddViewerError(string.Format("SFX hashcode 0x{0:X8} is not listed in Sound.h", item.Key));
                }
                if (headerData.FileVersion == 10)
                {
                    TreeNode probable = new TreeNode("ProbableFields (comparative evidence)");
                    hashCode.Nodes.Add(probable);
                    TreeAdd(probable, "DetectedLayout", item.Value.IsV10BeijingParameters
                        ? "Beijing late FORM (DATA 0x28)"
                        : "Pirates compact FORM (DATA 0x1C)");
                    TreeAdd(probable, nameof(item.Value.V10ParameterChunkSize), item.Value.V10ParameterChunkSize);
                    TreeAdd(probable, "FlagsWordRaw", item.Value.V10Flags);
                    TreeAdd(probable, "PlayTypeDescription", GetPlayTypeDescription(item.Value.PlayType));
                    TreeAdd(probable, "TrackingDescription", GetV10TrackingDescription(item.Value.V10Flags));
                    if (item.Value.IsV10BeijingParameters)
                    {
                        TreeAdd(probable, nameof(item.Value.V10MixGroupHashCode), item.Value.V10MixGroupHashCode);
                        TreeAdd(probable, nameof(item.Value.V10DuckerHashCode), item.Value.V10DuckerHashCode);
                        TreeAdd(probable, nameof(item.Value.V10CullingGroupHashCode), item.Value.V10CullingGroupHashCode);
                        TreeAdd(probable, nameof(item.Value.V10OscillatorHashCode), item.Value.V10OscillatorHashCode);
                    }
                    if (!item.Value.IsV10BeijingParameters)
                    {
                        TreeAdd(probable, nameof(item.Value.DuckerLenght), item.Value.DuckerLenght);
                        TreeAdd(probable, nameof(item.Value.MinDelay), item.Value.MinDelay);
                        TreeAdd(probable, nameof(item.Value.MaxDelay), item.Value.MaxDelay);
                        TreeAdd(probable, nameof(item.Value.GroupHashCode), item.Value.GroupHashCode);
                        TreeAdd(probable, nameof(item.Value.ReverbSend), item.Value.ReverbSend);
                        TreeAdd(probable, nameof(item.Value.MaxVoices), item.Value.MaxVoices);
                        TreeAdd(probable, nameof(item.Value.Priority), item.Value.Priority);
                        TreeAdd(probable, nameof(item.Value.Ducker), item.Value.Ducker);
                        TreeAdd(probable, nameof(item.Value.MasterVolume), item.Value.MasterVolume);
                        TreeAdd(probable, nameof(item.Value.GroupMaxChannels), item.Value.GroupMaxChannels);
                        TreeAdd(probable, "PlayTypeRaw", item.Value.PlayType);
                        TreeAdd(probable, nameof(item.Value.DopplerValue), item.Value.DopplerValue);
                        TreeAdd(probable, nameof(item.Value.SFXDucker), item.Value.SFXDucker);
                    }
                    TreeAdd(hashCode, "RawParameterData", item.Value.V10RawParameterData == null
                        ? string.Empty
                        : System.BitConverter.ToString(item.Value.V10RawParameterData).Replace('-', ' '));
                    AddV10PoolElements(hashCode, item.Value, waveData);
                    continue;
                }
                TreeAdd(hashCode, nameof(item.Value.DuckerLenght), item.Value.DuckerLenght);
                TreeAdd(hashCode, nameof(item.Value.MinDelay), item.Value.MinDelay);
                TreeAdd(hashCode, nameof(item.Value.MaxDelay), item.Value.MaxDelay);
                if (headerData.FileVersion == 201 || headerData.FileVersion == 01)
                {
                    TreeAdd(hashCode, nameof(item.Value.InnerRadius), item.Value.InnerRadius);
                    TreeAdd(hashCode, nameof(item.Value.OuterRadius), item.Value.OuterRadius);
                }
                TreeAdd(hashCode, nameof(item.Value.ReverbSend), item.Value.ReverbSend);
                TreeAdd(hashCode, nameof(item.Value.TrackingType), item.Value.TrackingType);
                if (headerData.FileVersion >= 5 && headerData.FileVersion <= 6)
                {
                    TreeAdd(hashCode, "TrackingTypeDescription", GetTrackingTypeDescription(item.Value.TrackingType));
                }
                TreeAdd(hashCode, nameof(item.Value.MaxVoices), item.Value.MaxVoices);
                TreeAdd(hashCode, nameof(item.Value.Priority), item.Value.Priority);
                TreeAdd(hashCode, nameof(item.Value.Ducker), item.Value.Ducker);
                TreeAdd(hashCode, nameof(item.Value.MasterVolume), item.Value.MasterVolume);
                if ((headerData.FileVersion > 3 && headerData.FileVersion < 10) || headerData.FileVersion == 10)
                {
                    TreeAdd(hashCode, nameof(item.Value.GroupHashCode), item.Value.GroupHashCode);
                    TreeAdd(hashCode, nameof(item.Value.GroupMaxChannels), item.Value.GroupMaxChannels);
                }
                TreeAdd(hashCode, nameof(item.Value.Flags), item.Value.Flags);
                AddDecodedSfxFlags(hashCode, headerData.FileVersion,
                    headerData.FileVersion == 10 ? item.Value.V10Flags : item.Value.Flags);
                if (headerData.FileVersion == 10)
                {
                    TreeAdd(hashCode, nameof(item.Value.V10Flags), item.Value.V10Flags);
                    TreeAdd(hashCode, nameof(item.Value.PlayType), item.Value.PlayType);
                    TreeAdd(hashCode, nameof(item.Value.DopplerValue), item.Value.DopplerValue);
                    TreeAdd(hashCode, nameof(item.Value.SFXDucker), item.Value.SFXDucker);
                }
                if (headerData.FileVersion > 4 && headerData.FileVersion < 10)
                {
                    TreeAdd(hashCode, nameof(item.Value.UserFlags), item.Value.UserFlags);
                }
                if (headerData.FileVersion > 5 && headerData.FileVersion < 10)
                {
                    TreeAdd(hashCode, nameof(item.Value.DopplerValue), item.Value.DopplerValue);
                    TreeAdd(hashCode, nameof(item.Value.UserValue), item.Value.UserValue);
                    TreeAdd(hashCode, nameof(item.Value.SFXDucker), item.Value.SFXDucker);
                    TreeAdd(hashCode, nameof(item.Value.Spare), item.Value.Spare);
                }
                AddLegacyPoolElements(hashCode, item, waveData);
            }

            //Print SFX Waves List
            TreeNode sampleInfo = new TreeNode("SampleInfo " + waveData.Count);
            treeView1.Nodes.Add(sampleInfo);

            for (int i = 0; i < waveData.Count; i++)
            {
                SampleData currentSample = waveData[i];

                TreeNode waveNode = new TreeNode(i.ToString());
                sampleInfo.Nodes.Add(waveNode);
                TreeAdd(waveNode, nameof(currentSample.Flags), currentSample.Flags);
                TreeAdd(waveNode, nameof(currentSample.Address), currentSample.Address);
                TreeAdd(waveNode, nameof(currentSample.MemorySize), currentSample.MemorySize);
                TreeAdd(waveNode, nameof(currentSample.Frequency), currentSample.Frequency);
                TreeAdd(waveNode, nameof(currentSample.SampleSize), currentSample.SampleSize);
                if (headerData.FileVersion == 201 || headerData.FileVersion == 1)
                {
                    TreeAdd(waveNode, nameof(currentSample.Channels), currentSample.Channels);
                    TreeAdd(waveNode, nameof(currentSample.Bits), currentSample.Bits);
                }
                TreeAdd(waveNode, nameof(currentSample.PsiSampleHeader), currentSample.PsiSampleHeader);
                TreeAdd(waveNode, nameof(currentSample.LoopStartOffset), currentSample.LoopStartOffset);
                TreeAdd(waveNode, nameof(currentSample.Duration), currentSample.Duration);
            }
        }

        //-------------------------------------------------------------------------------------------------------------------------------
        private void ShowStreamBank(string filePath)
        {
            List<StreamSample> waveData = new List<StreamSample>();

            //Read File Data 
            StreambankHeader headerData = strReader.ReadStreamBankHeader(filePath, ((FrmMain)Application.OpenForms[nameof(FrmMain)]).Configuration.PlatformSelected.ToString());
            strReader.ReadStreamBank(filePath, headerData, waveData);

            //Add data
            TreeNode soundbankInfo = ShowHeaderData(headerData, "StreambankInfo");

            TreeAdd(soundbankInfo, nameof(headerData.FileStart1), headerData.FileStart1);
            TreeAdd(soundbankInfo, nameof(headerData.FileLength1), headerData.FileLength1);

            TreeAdd(soundbankInfo, nameof(headerData.FileStart2), headerData.FileStart2);
            TreeAdd(soundbankInfo, nameof(headerData.FileLength2), headerData.FileLength2);

            TreeAdd(soundbankInfo, nameof(headerData.FileStart3), headerData.FileStart3);
            TreeAdd(soundbankInfo, nameof(headerData.FileLength3), headerData.FileLength3);

            //Print SFX Parameters List
            TreeNode streamSamples = new TreeNode("StreamSamples " + waveData.Count);
            treeView1.Nodes.Add(streamSamples);

            int index = 0;
            foreach (StreamSample streamSample in waveData)
            {
                TreeNode strSample = new TreeNode((index++).ToString());
                streamSamples.Nodes.Add(strSample);
                TreeAdd(strSample, nameof(streamSample.MarkerSize), streamSample.MarkerSize);
                TreeAdd(strSample, nameof(streamSample.AudioOffset), streamSample.AudioOffset);
                TreeAdd(strSample, nameof(streamSample.AudioSize), streamSample.AudioSize);

                TreeNode streamMarkerData = new TreeNode("Stream Header Data");
                strSample.Nodes.Add(streamMarkerData);
                TreeAdd(streamMarkerData, nameof(streamSample.StartMarkersCount), streamSample.StartMarkersCount);
                TreeAdd(streamMarkerData, nameof(streamSample.MarkersCount), streamSample.MarkersCount);
                TreeAdd(streamMarkerData, nameof(streamSample.StartMarkerOffset), streamSample.StartMarkerOffset);
                TreeAdd(streamMarkerData, nameof(streamSample.MarkerOffset), streamSample.MarkerOffset);
                TreeAdd(streamMarkerData, nameof(streamSample.BaseVolume), streamSample.BaseVolume);

                //Print Markers
                PrintMarkers(strSample, headerData, streamSample.StartMarkers, streamSample.Markers);
            }
        }

        //-------------------------------------------------------------------------------------------------------------------------------
        private void ShowMusicBank(string filePath)
        {
            List<StreamSample> waveData = new List<StreamSample>();

            //Read File Data 
            StreambankHeader headerData = musReader.ReadMusicHeader(filePath, ((FrmMain)Application.OpenForms[nameof(FrmMain)]).Configuration.PlatformSelected.ToString());
            MusicSample fileData = musReader.ReadMusicBank(filePath, headerData);

            //Add data
            TreeNode soundbankInfo = ShowHeaderData(headerData, "MusicbankInfo");

            TreeAdd(soundbankInfo, nameof(headerData.FileStart1), headerData.FileStart1);
            TreeAdd(soundbankInfo, nameof(headerData.FileLength1), headerData.FileLength1);

            TreeAdd(soundbankInfo, nameof(headerData.FileStart2), headerData.FileStart2);
            TreeAdd(soundbankInfo, nameof(headerData.FileLength2), headerData.FileLength2);

            TreeAdd(soundbankInfo, nameof(headerData.FileStart3), headerData.FileStart3);
            TreeAdd(soundbankInfo, nameof(headerData.FileLength3), headerData.FileLength3);

            TreeNode streamMarkerData = new TreeNode("Stream Header Data");
            soundbankInfo.Nodes.Add(streamMarkerData);
            TreeAdd(streamMarkerData, nameof(fileData.StartMarkersCount), fileData.StartMarkersCount);
            TreeAdd(streamMarkerData, nameof(fileData.MarkersCount), fileData.MarkersCount);
            TreeAdd(streamMarkerData, nameof(fileData.StartMarkerOffset), fileData.StartMarkerOffset);
            TreeAdd(streamMarkerData, nameof(fileData.MarkerOffset), fileData.MarkerOffset);
            TreeAdd(streamMarkerData, nameof(fileData.BaseVolume), fileData.BaseVolume);

            //Print Markers
            PrintMarkers(soundbankInfo, headerData, fileData.StartMarkers, fileData.Markers);
        }

        //-------------------------------------------------------------------------------------------------------------------------------
        private void ShowSbiBank(string filePath)
        {
            //Read File Data 
            SoundbankInfoHeader headerData = sbiReader.ReadSoundbankInfoHeader(filePath, ((FrmMain)Application.OpenForms[nameof(FrmMain)]).Configuration.PlatformSelected.ToString());
            SbiFile fileData = sbiReader.ReadSoundbankInfoFile(filePath, headerData);

            //Add data
            TreeNode soundbankInfo = ShowHeaderData(headerData, "SoundbankInfo");

            TreeAdd(soundbankInfo, nameof(headerData.FileStart1), headerData.FileStart1);
            TreeAdd(soundbankInfo, nameof(headerData.FileLength1), headerData.FileLength1);

            TreeAdd(soundbankInfo, nameof(headerData.FileStart2), headerData.FileStart2);
            TreeAdd(soundbankInfo, nameof(headerData.FileLength2), headerData.FileLength2);

            //Print SoundBanks
            TreeNode soundBanksNode = new TreeNode("SoundBanks " + fileData.projectSoundBanks.Length);
            soundbankInfo.Nodes.Add(soundBanksNode);
            for (int i = 0; i < fileData.projectSoundBanks.Length; i++)
            {
                TreeAdd(soundBanksNode, "HashCode", fileData.projectSoundBanks[i]);
            }

            //Print MusicBanks
            TreeNode musicBanksNode = new TreeNode("MusicBanks " + fileData.projectMusicBanks.Length);
            soundbankInfo.Nodes.Add(musicBanksNode);
            for (int i = 0; i < fileData.projectMusicBanks.Length; i++)
            {
                TreeAdd(musicBanksNode, "HashCode", fileData.projectMusicBanks[i]);
            }
        }


        private void AddV10PoolElements(TreeNode parent, Sample sample, List<SampleData> waveData)
        {
            TreeNode pool = new TreeNode("SFXPoolElements " + sample.samplesList.Count);
            parent.Nodes.Add(pool);
            foreach (SampleInfo element in sample.samplesList)
            {
                TreeNode node = new TreeNode(string.Format("ReferenceHashCode = 0x{0:X8}", element.ReferenceHashCode));
                pool.Nodes.Add(node);
            }
        }

        private void AddLegacyPoolElements(TreeNode parent, KeyValuePair<uint, Sample> item, List<SampleData> waveData)
        {
            TreeNode pool = new TreeNode("SFXPoolElements " + item.Value.samplesList.Count);
            parent.Nodes.Add(pool);
            foreach (SampleInfo element in item.Value.samplesList)
            {
                TreeNode fileRef = new TreeNode(string.Format("s16 {0} = {1} (0x{1:X4})", nameof(element.FileRef), element.FileRef));
                pool.Nodes.Add(fileRef);
                if (!FlagIsSet(item.Value.Flags, 10) && element.FileRef >= waveData.Count)
                    AddViewerError(string.Format("SFX 0x{0:X8} references missing sample FileRef {1}", item.Key, element.FileRef));
                TreeAdd(fileRef, nameof(element.Pitch), element.Pitch);
                TreeAdd(fileRef, nameof(element.PitchOffset), element.PitchOffset);
                TreeAdd(fileRef, nameof(element.Volume), element.Volume);
                TreeAdd(fileRef, nameof(element.VolumeOffset), element.VolumeOffset);
                TreeAdd(fileRef, nameof(element.Pan), element.Pan);
                TreeAdd(fileRef, nameof(element.PanOffset), element.PanOffset);
            }
        }

        //-------------------------------------------------------------------------------------------------------------------------------
        private void ShowProjectDetails(string filePath)
        {
            //Read File Data 
            ProjectDetailsHeader headerData = projDetReader.ReadProjectFileHeader(filePath, ((FrmMain)Application.OpenForms[nameof(FrmMain)]).Configuration.PlatformSelected.ToString());
            ProjectDetails fileData = projDetReader.ReadProjectFile(filePath, headerData);

            //Add data
            TreeNode soundbankInfo = ShowHeaderData(headerData, "ProjectDetails Info");

            TreeAdd(soundbankInfo, nameof(headerData.MemoryStart), headerData.MemoryStart);
            TreeAdd(soundbankInfo, nameof(headerData.MemoryLength), headerData.MemoryLength);

            //Print Start Offsets
            TreeNode fileSections = new TreeNode("File Sections Info");
            treeView1.Nodes.Add(fileSections);

            TreeAdd(fileSections, nameof(fileData.MemmorySlotsCount), fileData.MemmorySlotsCount);
            TreeAdd(fileSections, nameof(fileData.MemorySlotsOffset), fileData.MemorySlotsOffset);
            TreeAdd(fileSections, nameof(fileData.SoundBanksCount), fileData.SoundBanksCount);
            TreeAdd(fileSections, nameof(fileData.SoundBanksOffset), fileData.SoundBanksOffset);
            TreeAdd(fileSections, nameof(fileData.MaximumMemoryMapSize), fileData.MaximumMemoryMapSize);


            //Print Flags
            TreeNode flagsSection = new TreeNode("Flags Section");
            treeView1.Nodes.Add(flagsSection);
            TreeAdd(flagsSection, nameof(fileData.StereoStreamCount), fileData.StereoStreamCount);
            TreeAdd(flagsSection, nameof(fileData.MonoStreamCount), fileData.MonoStreamCount);
            TreeAdd(flagsSection, nameof(fileData.ProjectCode), fileData.ProjectCode);
            if (fileData.userValues.Count > 0)
            {
                for (int i = 0; i < fileData.userValues.Count; i++)
                {
                    TreeAdd(flagsSection, i.ToString(), fileData.userValues[i]);
                }
            }
            else
            {
                for (int i = 0; i < fileData.flagsValues.Length; i++)
                {
                    TreeAdd(flagsSection, i.ToString(), fileData.flagsValues[i]);
                }
            }

            //Print Project Slots
            TreeNode memSlots = new TreeNode("Memory Slots " + fileData.memorySlotsData.Count);
            treeView1.Nodes.Add(memSlots);
            if (fileData.memoryMapsData.Count > 0)
            {
                foreach (ProjectMemoryMap memoryMap in fileData.memoryMapsData)
                {
                    TreeNode memoryMapNode = new TreeNode(memoryMap.Name);
                    memSlots.Nodes.Add(memoryMapNode);
                    for (int i = 0; i < memoryMap.SlotSizes.Count; i++)
                    {
                        TreeAdd(memoryMapNode, "Slot " + i, memoryMap.SlotSizes[i]);
                    }
                }
            }
            else
            {
                foreach (ProjectSlots item in fileData.memorySlotsData)
                {
                    TreeNode memSlot = new TreeNode(string.Format("u32 {0} = {1} (0x{1:X8})", nameof(item.SlotNumber), item.SlotNumber));
                    memSlots.Nodes.Add(memSlot);
                    TreeAdd(memSlot, nameof(item.MemorySize), item.MemorySize);
                    TreeAdd(memSlot, nameof(item.Quantity), item.Quantity);
                }
            }

            //Print SoundBanks Slots
            TreeNode sbMemSlots = new TreeNode("SoundBanks Memory Slots " + fileData.soundBanksData.Count);
            treeView1.Nodes.Add(sbMemSlots);
            foreach (ProjectSoundBank item in fileData.soundBanksData)
            {
                TreeNode sbNode = new TreeNode(string.Format("u32 {0} = {1} (0x{1:X8})", nameof(item.HashCode), item.HashCode));
                sbMemSlots.Nodes.Add(sbNode);
                TreeAdd(sbNode, nameof(item.SlotNumber), item.SlotNumber);
            }
        }

        //-------------------------------------------------------------------------------------------------------------------------------
        private void ShowSoundDetails(string filePath)
        {
            //Read File Data 
            SfxCommonHeader headerData = soundDetailsReader.ReadCommonHeader(filePath, ((FrmMain)Application.OpenForms[nameof(FrmMain)]).Configuration.PlatformSelected.ToString());
            SoundDetails fileData = soundDetailsReader.ReadSoundDetailsFile(filePath, headerData);

            //Add data
            TreeNode soundDetailsInfo = ShowHeaderData(headerData, "SoundDetails Info");

            TreeNode hashCodesData = new TreeNode("HashCodes Info");
            soundDetailsInfo.Nodes.Add(hashCodesData);
            TreeAdd(hashCodesData, nameof(fileData.MinHashCode), fileData.MinHashCode);
            TreeAdd(hashCodesData, nameof(fileData.MaxHashCode), fileData.MaxHashCode);

            //Print Project Slots
            TreeNode sfxsData = new TreeNode("SFXs Info " + fileData.sfxItems.Length);
            soundDetailsInfo.Nodes.Add(sfxsData);
            foreach (SoundDetailsData item in fileData.sfxItems)
            {
                TreeNode memSlot = new TreeNode(string.Format("u32 {0} = {1} (0x{1:X8})", nameof(item.HashCode), item.HashCode));
                sfxsData.Nodes.Add(memSlot);
                TreeAdd(memSlot, nameof(item.InnerRadius), item.InnerRadius);
                TreeAdd(memSlot, nameof(item.OuterRadius), item.OuterRadius);
                TreeAdd(memSlot, nameof(item.Duration), item.Duration);
                TreeAdd(memSlot, nameof(item.Looping), item.Looping);
                TreeAdd(memSlot, nameof(item.Tracking3D), item.Tracking3D);
                TreeAdd(memSlot, nameof(item.SampleStreamed), item.SampleStreamed);
                TreeAdd(memSlot, nameof(item.Is3D), item.Is3D);
            }
        }

        //-------------------------------------------------------------------------------------------------------------------------------
        private void ShowMusicDetails(string filePath)
        {
            //Read File Data 
            SfxCommonHeader headerData = musicDetailsReader.ReadCommonHeader(filePath, ((FrmMain)Application.OpenForms[nameof(FrmMain)]).Configuration.PlatformSelected.ToString());
            MusicDetails fileData = musicDetailsReader.ReadMusicDetailsFile(filePath, headerData);

            //Add data
            TreeNode soundDetailsInfo = ShowHeaderData(headerData, "MusicDetails Info");

            TreeNode hashCodesData = new TreeNode("HashCodes Info");
            soundDetailsInfo.Nodes.Add(hashCodesData);
            TreeAdd(hashCodesData, nameof(fileData.MinHashCode), fileData.MinHashCode);
            TreeAdd(hashCodesData, nameof(fileData.MaxHashCode), fileData.MaxHashCode);

            //Print Project Slots
            TreeNode sfxsData = new TreeNode("MFXs Info " + fileData.musicItems.Length);
            soundDetailsInfo.Nodes.Add(sfxsData);
            foreach (MusicDetailsData item in fileData.musicItems)
            {
                TreeNode memSlot = new TreeNode(string.Format("u32 {0} = {1} (0x{1:X8})", nameof(item.HashCode), item.HashCode));
                sfxsData.Nodes.Add(memSlot);
                TreeAdd(memSlot, nameof(item.Duration), item.Duration);
                TreeAdd(memSlot, nameof(item.MusicLooping), item.MusicLooping);
                TreeAdd(memSlot, nameof(item.UserValue), item.UserValue);
            }
        }

        //-------------------------------------------------------------------------------------------------------------------------------
        private void ShowMusicMarkers(string filePath)
        {
            //Read File Data 
            SfxCommonHeader headerData = musicMarkersReader.ReadCommonHeader(filePath, ((FrmMain)Application.OpenForms[nameof(FrmMain)]).Configuration.PlatformSelected.ToString());
            MusicMarkers fileData = musicMarkersReader.ReadMusicMarkersFile(filePath, headerData);

            //Add data
            TreeNode musicMarkersInfo = ShowHeaderData(headerData, "MusicMarkers Info");

            TreeNode arrayInfo = new TreeNode("Array Info");
            musicMarkersInfo.Nodes.Add(arrayInfo);
            TreeAdd(arrayInfo, nameof(fileData.MusicHeadersCount), fileData.MusicHeadersCount);
            TreeAdd(arrayInfo, nameof(fileData.MusicHeadersPadding), fileData.MusicHeadersPadding);
            TreeAdd(arrayInfo, nameof(fileData.MusicMarkerCountsCount), fileData.MusicMarkerCountsCount);
            TreeAdd(arrayInfo, nameof(fileData.MusicMarkerCountsPadding), fileData.MusicMarkerCountsPadding);
            TreeAdd(arrayInfo, nameof(fileData.MusicMarkerListsCount), fileData.MusicMarkerListsCount);
            TreeAdd(arrayInfo, nameof(fileData.MusicMarkerListsPadding), fileData.MusicMarkerListsPadding);

            TreeNode musicHeaders = new TreeNode("Music Headers " + fileData.MusicHeaders.Count);
            musicMarkersInfo.Nodes.Add(musicHeaders);
            foreach (MusicMarkerHeader item in fileData.MusicHeaders)
            {
                TreeNode musicHeader = new TreeNode(string.Format("u32 {0} = {1} (0x{1:X8})", nameof(item.MusicHashCode), item.MusicHashCode));
                musicHeaders.Nodes.Add(musicHeader);
                TreeAdd(musicHeader, nameof(item.StreamDataOffset), item.StreamDataOffset);
                TreeAdd(musicHeader, nameof(item.BaseVolume), item.BaseVolume);
                TreeAdd(musicHeader, nameof(item.Padding), item.Padding);
            }

            TreeNode markerCounts = new TreeNode("Marker Counts " + fileData.MusicMarkerCounts.Count);
            musicMarkersInfo.Nodes.Add(markerCounts);
            foreach (MusicMarkerCounts item in fileData.MusicMarkerCounts)
            {
                TreeNode markerCount = new TreeNode(string.Format("StartMarkers={0} Markers={1}", item.StartMarkerCount, item.MarkerCount));
                markerCounts.Nodes.Add(markerCount);
                TreeAdd(markerCount, nameof(item.Padding0), item.Padding0);
                TreeAdd(markerCount, nameof(item.Padding1), item.Padding1);
            }

            TreeNode markerLists = new TreeNode("Marker Lists " + fileData.MusicMarkerLists.Count);
            musicMarkersInfo.Nodes.Add(markerLists);
            foreach (MusicMarkerListEntry item in fileData.MusicMarkerLists)
            {
                TreeNode markerList = new TreeNode(string.Format("Position={0} LoopStart={1}", item.Position, item.LoopStart));
                markerLists.Nodes.Add(markerList);
                TreeAdd(markerList, nameof(item.Padding0), item.Padding0);
                TreeAdd(markerList, nameof(item.Padding1), item.Padding1);
            }

            if (fileData.MarkerPositions.Count > 0)
            {
                TreeNode markerPositions = new TreeNode("Marker Positions " + fileData.MarkerPositions.Count);
                musicMarkersInfo.Nodes.Add(markerPositions);
                for (int i = 0; i < fileData.MarkerPositions.Count; i++)
                {
                    TreeAdd(markerPositions, "Position[" + i + "]", fileData.MarkerPositions[i]);
                }
            }
        }

        //-------------------------------------------------------------------------------------------------------------------------------
        private TreeNode ShowHeaderData(SfxCommonHeader headerData, string nodeName)
        {
            //Update Toolbar
            labelPlatformValue.Text = string.Format("{0}", headerData.Platform);
            labelMemoryValue.Text = string.Format("{0} kb", headerData.FileSize / 1024);
            RefreshErrorsLabel();

            //Add data
            TreeNode soundbankInfo = new TreeNode(nodeName);
            treeView1.Nodes.Add(soundbankInfo);

            //Print Soundbank Header Dat
            TreeAdd(soundbankInfo, nameof(headerData.FileHashCode), headerData.FileHashCode);
            TreeAdd(soundbankInfo, nameof(headerData.FileVersion), headerData.FileVersion);
            TreeAdd(soundbankInfo, nameof(headerData.FileSize), headerData.FileSize);

            if (headerData.FileVersion == 10)
            {
                TreeAdd(soundbankInfo, nameof(headerData.Platform), headerData.Platform);
                TreeAdd(soundbankInfo, nameof(headerData.Timespan), headerData.Timespan);
                TreeAdd(soundbankInfo, nameof(headerData.AudioDataVersion), headerData.AudioDataVersion);
                if (headerData.Digest != null)
                    TreeAdd(soundbankInfo, "Digest (MD5)", System.BitConverter.ToString(headerData.Digest).Replace("-", string.Empty));
            }
            else if (headerData.FileVersion > 3 && headerData.FileVersion < 10)
            {
                TreeAdd(soundbankInfo, nameof(headerData.Platform), headerData.Platform);
                TreeAdd(soundbankInfo, nameof(headerData.Timespan), headerData.Timespan);
                TreeAdd(soundbankInfo, nameof(headerData.UsesAdpcm), headerData.UsesAdpcm);
            }

            return soundbankInfo;
        }

        //-------------------------------------------------------------------------------------------------------------------------------
        private void AddDecodedSfxFlags(TreeNode parentNode, int fileVersion, uint flags)
        {
            string[] flagNames;
            if (fileVersion == 201 || fileVersion == 1)
            {
                flagNames = new string[] { "MaxReject", "Doppler", "IgnoreAge", "MultiSample", "RandomPick", "Shuffled", "Loop", "Polyphonic", "UnderWater", "PauseInNis", "HasSubSfx", "StealOnLouder", "TreatLikeMusic", "UserFlags14", "UserFlags15", "UserFlags16" };
            }
            else if (fileVersion == 10)
            {
                flagNames = new string[]
                {
                    "MaxReject",
                    "UnPausable",
                    "IgnoreMasterVolume",
                    "LegacyMultiSample_SupersededByPlayType",
                    "LegacyRandomPick_SupersededByPlayType",
                    "LegacyShuffled_SupersededByPlayType",
                    "Loop",
                    "LegacyPolyphonic_SupersededByPlayType",
                    "UnderWater",
                    "PauseInstant",
                    "HasSubSfx",
                    "StealOnLouder",
                    "TreatLikeMusic",
                    "KillMeOwnGroup",
                    "GroupStealReject",
                    "OneInstancePerFrame",
                    "ExtendedFlag16",
                    "ExtendedFlag17",
                    "ExtendedFlag18",
                    "ExtendedFlag19",
                    "ExtendedFlag20",
                    "ExtendedFlag21",
                    "ExtendedFlag22",
                    "ExtendedFlag23",
                    "ExtendedFlag24",
                    "ExtendedFlag25",
                    "ExtendedFlag26",
                    "ExtendedFlag27",
                    "ExtendedFlag28",
                    "ExtendedFlag29",
                    "ExtendedFlag30",
                    "ExtendedFlag31"
                };
            }
            else
            {
                flagNames = new string[] { "MaxReject", "UnPausable", "IgnoreMasterVolume", "MultiSample", "RandomPick", "Shuffled", "Loop", "Polyphonic", "UnderWater", "PauseInstant", "HasSubSfx", "StealOnLouder", "TreatLikeMusic", "KillMeOwnGroup", "GroupStealReject", "OneInstancePerFrame" };
            }

            TreeNode decodedFlags = new TreeNode("FlagsDecoded");
            parentNode.Nodes.Add(decodedFlags);
            for (int i = 0; i < flagNames.Length; i++)
            {
                TreeAdd(decodedFlags, flagNames[i], FlagIsSet(flags, i));
            }
        }

        //-------------------------------------------------------------------------------------------------------------------------------
        private string GetTrackingTypeDescription(byte trackingType)
        {
            switch (trackingType)
            {
                case 0: return "2D";
                case 1: return "2D AMB";
                case 2: return "3D";
                case 3: return "3D RND POS";
                case 4: return "2D PL2";
                default: return "Unknown (" + trackingType + ")";
            }
        }

        private string GetV10TrackingDescription(uint flags)
        {
            List<string> parts = new List<string>();
            parts.Add((flags & (1u << 25)) != 0 ? "2D / fixed pan" : "3D / positional pan");
            if ((flags & (1u << 24)) != 0) parts.Add("distance fade");
            if ((flags & (1u << 27)) != 0) parts.Add("random position");
            if ((flags & (1u << 28)) != 0) parts.Add("continuous pan/distance tracking");
            if ((flags & (1u << 12)) != 0) parts.Add("global aux speakers");
            return string.Join("; ", parts);
        }

        private string GetPlayTypeDescription(byte playType)
        {
            string[] descriptions = { "Single cycled", "Single random", "Single shuffled", "Sentence sequence", "Sentence shuffled", "Polyphonic", "Morph", "Morph radii", "Polyphonic wait" };
            return playType < descriptions.Length ? descriptions[playType] + " (" + playType + ")" : "Unknown (" + playType + ")";
        }

        //-------------------------------------------------------------------------------------------------------------------------------
        private bool FlagIsSet(uint flags, int index)
        {
            return ((flags >> index) & 1) == 1;
        }

        //-------------------------------------------------------------------------------------------------------------------------------
        private void PrintMarkers(TreeNode strSample, StreambankHeader headerData, StartMarker[] StartMarkers, Marker[] Markers)
        {
            //Print Start Markers
            TreeNode streamStartMarker = new TreeNode("Stream Start Markers " + StartMarkers.Length);
            strSample.Nodes.Add(streamStartMarker);
            for (int i = 0; i < StartMarkers.Length; i++)
            {
                StartMarker currentSample = StartMarkers[i];

                TreeNode startMarkerData = new TreeNode(string.Format("s32 {0} = {1} (0x{1:X8})", nameof(currentSample.Index), currentSample.Index));
                streamStartMarker.Nodes.Add(startMarkerData);
                TreeAdd(startMarkerData, nameof(currentSample.Position), currentSample.Position);
                TreeAdd(startMarkerData, nameof(currentSample.Type), currentSample.Type);
                if (headerData.FileVersion == 201 || headerData.FileVersion == 1)
                {
                    TreeAdd(startMarkerData, nameof(currentSample.Flags), currentSample.Flags);
                    TreeAdd(startMarkerData, nameof(currentSample.Extra), currentSample.Extra);
                }
                TreeAdd(startMarkerData, nameof(currentSample.LoopStart), currentSample.LoopStart);
                if (headerData.FileVersion == 201 || headerData.FileVersion == 1)
                {
                    TreeAdd(startMarkerData, nameof(currentSample.MarkerCount), currentSample.MarkerCount);
                }
                TreeAdd(startMarkerData, nameof(currentSample.LoopMarkerCount), currentSample.LoopMarkerCount);
                TreeAdd(startMarkerData, nameof(currentSample.MarkerPos), currentSample.MarkerPos);
                if (headerData.FileVersion == 201 || headerData.FileVersion == 1)
                {
                    TreeAdd(startMarkerData, nameof(currentSample.IsInstant), currentSample.IsInstant);
                    TreeAdd(startMarkerData, nameof(currentSample.InstantBuffer), currentSample.InstantBuffer);
                    TreeAdd(startMarkerData, nameof(currentSample.StateA), currentSample.StateA);
                    TreeAdd(startMarkerData, nameof(currentSample.StateB), currentSample.StateB);
                }
            }

            //Print Markers 
            TreeNode streamMarker = new TreeNode("Stream Markers " + Markers.Length);
            strSample.Nodes.Add(streamMarker);
            for (int i = 0; i < Markers.Length; i++)
            {
                Marker currentSample = Markers[i];

                TreeNode markerData = new TreeNode(string.Format("s32 {0} = {1} (0x{1:X8})", nameof(currentSample.Index), currentSample.Index));
                streamMarker.Nodes.Add(markerData);
                TreeAdd(markerData, nameof(currentSample.Position), currentSample.Position);
                TreeAdd(markerData, nameof(currentSample.Type), currentSample.Type);
                if (headerData.FileVersion == 201 || headerData.FileVersion == 1)
                {
                    TreeAdd(markerData, nameof(currentSample.Flags), currentSample.Flags);
                    TreeAdd(markerData, nameof(currentSample.Extra), currentSample.Extra);
                }
                TreeAdd(markerData, nameof(currentSample.LoopStart), currentSample.LoopStart);
                if (headerData.FileVersion == 201 || headerData.FileVersion == 1)
                {
                    TreeAdd(markerData, nameof(currentSample.MarkerCount), currentSample.MarkerCount);
                }
                TreeAdd(markerData, nameof(currentSample.LoopMarkerCount), currentSample.LoopMarkerCount);
            }
        }
    }

    //-------------------------------------------------------------------------------------------------------------------------------
}
