// Reads the API key from LocalConfig/claude_config.json (project root, NEVER committed).
// In a build, put the LocalConfig folder next to the .exe.
using System;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace TeachYouMeme.AI
{
    [Serializable]
    public class ClaudeConfig
    {
        public string api_key = "";
        public string model = "claude-haiku-5-5";
        public int max_tokens = 1024;

        public static ClaudeConfig Load()
        {
            string path = Path.Combine(Application.dataPath, "..", "LocalConfig", "claude_config.json");
            if (!File.Exists(path))
            {
                Debug.LogError("[Claude] Missing " + path + ". Copy claude_config.example.json to claude_config.json and paste the API key.");
                return new ClaudeConfig();
            }
            return JsonConvert.DeserializeObject<ClaudeConfig>(File.ReadAllText(path));
        }
    }
}
