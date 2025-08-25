using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using UnityModManagerNet;

namespace MoreMusicalNotes
{
    public class Helper
    {
        public static Texture2D LoadTexture(string FilePath)
        {
            Texture2D Tex2D;
            byte[] FileData;

            if (File.Exists(FilePath))
            {
                FileData = File.ReadAllBytes(FilePath);
                Tex2D = new Texture2D(2, 2);
                if (Tex2D.LoadImage(FileData))
                    return Tex2D;
            }
            return null;
        }

        public static AudioClip WWWLoadClip(string Path)
        {
            WWW www = new WWW("file://" + Path);

            while (!www.isDone)
            {
                if (www.error != null)
                {
                    UnityModManager.Logger.Log(www.error);
                    return null;
                }
            }
            return www.GetAudioClip();
        }


    }
}
