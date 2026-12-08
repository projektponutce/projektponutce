using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Networking;
using System.Text.RegularExpressions;
using System.Globalization;
using System.Text;
using System.IO;
using UnityEngine.TextCore.LowLevel;

[System.Serializable]
public class DeezerUserPlaylistsResponse
{
    public List<DeezerPlaylistInfo> data;
}

[System.Serializable]
public class DeezerPlaylistInfo
{
    public long id;
    public string title;
    public int nb_tracks;
    public bool is_loved_track;
    public string picture;
    public string picture_small;
    public string picture_medium;
    public DeezerPlaylistCreator creator;
}

[System.Serializable]
public class DeezerPlaylistCreator
{
    public string name;
}

[System.Serializable]
public class DeezerPlaylistFullResponse
{
    public string title;
    public DeezerTracksWrapper tracks;
}

[System.Serializable]
public class DeezerTracksWrapper
{
    public List<DeezerTrack> data;
}

[System.Serializable]
public class DeezerTrack
{
    public long id;
    public string title;
    public string title_version;
    public string preview;
    public DeezerArtist artist;
    public DeezerAlbum album;
    public List<DeezerContributor> contributors;
}

[System.Serializable]
public class DeezerArtist
{
    public string name;
}

[System.Serializable]
public class DeezerAlbum
{
    public string cover_medium;
}

[System.Serializable]
public class DeezerContributor
{
    public long id;
    public string name;
    public string role;
}