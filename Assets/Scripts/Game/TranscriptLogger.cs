// Saves every conversation to a text file so the leader can read it and improve the prompt.
// Files: <project folder>/Logs-Transcripts/2026-12-20_2130.txt  (this folder is ignored by git; share via Drive).
// OWNER: Programmer A.
using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace TeachYouMeme.Game
{
    public class TranscriptLogger : MonoBehaviour
    {
        public bool saveToFile = true;
        public string FilePath { get; private set; }

        void Awake()
        {
            if (!saveToFile) return;
            string dir = Path.Combine(Application.dataPath, "..", "Logs-Transcripts");
            Directory.CreateDirectory(dir);
            FilePath = Path.Combine(dir, DateTime.Now.ToString("yyyy-MM-dd_HHmmss") + ".txt");
            Debug.Log("[Transcript] Saving to " + Path.GetFullPath(FilePath));
        }

        public void Write(string who, string text)
        {
            if (!saveToFile || string.IsNullOrEmpty(FilePath)) return;
            try { File.AppendAllText(FilePath, $"[{DateTime.Now:HH:mm:ss}] {who}: {text}\n", new UTF8Encoding(false)); }
            catch (Exception e) { Debug.LogWarning("[Transcript] " + e.Message); }
        }
    }
}
